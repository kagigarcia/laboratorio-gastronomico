import { Printer } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { flushSync } from 'react-dom';
import { Link, useParams, useSearchParams } from 'react-router';
import { useCaderno, useEquipe, useSite } from '../api.ts';
import { CATEGORIA, CONDICAO, dia, extenso, hora, kg, soNesteComputador } from '../formato.ts';
import { CodigoQr } from '../qrcode.tsx';
import { ASPECTOS, AUTONOMIA, enderecoAutoavaliacao, enderecoProva, ESCALA, PONTOS } from '../sabor.ts';
import type { Autoavaliacao, Avaliacao, Formacao, Laboratorio, Livro, Lote, Oficina, Prova, Site } from '../tipos.ts';
import { Esperar, Vazio, Voltar } from '../ui.tsx';

/** Até quando dá para passar para o sistema o que foi feito no papel. */
export const ate = (v: string) => `${dia(v)} às ${hora(v)}`;

// ---------- Peças do papel ----------

const Campo = ({ nome, valor, largo }: { nome: string; valor?: string | null; largo?: boolean }) => <p className={`preencher ${largo ? 'largo' : ''}`}><span>{nome}</span><b>{valor}</b></p>;
const Opcoes = ({ nome, itens, marcado }: { nome?: string; itens: readonly string[]; marcado?: string }) => <p className="opcoes largo">{nome && <span>{nome}</span>}{itens.map((t) => <span key={t} className="junto"><i className={`quadrado ${t === marcado ? 'marcado' : ''}`} />{t}</span>)}</p>;
const Pautas = ({ nome, linhas }: { nome: string; linhas: number }) => <div className="largo"><p>{nome}</p>{Array.from({ length: linhas }, (_, i) => <p key={i} className="pauta" />)}</div>;
const Assinaturas = ({ de }: { de: string[] }) => <div className="assinaturas largo">{de.map((n) => <p key={n}>{n}</p>)}</div>;
const Vazias = ({ linhas, colunas }: { linhas: number; colunas: number }) => <>{Array.from({ length: linhas }, (_, i) => <tr key={i}>{Array.from({ length: colunas }, (_, c) => <td key={c} />)}</tr>)}</>;

/** Toda ficha termina com quem passou para o sistema: é o que liga o papel ao registro. */
function Ficha({ s, titulo, texto, prazo, children }: { s: Site; titulo: string; texto?: ReactNode; prazo?: string | null; children: ReactNode }) {
  return <article className="folha ficha"><header><p className="suave">Rede Solidária. {s.projeto.instituicao}</p><h1>{titulo}</h1>{texto && <p>{texto}</p>}</header>{children}
    <footer><strong>Para a equipe.</strong>{prazo && <> Lançar até <strong>{prazo}</strong>.</>}<div><Campo nome="Lançado em" /><Campo nome="Por" /><Campo nome="Número no sistema" /></div></footer></article>;
}

const Aviso = ({ s }: { s: Site }) => <>Você pode pedir para ver ou corrigir seus dados, retirar a autorização e pedir para apagar, falando com {s.privacidade.contato ?? 'a equipe'}. Se a lei obrigar a escola a guardar algum documento, explicamos qual e até quando (Lei nº 13.709/2018). Peça à equipe o aviso de privacidade completo.</>;

// ---------- Fichas ----------

const Doacao = ({ s }: { s: Site }) => <Ficha s={s} titulo="Ficha de doação" texto="Não podemos aceitar alimento com mofo, podre, com cheiro estranho ou de origem desconhecida.">
  <section><Campo nome="Seu nome" largo /><Campo nome="Telefone com DDD ou e-mail" largo /><Campo nome="Local de retirada" largo /><Campo nome="Retirar até o dia" /><Campo nome="Horário" /></section>
  <section><h2>O que vai doar</h2><Opcoes itens={['Um alimento só', 'Caixa com vários produtos']} /><Campo nome="Alimento, ou lista do que vai na caixa" largo /><p className="pauta largo" /><p className="pauta largo" /><Campo nome="Peso aproximado, em kg" /><Opcoes nome="Como está:" itens={Object.values(CONDICAO)} /></section>
  <section><p className="largo"><i className="quadrado" />Autorizo o uso do meu nome e contato para combinar a retirada e manter o registro de quem doou, pelo prazo que está no aviso de privacidade. <Aviso s={s} /></p><Assinaturas de={['Data', 'Assinatura de quem doa']} /></section>
  <aside className="canhoto"><p><strong>Corte aqui e entregue a quem doou.</strong> Com o código, qualquer pessoa da equipe conta onde a doação foi parar.{!soNesteComputador(location.origin) && <> Pela internet: {location.host}</>}</p><Campo nome="Alimento" /><Campo nome="Data" /><Campo nome="Protocolo" /><Campo nome="Código" /></aside>
</Ficha>;

const daOficina = (o?: Oficina) => o ? [o.titulo, extenso(o.data), o.local].filter(Boolean).join(', ') : undefined;

function Inscricao({ s, o }: { s: Site; o?: Oficina }) {
  const minima = s.privacidade.idadeMinima ?? 0;
  // Quem é menor e se inscreveu antes de a regra virar 18 anos ainda precisa da ficha assinada.
  const jaInscrito = minima >= 18 && !!o?.inscricoes.some((i) => i.menor && !i.autorizacaoEm);
  const comMenor = minima < 18 || jaInscrito;
  const idades = ['18 anos ou mais', ...(comMenor ? [!minima || jaInscrito ? 'Menos de 18 anos' : minima === 17 ? '17 anos' : `De ${minima} a 17 anos`] : [])];
  return <Ficha s={s} titulo="Inscrição em oficina" texto={`Gratuita. Uma ficha por pessoa.${minima ? ` Para quem tem ${minima} anos ou mais${jaInscrito ? ', ou já estava na lista' : ''}.` : ''}`} prazo={o?.lancarAte && ate(o.lancarAte)}>
    <section>{o ? <p className="largo"><strong>{daOficina(o)}</strong></p> : <><Campo nome="Oficina" largo /><Campo nome="Dia" /><Campo nome="Horário" /></>}<Campo nome="Nome completo" largo /><Campo nome="Telefone com DDD ou e-mail, se tiver" largo /><Opcoes nome="Idade:" itens={idades} /></section>
    {comMenor && <section><h2>Só para menor de 18 anos</h2><Campo nome="Nome do responsável" largo /><Campo nome="Telefone ou e-mail do responsável" largo /><p className="largo"><i className="quadrado" />Li o aviso de privacidade e autorizo a participação nesta oficina.</p><Assinaturas de={['Assinatura do responsável']} /></section>}
    <section><p className="largo"><i className="quadrado" />Autorizo o uso dos meus dados para organizar a oficina, fazer a chamada e contar quantas pessoas participaram. <Aviso s={s} /></p>
      <p className="largo">Uso da imagem em fotos do projeto{comMenor && ' (para menor, decide o responsável)'}: <span className="junto"><i className="quadrado" />autorizo</span> <span className="junto"><i className="quadrado" />não autorizo</span></p><Assinaturas de={['Data', 'Assinatura de quem participa']} /></section>
  </Ficha>;
}

/** Sem telefone nem idade: a lista passa de mão em mão. */
function Presenca({ s, o }: { s: Site; o?: Oficina }) {
  const nomes = o?.inscricoes.filter((i) => !i.apagado).map((i) => i.nome) ?? [];
  const linhas = Math.max(nomes.length + 5, 22);
  return <Ficha s={s} titulo="Lista de presença" texto={daOficina(o)} prazo={o?.lancarAte && ate(o.lancarAte)}>
    {!o && <section><Campo nome="Oficina" largo /><Campo nome="Dia" /><Campo nome="Horário" /></section>}
    <table className="grade-papel numerada"><thead><tr><th>Nº</th><th>Nome completo</th><th>Assinatura</th></tr></thead><tbody>{Array.from({ length: linhas }, (_, i) => <tr key={i}><td>{i + 1}</td><td>{nomes[i]}</td><td /></tr>)}</tbody></table>
    <Assinaturas de={['Quem conduziu a oficina']} /></Ficha>;
}

const DESTINOS = ['Doação para uma instituição', 'Uso na cozinha do projeto'];
const Triagem = ({ s, l }: { s: Site; l?: Lote }) => <Ficha s={s} titulo="Triagem do alimento" texto="Se uma resposta for não, o alimento é recusado inteiro. Se só uma parte estiver ruim, separe e pese as duas partes.">
  <section><Campo nome="Lote" valor={l?.codigo} /><Campo nome="Alimento" valor={l?.alimento} /><Campo nome="Dia em que chegou" valor={l && dia(l.recebidoEm)} /><Campo nome="Peso na balança, em kg" valor={l && kg(l.recebidoG)} /></section>
  <table className="grade-papel"><thead><tr><th>Olhe, cheire e confira</th><th>Sim</th><th>Não</th></tr></thead><tbody>{s.projeto.criterios.map((c) => <tr key={c.id}><td><strong>{c.pergunta}</strong><br /><small>{c.nome}</small></td><td><i className="quadrado" /></td><td><i className="quadrado" /></td></tr>)}</tbody></table>
  <section><Campo nome="Aproveitável, em kg" /><Campo nome="Separado por estar ruim, em kg" /><Campo nome="O que havia de errado" largo /><Campo nome="Para onde foi o que ficou de fora" largo /></section>
  <section><h2>Para onde vai o que pode ser aproveitado</h2><Opcoes itens={DESTINOS} /><Campo nome="Onde retirar" largo /><Campo nome="Retirar até o dia" /><Campo nome="Horário" /></section>
  <Assinaturas de={['Data', 'Quem fez a triagem']} />
</Ficha>;

function Entrega({ s, l }: { s: Site; l?: Lote }) {
  const teste = useCaderno() === 'teste';
  return <Ficha s={s} titulo="Termo de entrega e recebimento" texto="Duas vias: uma para a instituição e outra para o projeto. O peso só conta na meta depois desta confirmação.">
  <section><Campo nome="Lote" valor={l?.codigo} /><Campo nome="Alimento" valor={l?.alimento} /><Campo nome="Peso aprovado na triagem, em kg" valor={l && l.aprovadoG !== null ? kg(l.aprovadoG) : undefined} /><Campo nome="Peso na balança de quem recebe, em kg" /><Campo nome="Se os pesos forem diferentes, por quê" largo /></section>
  <section><h2>Quem recebe</h2><Campo nome={l?.receptorCodigo ? `Instituição (${l.receptorCodigo})` : 'Instituição'} largo /><Campo nome="Responsável técnico" /><Campo nome="Registro profissional" /><Campo nome="Quem retirou" largo /></section>
  <section><p className="largo">A instituição recebeu o alimento listado, conferiu o estado e o peso, e vai usá-lo de graça, sem venda, cuidando da conservação e do preparo a partir de agora.</p>{(s.modo !== 'real' || teste) && <p className="largo faixa amarelo"><strong>{s.modo === 'real' ? 'Caderno de teste.' : 'Fase de teste.'}</strong> Este termo é um treino e não comprova uma entrega real.</p>}<Assinaturas de={['Data e hora', 'Quem entregou', 'Quem recebeu']} /></section>
</Ficha>;
}

const Ensaio = ({ s }: { s: Site }) => <Ficha s={s} titulo="Ficha de ensaio" texto="Anote durante o preparo. Pese antes e depois de limpar.">
  <section><Campo nome="Nome da preparação" largo /><Campo nome="Data" /><Campo nome="Responsável" /><Opcoes nome="Tipo:" itens={Object.values(s.projeto.familias).map((f) => f.nome)} /></section>
  <table className="grade-papel"><thead><tr><th>Ingrediente</th><th>Lote</th><th>Peso bruto (g)</th><th>Peso limpo (g)</th><th>Peso pronto (g)</th></tr></thead><tbody><Vazias linhas={7} colunas={5} /></tbody></table>
  <section><Pautas nome="Passo a passo, com tempo e temperatura" linhas={5} /><Campo nome="Peso final (g)" /><Campo nome="pH medido" /><Campo nome="Umidade final (%)" /><Campo nome="Atividade de água" /><Campo nome="Alergênicos" largo /><Pautas nome="Cor, cheiro, sabor e textura" linhas={1} /><Pautas nome="O que não deu certo e por quê" linhas={2} /><Pautas nome="O que mudar na próxima vez" linhas={1} /><Opcoes nome="Resultado:" itens={['Ajustar e repetir', 'Promissor', 'Descartado']} /></section>
</Ficha>;

const ReceitaPapel = ({ s }: { s: Site }) => <Ficha s={s} titulo="Conte sua receita ou dica" texto="A equipe revisa a segurança antes de publicar no site e no livro gratuito.">
  <section><Opcoes itens={['Receita', 'Dica']} /><Campo nome="Nome da receita ou da dica" largo /><Campo nome="Alimento que ela aproveita" largo /><Campo nome="Rende quantas porções" /><Campo nome="Tempo de preparo" /><Opcoes nome="Tipo:" itens={Object.values(CATEGORIA)} /></section>
  <section><Pautas nome="Ingredientes, com as quantidades" linhas={6} /><Pautas nome="Modo de fazer" linhas={6} /></section>
  <section><Campo nome="Como quer aparecer no livro, se quiser" largo /><p className="largo">Todo mundo vai ver este nome. Menor de 18 anos: use só um apelido ou deixe em branco. Se mudar de ideia, tiramos seu nome do site e das próximas versões do livro, mas não das cópias já baixadas.</p><p className="largo"><i className="quadrado" />Autorizo a equipe a revisar e publicar este texto, com o nome que escrevi, no site e no livro gratuito. O livro pode ser copiado e adaptado por outras pessoas, com crédito e sem venda.</p><Assinaturas de={['Data', 'Assinatura']} /></section>
</Ficha>;

// ---------- Páginas ----------

const FICHAS: Record<string, { nome: string; texto: string; lancar: string; onde: string }> = {
  doacao: { nome: 'Doação', texto: 'Um alimento ou caixa, com canhoto para quem doou.', lancar: '/doar', onde: 'Digite em Doar, com os dados da ficha, e no fim marque que é uma ficha em papel. Depois copie o protocolo e o código para o canhoto.' },
  triagem: { nome: 'Triagem', texto: 'As cinco perguntas, os pesos e o destino.', lancar: '/equipe/lotes', onde: 'Digite no lote, em Fazer triagem.' },
  entrega: { nome: 'Termo de entrega', texto: 'Assinado por quem entrega e por quem recebe.', lancar: '/equipe/lotes', onde: 'No lote, toque em Confirmar entrega e anexe a foto do termo assinado.' },
  ensaio: { nome: 'Ensaio', texto: 'Ingredientes, pesos e medições na bancada.', lancar: '/equipe/ensaios/novo', onde: 'Digite em Cozinha, Novo ensaio.' },
  receita: { nome: 'Receita ou dica', texto: 'Para quem quer entrar no livro e não usa internet.', lancar: '/equipe/receitas/nova', onde: 'Digite em Cozinha, Receitas. Guarde a ficha assinada na pasta fechada e não anexe: a foto anexada aparece no site.' },
  inscricao: { nome: 'Inscrição em oficina', texto: 'Com autorização do responsável para menores.', lancar: '/equipe/formacao', onde: 'Abra a oficina e toque em Incluir pessoa. Depois, em Abrir ficha, marque as autorizações assinadas.' },
  presenca: { nome: 'Lista de presença', texto: 'Com os nomes já inscritos e linhas livres.', lancar: '/equipe/formacao', onde: 'Abra a oficina, inclua quem faltar e salve a chamada. Anexe a foto da lista assinada.' },
};

export function Fichas() {
  const q = useEquipe<Formacao>('/formacao');
  return <div className="pilha larga"><header><h1>Fichas em papel</h1><p className="abre">Para quem não tem celular ou internet. Imprima antes, preencha na hora e depois passe para o sistema.</p></header>
    <section className="pilha"><h2>Para uma oficina</h2><Esperar q={q}>{(r) => { const l = r.oficinas.filter((o) => !o.prazoEncerrado && o.situacao !== 'cancelada');
      return l.length === 0 ? <Vazio titulo="Nenhuma oficina com fichas a lançar"><Link className="botao" to="/equipe/formacao">Ver oficinas</Link></Vazio> : <div className="grade">{l.map((o) => <article key={o.id} className="cartao pilha curta"><h3>{o.titulo}</h3><p className="suave">{extenso(o.data)}</p>{o.lancarAte && <p>Lançar até <strong className="junto">{ate(o.lancarAte)}</strong>.</p>}<LinksOficina o={o} /></article>)}</div>; }}</Esperar></section>
    <section className="pilha"><h2>Avulsas</h2><div className="grade">{Object.entries(FICHAS).map(([k, f]) => <Link key={k} to={`/equipe/fichas/${k}`} className="cartao pilha curta"><h3>{f.nome}</h3><span>{f.texto}</span></Link>)}</div>
      <p className="suave">As fichas de notas saem na tela de cada <Link to="/equipe/sabor">prova de sabor</Link>, e as dos estudantes, em <Link to="/equipe/autoavaliacao">Autoavaliação</Link>.</p></section>
    <p className="faixa"><strong>As fichas preenchidas têm dados pessoais.</strong> Guarde em lugar fechado e, depois de lançar, siga o combinado com a coordenação sobre arquivar ou picar.</p></div>;
}

export const LinksOficina = ({ o }: { o: Oficina }) => <div className="linha"><Link className="elo" to={`/equipe/fichas/inscricao?oficina=${o.id}`}>Inscrição</Link><Link className="elo" to={`/equipe/fichas/presenca?oficina=${o.id}`}>Presença</Link><Link className="elo" to={`/equipe/formacao/${o.id}/avaliacao`}>Avaliação</Link></div>;

/** Quantas vias sair de uma vez, sem depender da janela de impressão do navegador. */
function useImpressao() {
  const [vias, setVias] = useState(0);
  useEffect(() => { const fim = () => setVias(0); window.addEventListener('afterprint', fim); return () => window.removeEventListener('afterprint', fim); }, []);
  return { vias, imprimir: (n: number) => { flushSync(() => setVias(n)); print(); } };
}
const Quantas = ({ rotulo, valor, aoMudar }: { rotulo: string; valor: string; aoMudar: (v: string) => void }) => <label className="quantas">{rotulo}<input inputMode="numeric" maxLength={3} value={valor} onChange={(e) => aoMudar(e.target.value.replace(/\D/g, ''))} /></label>;
const limitar = (v: string) => Math.min(100, Math.max(1, Number(v) || 1));

export function FichaPagina() {
  const { tipo = '' } = useParams();
  return <Pagina key={tipo} tipo={tipo} />;
}

function Pagina({ tipo }: { tipo: string }) {
  const [busca] = useSearchParams();
  const [vias, setVias] = useState(tipo === 'entrega' ? '2' : '1');
  const impressao = useImpressao();
  const site = useSite();
  const formacao = useEquipe<Formacao>('/formacao');
  const livro = useEquipe<Livro>('/lotes');
  const f = FICHAS[tipo];
  if (!f) return <Vazio titulo="Esta ficha não existe"><Link className="botao" to="/equipe/fichas">Ver fichas</Link></Vazio>;
  return <Esperar q={site}>{(s) => <Esperar q={formacao}>{(r) => <Esperar q={livro}>{(x) => {
    const o = r.oficinas.find((y) => String(y.id) === busca.get('oficina'));
    const l = x.lotes.find((y) => String(y.id) === busca.get('lote'));
    const papel = tipo === 'doacao' ? <Doacao s={s} /> : tipo === 'triagem' ? <Triagem s={s} l={l} /> : tipo === 'entrega' ? <Entrega s={s} l={l} />
      : tipo === 'ensaio' ? <Ensaio s={s} /> : tipo === 'receita' ? <ReceitaPapel s={s} /> : tipo === 'inscricao' ? <Inscricao s={s} o={o} /> : <Presenca s={s} o={o} />;
    return <div className="pilha larga papeis">
      <div className="nao-imprimir pilha"><Voltar para={o ? `/equipe/formacao/${o.id}` : l ? `/equipe/lotes/${l.id}` : '/equipe/fichas'}>{o ? 'Oficina' : l ? 'Lote' : 'Fichas em papel'}</Voltar>
        <div className="linha"><Quantas rotulo="Quantas vias" valor={vias} aoMudar={setVias} /><button className="botao" onClick={() => impressao.imprimir(limitar(vias))}><Printer aria-hidden="true" /> Imprimir</button></div>
        <p className="faixa"><strong>Depois de preenchida:</strong> {f.onde} <Link to={o ? `/equipe/formacao/${o.id}` : l ? `/equipe/lotes/${l.id}` : f.lancar}>Lançar no sistema</Link></p></div>
      {papel}{Array.from({ length: Math.max(0, impressao.vias - 1) }, (_, i) => <div key={i} className="so-impressao">{papel}</div>)}</div>;
  }}</Esperar>}</Esperar>}</Esperar>;
}

// ---------- Avaliação ----------

const enderecoAvaliacao = (codigo: string) => `${location.origin}/avaliar/${codigo}`;

/** Cartaz com o QR Code e questionário em papel. As fichas de antes e de depois já saem marcadas. */
export function FolhaAvaliacao() {
  const { id } = useParams();
  const a = useEquipe<Avaliacao>(`/oficinas/${id}/avaliacao`);
  const formacao = useEquipe<Formacao>('/formacao');
  return <Esperar q={formacao}>{(r) => { const o = r.oficinas.find((x) => String(x.id) === id); return o ? <Esperar q={a}>{(x) => <Folhas key={o.id} o={o} x={x} />}</Esperar> : <Vazio titulo="Oficina não encontrada neste caderno"><Link className="botao" to="/equipe/formacao">Ver oficinas</Link></Vazio>; }}</Esperar>;
}

function Folhas({ o, x }: { o: Oficina; x: Avaliacao }) {
  const [pessoas, setPessoas] = useState(String(o.inscricoes.length || o.vagas || 1));
  const [parte, setParte] = useState<'cartaz' | 'fichas'>('fichas');
  const impressao = useImpressao();
  const imprimir = (p: 'cartaz' | 'fichas', n: number) => { flushSync(() => setParte(p)); impressao.imprimir(n); };
  const n = limitar(pessoas);
  const extras = parte === 'fichas' ? Math.max(0, impressao.vias - 1) : 0;
  return <div className={`pilha larga papeis so-${parte}`}>
    <div className="nao-imprimir pilha"><Voltar para={`/equipe/formacao/${o.id}`}>Oficina</Voltar>
      <div className="linha"><Quantas rotulo="Quantas pessoas" valor={pessoas} aoMudar={setPessoas} /><button className="botao" onClick={() => imprimir('fichas', n)}><Printer aria-hidden="true" /> Imprimir fichas</button><button className="botao claro" onClick={() => imprimir('cartaz', 1)}><Printer aria-hidden="true" /> Imprimir cartaz</button></div>
      <p className="faixa">Saem {n * 2} folhas: {n} de antes e {n} de depois. {o.prazoEncerrado ? <>O prazo para lançar terminou em <strong>{ate(o.lancarAte!)}</strong>.</> : x.encerrada ? <>Esta avaliação já foi encerrada.</> : <>{o.lancarAte && <>Lance do dia da oficina até <strong className="junto">{ate(o.lancarAte)}</strong>. </>}<Link to={`/avaliar/${x.codigo}`}>Lançar respostas</Link></>}</p></div>
    <Questionario o={o} x={x} momento="Antes da oficina" /><Questionario o={o} x={x} momento="Depois da oficina" />
    {Array.from({ length: extras }, (_, i) => <div key={i} className="so-impressao"><Questionario o={o} x={x} momento="Antes da oficina" /><Questionario o={o} x={x} momento="Depois da oficina" /></div>)}
    <article className="folha cartaz"><p className="suave">{o.titulo}</p><h1>Conte o que você aprendeu</h1><p>Aponte a câmera do celular. São seis perguntas, sem escrever o nome. Sem celular? Peça a ficha em papel.</p><CodigoQr url={enderecoAvaliacao(x.codigo)} titulo="Avaliação da oficina" /><p className="endereco">{enderecoAvaliacao(x.codigo)}</p></article></div>;
}

const Questionario = ({ o, x, momento }: { o: Oficina; x: Avaliacao; momento: string }) => <article className="folha papel ficha-avaliacao"><header><p className="suave">{o.titulo}</p><h1>{momento}</h1><p>Não escreva seu nome. Marque uma resposta em cada pergunta. Se não souber, tudo bem: marque “Não sei”.</p></header>
  <ol>{x.questionario.map((p) => <li key={p.id}><strong>{p.texto}</strong><ul>{p.opcoes.map((t) => <li key={t}><i className="quadrado" />{t}</li>)}</ul></li>)}
    <li><strong>Você se sente preparado para aproveitar melhor os alimentos em casa?</strong><ul><li><i className="quadrado" />Sim</li><li><i className="quadrado" />Em parte</li><li><i className="quadrado" />Ainda não</li></ul></li></ol>
  {momento.startsWith('Depois') && <div><p>O que podemos melhorar? Não escreva nomes.</p><p className="pauta" /><p className="pauta" /></div>}
  {o.lancarAte && <p className="suave">Equipe: lançar até {ate(o.lancarAte)}.</p>}</article>;

// ---------- Notas de sabor e autoavaliação ----------

/** Fichas iguais para várias pessoas e, à parte, o cartaz com o QR Code. */
function FichasECartaz({ para, volta, pessoas, aviso, ficha, cartaz }: { para: string; volta: string; pessoas: number; aviso: ReactNode; ficha: ReactNode; cartaz: ReactNode }) {
  const [quantas, setQuantas] = useState(String(pessoas));
  const [parte, setParte] = useState<'cartaz' | 'fichas'>('fichas');
  const impressao = useImpressao();
  const imprimir = (p: 'cartaz' | 'fichas', n: number) => { flushSync(() => setParte(p)); impressao.imprimir(n); };
  return <div className={`pilha larga papeis so-${parte}`}>
    <div className="nao-imprimir pilha"><Voltar para={para}>{volta}</Voltar>
      <div className="linha"><Quantas rotulo="Quantas pessoas" valor={quantas} aoMudar={setQuantas} /><button className="botao" onClick={() => imprimir('fichas', limitar(quantas))}><Printer aria-hidden="true" /> Imprimir fichas</button><button className="botao claro" onClick={() => imprimir('cartaz', 1)}><Printer aria-hidden="true" /> Imprimir cartaz</button></div>
      <p className="faixa">{aviso}</p></div>
    {ficha}{Array.from({ length: parte === 'fichas' ? Math.max(0, impressao.vias - 1) : 0 }, (_, i) => <div key={i} className="so-impressao">{ficha}</div>)}{cartaz}</div>;
}

export function FolhaProva() {
  const { id } = useParams();
  const provas = useEquipe<Prova[]>('/provas');
  const lab = useEquipe<Laboratorio>('/laboratorio');
  return <Esperar q={provas}>{(l) => <Esperar q={lab}>{(r) => {
    const p = l.find((x) => String(x.id) === id);
    const prototipo = r.prototipos.find((x) => x.id === p?.prototipoId);
    if (!p || !prototipo) return <Vazio titulo="Prova não encontrada neste caderno"><Link className="botao" to="/equipe/sabor">Ver provas</Link></Vazio>;
    const ingredientes = [...new Set(r.ensaios.find((e) => e.id === prototipo.ensaioId)?.ingredientes.map((i) => i.nome.toLowerCase()))];
    return <FichasECartaz key={p.id} para={`/equipe/sabor/${p.id}`} volta="Prova de sabor" pessoas={p.pessoas}
      aviso={p.encerrada ? <>Esta prova já está encerrada.</> : <>Lance do dia da prova até <strong className="junto">{ate(p.lancarAte)}</strong>. <Link to={`/provar/${p.codigo}`}>Lançar notas</Link></>}
      ficha={<article className="folha papel ficha-avaliacao"><header><p className="suave">Prova de sabor</p><h1>{p.prototipo}</h1><p><strong>Ingredientes:</strong> {new Intl.ListFormat('pt-BR').format(ingredientes)}.</p><p><strong>Alergênicos:</strong> {prototipo.alergenicos}</p>
        <p>Participar é opcional. Se tiver alergia, restrição ou dúvida, não prove. Menor de 18 anos só com autorização do responsável. Não escreva seu nome.</p><p><i className="quadrado" />Li os ingredientes e quero participar.</p></header>
        <table className="grade-papel notas-papel"><thead><tr><th>Marque uma nota por linha</th>{ESCALA.map((t, i) => <th key={t}>{i + 1}</th>)}</tr></thead><tbody>{ASPECTOS.map(([k, nome]) => <tr key={k}><td><strong>{nome}</strong></td>{ESCALA.map((t) => <td key={t}><i className="quadrado" /></td>)}</tr>)}</tbody></table>
        <ol className="legenda-notas">{ESCALA.map((t) => <li key={t}>{t}</li>)}</ol>
        <div><p>O que mudaria nesta receita? Não escreva nomes.</p><p className="pauta" /><p className="pauta" /></div><p className="suave">Equipe: lançar até {ate(p.lancarAte)}.</p></article>}
      cartaz={<article className="folha cartaz"><p className="suave">{p.prototipo}</p><h1>O que você achou do sabor?</h1><p>Leia os ingredientes antes de provar. Depois aponte a câmera do celular e dê suas notas, sem escrever o nome. Sem celular? Peça a ficha em papel.</p><p><strong>Alergênicos:</strong> {prototipo.alergenicos}</p><CodigoQr url={enderecoProva(p.codigo)} titulo="Prova de sabor" /><p className="endereco">{enderecoProva(p.codigo)}</p></article>} />;
  }}</Esperar>}</Esperar>;
}

export function FolhaAutoavaliacao() {
  const q = useEquipe<Autoavaliacao>('/autoavaliacao');
  return <Esperar q={q}>{(a) => !a.codigo ? <Vazio titulo="O questionário está fechado"><Link className="botao" to="/equipe/autoavaliacao">Abrir questionário</Link></Vazio> : <FichasECartaz para="/equipe/autoavaliacao" volta="Autoavaliação" pessoas={Math.max(1, a.estudantes)} aviso={<>Depois de preenchidas, <Link to={`/autoavaliacao/${a.codigo}`}>lance as respostas</Link> e pique as fichas.</>}
    ficha={<article className="folha papel ficha-avaliacao"><header><p className="suave">Para estudantes do projeto</p><h1>O que você já faz sem ajuda?</h1><p>Não vale nota. Não escreva seu nome. Dizer que ainda não sabe ajuda tanto quanto dizer que sabe.</p></header>
      <ol>{PONTOS.map(([k, nome, texto]) => <li key={k}><strong>{nome}</strong><br />{texto}<ul>{Object.values(AUTONOMIA).map((t) => <li key={t}><i className="quadrado" />{t}</li>)}</ul></li>)}</ol>
      {['O que você aprendeu e vai usar?', 'O que ainda é difícil?'].map((t) => <div key={t}><p>{t}</p><p className="pauta" /><p className="pauta" /></div>)}</article>}
    cartaz={<article className="folha cartaz"><p className="suave">Para estudantes do projeto</p><h1>O que você já faz sem ajuda?</h1><p>Aponte a câmera do celular. São três perguntas, sem escrever o nome e sem valer nota.</p><CodigoQr url={enderecoAutoavaliacao(a.codigo)} titulo="Autoavaliação" /><p className="endereco">{enderecoAutoavaliacao(a.codigo)}</p></article>} />}</Esperar>;
}

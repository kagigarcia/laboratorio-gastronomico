import { useQuery } from '@tanstack/react-query';
import { ArrowRight, CalendarDays, MapPin, Printer, ShieldCheck } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useParams, useSearchParams } from 'react-router';
import { consultas, pedir, trocarCaderno, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CATEGORIA, extenso, gramas, itens, kg, plural, tempo } from '../formato.ts';
import { HIGIENE, Livro } from '../livro.tsx';
import { AvisoOficial } from '../oficial.tsx';
import { useAvisoLido } from '../aviso.ts';
import { CamposPessoa, paraEnviar, pessoaVazia, useSoAdultos } from '../pessoa.tsx';
import { BotaoQr } from '../qrcode.tsx';
import { regraDaSenha } from '../senha.tsx';
import type { Acompanhamento, FichaPublica, LivroReceitas, OficinaPublica, ReceitaPublica, Sessao, Site } from '../tipos.ts';
import { avisar, Caminho, Enviar, Escolha, Esperar, Janela, Linhas, Marcar, Selo, Texto, useForm, Vazio } from '../ui.tsx';

export function Acompanhar() {
  const { codigo = '' } = useParams();
  const q = useQuery({ queryKey: ['rastro', codigo], queryFn: () => pedir<Acompanhamento>('GET', `/api/acompanhar/${encodeURIComponent(codigo)}`) });
  if (q.error) return <div className="estreita"><Vazio titulo="Doação não encontrada"><p>{q.error.message}</p><Link className="botao" to="/">Voltar ao início</Link></Vazio></div>;
  return (
    <div className="estreita pilha larga">
      <Esperar q={q}>{(a) => <>
        <header className="rastro"><Horti tipo={desenhoDe(a.alimento)} className="g" /><div><h1>{a.alimento}, {kg(a.quantidadeG)}</h1><p className="abre">{a.resumo}</p><p className="suave">{a.protocolo}{a.simulado && ' · registro de teste'}</p></div></header>
        <Caminho etapas={a.etapas} />
        {a.caixa.length > 0 && <section className="pilha"><h2>O que veio na caixa</h2>{a.caixa.map((p) => <details key={p.alimento} className="cartao produto"><summary><Horti tipo={desenhoDe(p.alimento)} /><span>{p.alimento}, {kg(p.recebidoG)}<small>{p.resumo}</small></span></summary><Caminho etapas={p.etapas} /></details>)}</section>}
      </>}</Esperar>
    </div>
  );
}

export function Aprender() {
  const site = useSite();
  const [inscrever, setInscrever] = useState<OficinaPublica | null>(null);
  const [ficha, setFicha] = useState<FichaPublica | null>(null);
  const [receita, setReceita] = useState<ReceitaPublica | null>(null);
  const [enviar, setEnviar] = useState(false);
  const [busca, setBusca] = useSearchParams();
  const [idReceita, idFicha] = [Number(busca.get('receita')), Number(busca.get('ficha'))];
  // O roteiro leva direto a uma receita.
  useEffect(() => {
    if (!site.data || !(idReceita || idFicha)) return;
    setReceita(site.data.receitas.find((x) => x.id === idReceita) ?? null);
    setFicha(site.data.fichas.find((x) => x.id === idFicha) ?? null);
    setBusca({}, { replace: true });
  }, [site.data, idReceita, idFicha]);
  return (
    <div className="pagina pilha larga">
      <header><h1>Aprender</h1><p className="abre">Oficinas gratuitas, receitas testadas na cozinha do curso e o que olhar antes de aproveitar um alimento.</p></header>
      <Esperar q={site}>{(s) => <>
        <section className="pilha"><h2>Oficinas</h2>
          {s.oficinas.length === 0 ? <p>Nenhuma oficina marcada por enquanto.</p> : s.privacidade.idadeMinima && <p>Para quem tem {s.privacidade.idadeMinima} anos ou mais.</p>}
          <div className="grade">{s.oficinas.map((o) => <article key={o.id} className="cartao pilha"><h3>{o.titulo}</h3>{o.descricao && <p>{o.descricao}</p>}
            <p className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</p>{o.local && <p className="com-icone"><MapPin aria-hidden="true" /> {o.local}</p>}
            {!o.aberta || !s.privacidade.recebeEnvios ? <div><Selo>Inscrições em breve</Selo></div> : o.vagas === 'esgotadas' ? <div><Selo tom="tomate">Vagas esgotadas</Selo></div>
              : <div className="linha">{o.vagas === 'ultimas' && <Selo tom="amarelo">Últimas vagas</Selo>}<button className="botao" onClick={() => setInscrever(o)}>Quero participar</button></div>}</article>)}</div></section>
        <section className="pilha"><div className="linha entre"><h2>Receitas</h2>{s.privacidade.recebeEnvios && <button className="botao claro menor" onClick={() => setEnviar(true)}>Enviar receita ou dica</button>}</div>
          {s.livroLiberado && <Link to="/livro" className="convite"><Horti tipo="abobora" /><span><strong>Livro de receitas</strong><small>Todas as receitas e dicas reunidas, para ler ou salvar em PDF.</small></span><ArrowRight aria-hidden="true" /></Link>}
          {s.fichas.length + s.receitas.length === 0 && <p>As primeiras receitas aparecem aqui depois dos ensaios.</p>}
          <div className="grade">{s.receitas.filter((x) => x.tipo === 'receita').map((x) => <button key={`r${x.id}`} className="cartao receita" onClick={() => setReceita(x)}>{x.fotoId ? <img src={`/api/livro/fotos/${x.fotoId}`} alt="" loading="lazy" /> : <Horti tipo={desenhoDe(`${x.titulo} ${x.alimento ?? ''}`)} />}<strong>{x.titulo}</strong><span>{[x.categoria && CATEGORIA[x.categoria], x.minutos && tempo(x.minutos)].filter(Boolean).join(', ')}</span></button>)}{s.fichas.map((x) => <button key={x.id} className="cartao receita" onClick={() => setFicha(x)}><Horti tipo={desenhoDe(x.nome)} /><strong>{x.nome}</strong><span>{s.projeto.familias[x.familia].nome}, do laboratório</span></button>)}</div></section>
        {s.roteiroAberto && <Link to="/roteiro" className="convite estrada-convite"><Horti tipo="banana" /><span><strong>Roteiro capixaba</strong><small>De onde vêm os ingredientes que passam pela nossa cozinha.</small></span><ArrowRight aria-hidden="true" /></Link>}
        {s.receitas.some((x) => x.tipo === 'dica') && <section className="pilha"><h2>Dicas de cozinha</h2><div className="grade">{s.receitas.filter((x) => x.tipo === 'dica').map((x) => <article key={x.id} className="cartao pilha curta"><h3>{x.titulo}</h3><Linhas>{x.preparo}</Linhas>{x.autor && <p className="suave">De {x.autor}</p>}</article>)}</div></section>}
        <section className="pilha"><h2>Pode aproveitar?</h2><p>São as mesmas cinco perguntas que a equipe faz na triagem. Se uma resposta for não, o alimento não vai para o prato.</p>
          <ol className="perguntas">{s.projeto.criterios.map((c) => <li key={c.id}><h3>{c.pergunta}</h3><p>{c.nome}</p></li>)}</ol></section>
        <section className="pilha"><h2>Como higienizar</h2><p>Frutas, legumes e verduras que vão ser comidos crus ou com casca, em quatro passos.</p>
          <ol className="perguntas">{HIGIENE.map(([t, x]) => <li key={t}><h3>{t}</h3><p>{x}</p></li>)}</ol><p className="suave">Fonte: cartilha da Anvisa sobre boas práticas, RDC nº 216/2004.</p></section>
        <section className="pilha"><h2>Guardar com segurança</h2><div className="grade">{Object.entries(s.projeto.familias).map(([k, x]) => <details key={k} className="cartao"><summary>{x.nome}</summary><p><strong>Risco:</strong> {x.risco}</p><p><strong>Cuidado:</strong> {x.controle}</p><p><strong>Não sirva se houver:</strong> {x.naoServir}</p></details>)}</div></section>
        {s.materiais.length > 0 && <section className="pilha"><h2>Materiais</h2><ul className="lista">{s.materiais.map((m) => <li key={m.link}><div><a href={m.link} target="_blank" rel="noreferrer"><strong>{m.titulo}</strong></a></div><BotaoQr url={m.link} titulo={m.titulo}>QR Code</BotaoQr></li>)}</ul></section>}
        {inscrever && <Inscricao o={inscrever} aoFechar={() => setInscrever(null)} />}
        {enviar && <EnviarReceita teste={s.modo === 'demonstracao'} aoFechar={() => setEnviar(false)} />}
        {receita && <Janela titulo={receita.titulo} aoFechar={() => setReceita(null)}><div className="pilha">
          <p className="suave">{[receita.porcoes && plural(receita.porcoes, 'porção', 'porções'), receita.minutos && tempo(receita.minutos), receita.autor && `receita de ${receita.autor}`].filter(Boolean).join(' · ')}</p>
          {receita.fotoId && <img className="foto" src={`/api/livro/fotos/${receita.fotoId}`} alt="" />}
          <h3>Ingredientes</h3><ul className="topicos">{itens(receita.ingredientes).map((x, i) => <li key={i}>{x}</li>)}</ul><h3>Modo de preparo</h3><ol className="passo-a-passo">{itens(receita.preparo).map((x, i) => <li key={i}>{x}</li>)}</ol>
          {([['Aproveita', receita.aproveita], ['Alergênicos', receita.alergenicos], ['Como guardar', receita.guardar]] as const).map(([t, x]) => x && <div key={t}><h3>{t}</h3><p>{x}</p></div>)}
        </div></Janela>}
        {ficha && <Janela titulo={ficha.nome} aoFechar={() => setFicha(null)}><div className="pilha">
          <p className="suave">{ficha.codigo} · {s.projeto.familias[ficha.familia].nome}{ficha.pesoFinalG && ` · rende ${gramas(ficha.pesoFinalG)}`}</p>
          {ficha.uso === 'educativo' && <p className="faixa amarelo">Receita educativa. Ainda sem validação técnica para servir ao público.</p>}
          <h3>Modo de preparo</h3><Linhas>{ficha.modoPreparo}</Linhas><h3>Pontos de controle</h3><Linhas>{ficha.pontosControle}</Linhas><h3>Alergênicos</h3><Linhas>{ficha.alergenicos}</Linhas>{ficha.limitacoes && <><h3>Limitações</h3><Linhas>{ficha.limitacoes}</Linhas></>}
        </div></Janela>}
      </>}</Esperar>
    </div>
  );
}

const Teste = ({ children }: { children: string }) => <p className="faixa amarelo"><strong>Fase de teste.</strong> {children} Use dados inventados.</p>;

function EnviarReceita({ teste, aoFechar }: { teste: boolean; aoFechar: () => void }) {
  const f = useForm({ tipo: 'receita' as 'receita' | 'dica', titulo: '', alimento: '', ingredientes: '', preparo: '', autor: '', consentimento: false });
  const comAviso = useAvisoLido(f);
  const receita = f.v.tipo === 'receita';
  return (
    <Janela titulo="Enviar receita ou dica" aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => { await comAviso((versaoAviso) => pedir('POST', '/api/receitas', { ...f.v, versaoAviso })); avisar('Recebemos! A equipe vai revisar antes de publicar.'); aoFechar(); })}>
        {teste && <Teste>O que você enviar agora não entra no livro de verdade.</Teste>}
        <Escolha f={f} nome="tipo" rotulo="O que você quer contar?" classe="dois-cartoes" opcoes={[{ valor: 'receita', titulo: 'Uma receita' }, { valor: 'dica', titulo: 'Uma dica' }]} />
        <Texto f={f} nome="titulo" rotulo={receita ? 'Nome da receita' : 'Título da dica'} /><Texto f={f} nome="alimento" rotulo="Qual alimento ela aproveita?" opcional />
        {receita && <Texto f={f} nome="ingredientes" rotulo="Ingredientes" area linhas={5} dica="Um por linha." />}<Texto f={f} nome="preparo" rotulo={receita ? 'Como se faz' : 'A dica'} area linhas={5} />
        <Texto f={f} nome="autor" rotulo="Como quer aparecer no livro?" dica="Todo mundo vai ver. Em branco, sai sem nome. Se você tem menos de 18 anos, use só um apelido ou deixe em branco." opcional />
        <p className="dica">Se mudar de ideia, tiramos seu nome do site e das próximas versões do livro. Cópias já baixadas não podem ser recolhidas. Veja o <Link to="/privacidade#receita" target="_blank">aviso de privacidade</Link>.</p>
        <Marcar f={f} nome="consentimento">Autorizo a equipe a revisar e publicar este texto, com o nome que informei, no site e no livro gratuito. O livro pode ser copiado e adaptado por outras pessoas, com crédito e sem venda.</Marcar>
        <Enviar f={f}>Enviar</Enviar>
      </form>
    </Janela>
  );
}

export function LivroPublico() {
  const q = useQuery({ queryKey: ['livro'], queryFn: () => pedir<LivroReceitas>('GET', '/api/livro'), retry: false });
  const { data: s } = useSite();
  if (q.error) return <div className="estreita"><Vazio titulo="O livro ainda não está pronto" figura={<Horti tipo="abobora" className="g" />}><p>{q.error.message}</p><Link className="botao" to="/aprender">Ver receitas</Link></Vazio></div>;
  return <div className="pagina pilha larga"><Esperar q={q}>{(l) => s && <>
    <div className="linha entre nao-imprimir"><Link className="voltar" to="/aprender">Aprender</Link><div className="linha"><BotaoQr url={`${location.origin}/livro`} titulo="Livro de receitas">QR Code</BotaoQr><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Salvar em PDF</button></div></div>
    <Livro l={l} projeto={s.projeto} foto={(id) => `/api/livro/fotos/${id}`} /></>}</Esperar></div>;
}

function Inscricao({ o, aoFechar }: { o: OficinaPublica; aoFechar: () => void }) {
  const f = useForm(pessoaVazia);
  const [pronto, setPronto] = useState(false);
  const menor = f.v.menor === 'sim', soAdultos = useSoAdultos(f);
  const comAviso = useAvisoLido(f);
  const aviso = <Link to="/privacidade" target="_blank">aviso de privacidade</Link>;
  // A resposta é a mesma quando o nome já estava na lista: dizer isso revelaria quem vai à oficina.
  // Com chave própria, a janela é nova: abre no topo, e o leitor de tela anuncia o título.
  if (pronto) return <Janela key="pronto" titulo="Recebemos seu pedido" aoFechar={aoFechar}><div className="pilha">
    <p><strong>{o.titulo}</strong>, {extenso(o.data)}{o.local && `, ${o.local}`}.</p>
    {menor && <p className="faixa amarelo"><strong>Leve a ficha assinada pelo responsável.</strong> A equipe entrega a ficha antes da oficina.</p>}
    <p>Se este nome já estava na lista, vale a primeira inscrição. Se você tem o mesmo nome de outra pessoa, fale com a equipe.</p><button className="botao" onClick={aoFechar}>Entendi</button></div></Janela>;
  return (
    <Janela titulo={o.titulo} aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => { await comAviso((versaoAviso) => pedir('POST', `/api/oficinas/${o.id}/inscricoes`, { ...paraEnviar(f.v), versaoAviso })); await consultas.invalidateQueries({ queryKey: ['site'] }); setPronto(true); })}>
        <p>{extenso(o.data)}</p>
        {o.teste && <Teste>Esta oficina é só um exemplo e não vai acontecer.</Teste>}
        <CamposPessoa f={f} peloSite nova />
        {!soAdultos && <><Marcar f={f} nome="consentimento">{menor ? <>Eu e meu responsável lemos o {aviso} e autorizamos o uso destes dados</> : <>Li o {aviso} e autorizo o uso dos meus dados</>} para organizar a oficina, fazer a chamada e contar quantas pessoas participaram.</Marcar>
        <Enviar f={f}>Pedir inscrição</Enviar></>}
      </form>
    </Janela>
  );
}

async function depoisDeEntrar(u: Sessao) {
  trocarCaderno(null);
  consultas.setQueryData<Site>(['site'], (s) => s && { ...s, usuario: u, precisaConfigurar: false });
  consultas.removeQueries({ queryKey: ['equipe'] });
  consultas.removeQueries({ queryKey: ['receptor'] });
}

export function Entrar() {
  const f = useForm({ email: '', senha: '' });
  const ir = useNavigate();
  const { data: s } = useSite();
  const de = (useLocation().state as { de?: string } | null)?.de;
  const oficial = useSearchParams()[0].get('oficial');
  if (s?.usuario && oficial) return <Navigate to={`${s.usuario.perfil === 'receptor' ? '/receber' : '/equipe/ajustes'}?oficial=${oficial}`} replace />;
  if (s?.usuario) return <Navigate to={s.usuario.perfil === 'receptor' ? '/receber' : de ?? '/equipe'} replace />;
  if (s?.precisaConfigurar) return <Navigate to="/configurar" replace />;
  return (
    <div className="porta"><Horti tipo="pimentao" className="g" />
      <form className="cartao pilha" onSubmit={f.enviar(async () => { const u = await pedir<Sessao>('POST', '/api/sessao', f.v); await depoisDeEntrar(u); await ir(u.perfil === 'receptor' ? '/receber' : de ?? '/equipe', { replace: true }); })}>
        <h1>Entrar</h1><p>Para a equipe do projeto e instituições que recebem alimentos. Quem doa não precisa de senha.</p>
        {s?.loginOficial && <><AvisoOficial nome={s.loginOficial} /><a className="botao" href="/api/oficial/entrar"><ShieldCheck aria-hidden="true" /> Entrar com {s.loginOficial}</a><p className="ou">ou com e-mail e senha</p></>}
        <Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="username" /><Texto f={f} nome="senha" rotulo="Senha" type="password" autoComplete="current-password" dica="Esqueceu? Peça à coordenação uma senha nova." />
        <Enviar f={f} classe={s?.loginOficial ? 'claro' : ''}>Entrar</Enviar>
      </form></div>
  );
}

export function Configurar() {
  const f = useForm({ codigo: '', nome: '', email: '', senha: '' });
  const ir = useNavigate();
  const { data: s } = useSite();
  if (s && !s.precisaConfigurar) return <Navigate to={s.usuario ? '/equipe' : '/entrar'} replace />;
  return (
    <div className="porta"><Horti tipo="abobora" className="g" />
      <form className="cartao pilha" onSubmit={f.enviar(async () => { await depoisDeEntrar(await pedir<Sessao>('POST', '/api/configuracao', f.v)); await ir('/equipe', { replace: true }); })}>
        <h1>Primeiro acesso</h1><p>Crie o acesso da coordenação. O código aparece na janela onde o sistema foi aberto.</p>
        <Texto f={f} nome="codigo" rotulo="Código" autoComplete="off" /><Texto f={f} nome="nome" rotulo="Seu nome" autoComplete="name" /><Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="username" />
        <Texto f={f} nome="senha" rotulo="Senha" type="password" autoComplete="new-password" dica={regraDaSenha('coordenacao')} /><Enviar f={f}>Criar acesso</Enviar>
      </form></div>
  );
}

export const NaoEncontrada = () => <div className="assistente pronto"><Horti tipo="batata" className="g" /><h1>Esta página não existe</h1><p>O endereço pode ter mudado.</p><Link className="botao" to="/">Voltar ao início</Link></div>;

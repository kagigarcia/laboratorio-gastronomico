import { CalendarDays, MapPin, Plus, Printer } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { equipe, useAcao, useEquipe } from '../api.ts';
import { versaoDoAviso } from '../aviso.ts';
import { CamposPessoa, paraEnviar, pessoaDe, pessoaVazia, useSoAdultos } from '../pessoa.tsx';
import { BotaoQr } from '../qrcode.tsx';
import { dia, extenso, hoje, instante, lerG, lerNumero, numero, paraCampo, paraDataHora, plural } from '../formato.ts';
import type { Avaliacao, Estudante, Formacao, Inscricao, MomentoAvaliacao, Oficina, SituacaoOficina } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Esperar, Janela, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { ate, LinksOficina } from './Fichas.tsx';
import { useCoordenacao } from './Moldura.tsx';

const SITUACAO: Record<SituacaoOficina, [string, Tom]> = { planejada: ['Planejada', 'cinza'], aberta: ['Inscrições abertas', 'amarelo'], realizada: ['Realizada', 'cheio'], cancelada: ['Cancelada', 'tomate'] };

const Situacao = ({ o }: { o: Oficina }) => { const [nome, tom] = o.situacao === 'aberta' && o.prazoEncerrado ? ['Prazo encerrado sem chamada', 'tomate'] as const : SITUACAO[o.situacao]; return <Selo tom={tom}>{nome}</Selo>; };

export function Oficinas() {
  const q = useEquipe<Formacao>('/formacao');
  const [nova, setNova] = useState(false);
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Oficinas</h1><p className="abre">Gratuitas e abertas ao público. Aqui ficam as inscrições, a chamada e a avaliação.</p></div><button className="botao" onClick={() => setNova(true)}><Plus aria-hidden="true" /> Nova oficina</button></header>
      <Esperar q={q}>{(r) => (r.oficinas.length === 0 ? <Vazio titulo="Nenhuma oficina marcada" /> : <div className="grade">{r.oficinas.map((o) => <Link key={o.id} to={`/equipe/formacao/${o.id}`} className="cartao pilha curta"><Situacao o={o} /><h2>{o.titulo}</h2><span className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</span>
        <span>{o.situacao === 'realizada' ? plural(o.inscricoes.filter((i) => i.presente).length, 'pessoa presente', 'pessoas presentes') : o.vagas ? `${o.inscricoes.length} de ${o.vagas} vagas preenchidas` : plural(o.inscricoes.length, 'pessoa inscrita', 'pessoas inscritas')}</span></Link>)}</div>)}</Esperar>
      {nova && <EditarOficina o={null} aoFechar={() => setNova(false)} />}</div>
  );
}

function EditarOficina({ o, aoFechar }: { o: Oficina | null; aoFechar: () => void }) {
  const f = useForm({ titulo: o?.titulo ?? '', descricao: o?.descricao ?? '', data: paraDataHora(o?.data ?? null), local: o?.local ?? 'CEET Vasco Coutinho', vagas: paraCampo(o?.vagas), situacao: o?.situacao ?? 'aberta' as SituacaoOficina });
  const salvar = useAcao((c: object) => equipe(o ? 'PUT' : 'POST', `/oficinas${o ? `/${o.id}` : ''}`, c));
  const ano = Number(hoje().slice(0, 4));
  return (
    <Janela titulo={o ? 'Editar oficina' : 'Nova oficina'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, data: f.v.data ? instante(f.v.data.slice(0, 10), f.v.data.slice(11, 16)) : null, vagas: lerG(f.v.vagas, 'vagas', 'Vagas') }); avisar('Oficina salva.'); aoFechar(); })}>
      <Texto f={f} nome="titulo" rotulo="Título" /><Texto f={f} nome="descricao" rotulo="O que as pessoas vão aprender" area linhas={3} opcional /><div className="dois"><Texto f={f} nome="data" rotulo="Dia e hora" dica={o?.prazoEncerrado ? 'A data nova reabre a chamada. As respostas da avaliação que já apareceram não mudam mais.' : undefined} type="datetime-local" min={`${ano - 5}-01-01T00:00`} max={`${ano + 5}-12-31T23:59`} /><Texto f={f} nome="vagas" rotulo="Vagas" inputMode="numeric" opcional /></div><Texto f={f} nome="local" rotulo="Local" opcional />
      <Seletor f={f} nome="situacao" rotulo="Situação" dica="A oficina vira “realizada” quando a chamada é salva." opcoes={(['planejada', 'aberta', ...(o?.situacao === 'realizada' ? ['realizada'] : []), 'cancelada'] as SituacaoOficina[]).map((k) => [k, SITUACAO[k][0]])} /><Enviar f={f}>Salvar oficina</Enviar></form></Janela>
  );
}

export function OficinaPagina() {
  const { id } = useParams();
  const q = useEquipe<Formacao>('/formacao');
  return <Esperar q={q}>{(r) => { const o = r.oficinas.find((x) => String(x.id) === id); return o ? <Detalhe key={o.id} o={o} /> : <Vazio titulo="Oficina não encontrada neste caderno"><Link className="botao" to="/equipe/formacao">Ver oficinas</Link></Vazio>; }}</Esperar>;
}

function Detalhe({ o }: { o: Oficina }) {
  const coord = useCoordenacao();
  const [janela, setJanela] = useState<'editar' | 'incluir' | 'apagar' | null>(null);
  const [pessoa, setPessoa] = useState<number | null>(null);
  const [marcados, setMarcados] = useState(() => new Set(o.inscricoes.filter((i) => i.presente).map((i) => i.id)));
  const vieram = o.inscricoes.filter((i) => marcados.has(i.id)).map((i) => i.id);
  const chamada = useAcao(() => equipe('PUT', `/oficinas/${o.id}/presenca`, { presentes: vieram }));
  const apagar = useAcao(() => equipe('DELETE', `/oficinas/${o.id}/contatos`));
  const abriu = !!o.data && paraDataHora(o.data).slice(0, 10) <= hoje() && o.situacao !== 'cancelada';
  const aberta = abriu && !o.prazoEncerrado;
  const terminou = o.situacao === 'cancelada' || (!!o.data && new Date(o.data) < new Date());
  const semFicha = o.inscricoes.filter((i) => i.menor && !i.autorizacaoEm).length;
  const nasFotos = o.inscricoes.filter((i) => i.imagemAutorizada).map((i) => i.nome);
  const ficha = o.inscricoes.find((i) => i.id === pessoa);
  const alternar = (id: number) => setMarcados((m) => { const n = new Set(m); if (!n.delete(id)) n.add(id); return n; });
  return (
    <div className="pilha larga"><Voltar para="/equipe/formacao">Oficinas</Voltar>
      <header className="linha entre"><div><Situacao o={o} /><h1>{o.titulo}</h1><p className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</p>{o.local && <p className="com-icone"><MapPin aria-hidden="true" /> {o.local}</p>}</div><button className="botao claro" onClick={() => setJanela('editar')}>Editar</button></header>
      <section className="pilha"><div className="linha entre"><h2>{abriu ? 'Chamada' : 'Inscritos'}</h2>{o.situacao !== 'cancelada' && !o.prazoEncerrado && <button className="botao claro menor" onClick={() => setJanela('incluir')}><Plus aria-hidden="true" /> Incluir pessoa</button>}</div>
        <Prazo o={o} abriu={abriu} />
        {semFicha > 0 && <p className="faixa tomate"><strong>{semFicha === 1 ? 'Falta a ficha assinada de uma pessoa menor de 18 anos.' : `Faltam as fichas assinadas de ${semFicha} pessoas menores de 18 anos.`}</strong> Quando o papel chegar, abra a ficha e marque.</p>}
        {aberta && <p className="dica">Toque em quem veio. A mesma pessoa em duas oficinas conta uma vez.</p>}
        {o.inscricoes.length === 0 ? <Vazio titulo={o.prazoEncerrado ? 'Ninguém foi inscrito' : 'Ninguém inscrito ainda'} /> : <ul className="chamada">{o.inscricoes.map((i) => <li key={i.id}><label><input type="checkbox" disabled={!aberta} checked={marcados.has(i.id)} onChange={() => alternar(i.id)} /><span><strong>{i.nome}</strong>{i.contato && <small>{i.contato}</small>}{i.menor && <small>Menor de 18, com {[i.responsavel ?? 'responsável', i.contatoResponsavel].filter(Boolean).join(', ')}</small>}{i.menor && !i.autorizacaoEm && <small className="falta">Falta a ficha assinada</small>}</span></label>{!i.apagado && <button type="button" className="elo" onClick={() => setPessoa(i.id)} aria-label={`Abrir a ficha de ${i.nome}`}>Abrir ficha</button>}</li>)}</ul>}
        {chamada.error && <p className="faixa tomate" role="alert">{chamada.error.message}</p>}
        {aberta && o.inscricoes.length > 0 && <div className="linha"><button className="botao" disabled={chamada.isPending} onClick={() => chamada.mutate(undefined, { onSuccess: () => avisar('Chamada salva.') })}>Salvar chamada ({vieram.length})</button><button className="elo" onClick={() => setMarcados(new Set(o.inscricoes.map((i) => i.id)))}>Marcar todos</button></div>}
        {coord && terminou && o.temContatos && <div><button className="elo perigoso" onClick={() => setJanela('apagar')}>Apagar os contatos</button></div>}</section>
      {o.situacao !== 'cancelada' && <Avaliacoes o={o} />}
      <Anexos tipo="oficina" alvo={o.id} titulo="Lista assinada e fotos" dica={nasFotos.length ? `Nas fotos, só pode aparecer quem autorizou: ${nasFotos.join(', ')}.` : 'Ninguém autorizou aparecer em fotos ainda. Anexe só a lista assinada.'} />
      {janela === 'editar' && <EditarOficina o={o} aoFechar={() => setJanela(null)} />}
      {janela === 'incluir' && <Incluir o={o} aoFechar={() => setJanela(null)} />}
      {ficha && <FichaPessoa key={ficha.id} i={ficha} coord={coord} aoFechar={() => setPessoa(null)} />}
      {janela === 'apagar' && <Confirmar perigo titulo="Apagar os contatos?" texto={<p>Telefones, e-mails e nomes de responsáveis desta oficina serão apagados e não poderão ser recuperados. A lista de presença continua.</p>} botao="Apagar contatos" aoFechar={() => setJanela(null)} acao={() => apagar.mutateAsync()} />}
    </div>
  );
}

/** Autorizações, correção e saída da lista de uma pessoa inscrita. */
function FichaPessoa({ i, coord, aoFechar }: { i: Inscricao; coord: boolean; aoFechar: () => void }) {
  const f = useForm({ responsavel: !!i.autorizacaoEm, imagem: i.imagemAutorizada });
  const salvar = useAcao(() => equipe('PUT', `/inscricoes/${i.id}/autorizacoes`, f.v));
  const retirar = useAcao(() => equipe('DELETE', `/inscricoes/${i.id}`));
  const apagar = useAcao(() => equipe('DELETE', `/inscricoes/${i.id}/dados`));
  const [passo, setPasso] = useState<'corrigir' | 'retirar' | 'apagar' | null>(null);
  if (passo === 'corrigir') return <Corrigir i={i} aoFechar={aoFechar} />;
  if (passo === 'retirar') return <Confirmar perigo titulo={`Retirar ${i.nome} da lista?`} texto={<p>Use quando a pessoa desistiu ou o nome foi repetido. A inscrição sai desta oficina e a vaga fica livre.</p>} botao="Retirar da lista" aoFechar={aoFechar} acao={async () => { await retirar.mutateAsync(); avisar('Inscrição retirada.'); }} />;
  if (passo === 'apagar') return <Confirmar perigo titulo={`Apagar os dados de ${i.nome}?`} texto={<><p>Nome, contato e responsável saem de <strong>todas as oficinas</strong> deste caderno e não poderão ser recuperados. Onde a pessoa esteve presente, fica só a presença, sem nome, para a conta de participantes continuar certa.</p><p>Se outra pessoa tiver este mesmo nome completo, os dados dela também serão apagados. Listas assinadas e fotos anexadas não mudam: confira e exclua se for o caso.</p></>} botao="Apagar dados" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return <Janela titulo={i.nome} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Autorizações salvas.'); aoFechar(); })}>
    <p className="suave">Inscrição {i.peloSite ? 'pelo site' : 'feita pela equipe'}, em {dia(i.inscritaEm)}.{i.versaoAviso && ` Leu o aviso de privacidade de ${versaoDoAviso(i.versaoAviso)}.`}</p>
    <h3>Autorizações em papel</h3>
    {i.menor === null && <p>O prazo desta oficina já passou. Se uma ficha assinada chegou depois, peça à coordenação para registrar.</p>}
    {i.menor && <Marcar f={f} nome="responsavel">Recebi a ficha assinada por {i.responsavel ?? 'quem responde por esta pessoa'}.{i.autorizacaoEm && ` Conferida em ${dia(i.autorizacaoEm)}.`}</Marcar>}
    {(i.menor !== null || i.imagemAutorizada) && <><Marcar f={f} nome="imagem">{i.menor ? 'O responsável autorizou aparecer em fotos do projeto.' : 'Autorizou aparecer em fotos do projeto.'}</Marcar>
    <Enviar f={f}>Salvar autorizações</Enviar></>}
    <div className="linha">{coord && <button type="button" className="elo" onClick={() => setPasso('corrigir')}>Corrigir dados</button>}{!i.presente && <button type="button" className="elo" onClick={() => setPasso('retirar')}>Retirar da lista</button>}{coord && <button type="button" className="elo perigoso" onClick={() => setPasso('apagar')}>Apagar dados</button>}</div></form></Janela>;
}

function Corrigir({ i, aoFechar }: { i: Inscricao; aoFechar: () => void }) {
  const f = useForm(() => pessoaDe(i));
  const salvar = useAcao((c: object) => equipe('PUT', `/inscricoes/${i.id}`, c));
  return <Janela titulo="Corrigir dados" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(paraEnviar(f.v)); avisar('Dados corrigidos.'); aoFechar(); })}><CamposPessoa f={f} semResponsavel={!!i.menor && !i.responsavel} /><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

/** O papel pode ser impresso antes. O lançamento vai do dia da oficina até 72 horas depois. */
function Prazo({ o, abriu }: { o: Oficina; abriu: boolean }) {
  if (o.situacao === 'cancelada') return null;
  if (o.prazoEncerrado) return <p className="faixa"><strong>Lançamento encerrado em {ate(o.lancarAte!)}</strong>, 72 horas depois da oficina. Chamada e respostas não mudam mais.</p>;
  return <div className={`faixa ${abriu ? 'amarelo' : ''}`}>{o.lancarAte && (abriu ? <p><strong>Lance a chamada e as fichas até {ate(o.lancarAte)}.</strong></p> : <p>A chamada e a avaliação abrem no dia da oficina e fecham em {ate(o.lancarAte)}. As fichas em papel já podem ser impressas.</p>)}<LinksOficina o={o} /></div>;
}

const enderecoAvaliacao = (codigo: string) => `${location.origin}/avaliar/${codigo}`;

function Avaliacoes({ o }: { o: Oficina }) {
  const q = useEquipe<Avaliacao>(`/oficinas/${o.id}/avaliacao`);
  const coord = useCoordenacao();
  const [janela, setJanela] = useState<'encerrar' | 'apagar' | null>(null);
  const encerrar = useAcao(() => equipe('POST', `/oficinas/${o.id}/avaliacao/encerramento`));
  const limpar = useAcao(() => equipe('DELETE', `/oficinas/${o.id}/avaliacao`));
  return (
    <section className="pilha"><h2>Avaliação da turma</h2><p className="dica">Seis perguntas rápidas, iguais no começo e no fim da oficina. Ninguém escreve o nome: o resultado compara a turma, não cada pessoa.</p>
      <Esperar q={q}>{(a) => { const total = a.antes.respostas + a.depois.respostas; return <>
        {!a.encerrada && <div className="linha"><BotaoQr url={enderecoAvaliacao(a.codigo)} titulo="Avaliação da oficina">Mostrar QR Code</BotaoQr><Link className="botao claro menor" to={`/avaliar/${a.codigo}`}>Lançar respostas</Link><Link className="botao claro menor" to={`/equipe/formacao/${o.id}/avaliacao`}><Printer aria-hidden="true" /> Cartaz e papel</Link></div>}
        {total === 0 ? <p>{a.encerrada ? 'Ninguém respondeu dentro do prazo.' : 'Ainda não há respostas. O questionário abre no dia da oficina.'}</p> : <>
          {!a.encerrada && <div className="cartao pilha curta"><p>Chegaram {plural(a.antes.respostas, 'resposta', 'respostas')} de antes e {a.depois.respostas} de depois. {a.depois.respostas >= 3 ? 'Quando todo mundo responder, encerre para ver o resultado.' : 'O resultado aparece depois de encerrar, com pelo menos três respostas no fim, para ninguém ser identificado.'}</p>{a.depois.respostas >= 3 && <div><button className="botao" onClick={() => setJanela('encerrar')}>Encerrar e ver o resultado</button></div>}</div>}
          {a.momentoEncerrado && <p className="faixa">A data foi corrigida depois do prazo. As respostas de <strong>{a.momentoEncerrado === 'antes' ? 'antes' : 'depois'}</strong> da oficina já tinham aparecido e não mudam mais. As de {a.momentoEncerrado === 'antes' ? 'depois' : 'antes'} ainda podem ser lançadas.</p>}
          {a.encerrada && <div className="grade">{([['Antes', a.antes], ['Depois', a.depois]] as [string, MomentoAvaliacao][]).map(([t, m]) => <div key={t} className="cartao pilha curta"><h3>{t}</h3>{m.respostas === 0 ? <p>Sem respostas.</p> : m.media === null ? <p>{plural(m.respostas, 'resposta', 'respostas')}. Com menos de três, o resultado não aparece, para ninguém ser identificado.</p> : <><p className="numero-grande">{numero(m.media)} <small>de {a.total} acertos, em média</small></p><p className="suave">{plural(m.respostas, 'resposta', 'respostas')}. {preparo(m)}</p></>}</div>)}</div>}
          {a.perguntas.length > 0 && <div className="rolar"><table><thead><tr><th>Quem acertou cada pergunta</th><th className="num">Antes</th><th className="num">Depois</th></tr></thead><tbody>{a.perguntas.map((p) => <tr key={p.pergunta}><td>{p.pergunta}</td>{([[p.antes, a.antes], [p.depois, a.depois]] as const).map(([v, m], n) => <td key={n} className="num junto">{v === null ? '—' : `${v} de ${m.respostas}`}</td>)}</tr>)}</tbody></table></div>}
          {a.comentarios.length > 0 && <div><h3>O que melhorar</h3><ul className="topicos">{a.comentarios.map((c, i) => <li key={i}>{c}</li>)}</ul></div>}
          {coord && <div><button className="elo perigoso" onClick={() => setJanela('apagar')}>Apagar todas as respostas</button></div>}
        </>}
        {janela === 'encerrar' && <Confirmar titulo="Encerrar a avaliação?" texto={<p>Depois disso ninguém mais responde, nem no papel. Confira se todas as fichas já foram lançadas.</p>} botao="Encerrar e ver o resultado" aoFechar={() => setJanela(null)} acao={() => encerrar.mutateAsync()} />}
        {janela === 'apagar' && <Confirmar perigo titulo="Apagar as respostas?" texto={<p>Use só se alguém respondeu por engano. Todas as {total} respostas desta oficina serão apagadas e não poderão ser recuperadas.</p>} botao="Apagar respostas" aoFechar={() => setJanela(null)} acao={() => limpar.mutateAsync()} />}
      </>; }}</Esperar></section>
  );
}
export const ForaDaSoma = ({ n }: { n: number }) => (n > 0 ? <p className="suave">{plural(n, 'oficina ficou', 'oficinas ficaram')} fora da soma, com avaliação aberta ou menos de três respostas.</p> : null);
/** Vazio quando há menos de três respostas. */
export const preparo = (m: MomentoAvaliacao) => (m.preparados === null ? '' : `Sentem-se preparados: ${m.preparados} sim, ${m.emParte} em parte e ${m.aindaNao} ainda não.`);

function Incluir({ o, aoFechar }: { o: Oficina; aoFechar: () => void }) {
  const f = useForm(pessoaVazia);
  const salvar = useAcao((c: object) => equipe('POST', `/oficinas/${o.id}/inscricoes`, c));
  const menor = f.v.menor === 'sim', soAdultos = useSoAdultos(f);
  return <Janela titulo="Incluir pessoa" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(paraEnviar(f.v)); avisar(menor ? `${f.v.nome} na lista. Confira a ficha do responsável.` : `${f.v.nome} na lista.`); aoFechar(); })}><CamposPessoa f={f} nova />{!soAdultos && <><Marcar f={f} nome="consentimento">{menor ? 'A pessoa e o responsável leram o aviso de privacidade e autorizaram.' : 'A pessoa leu o aviso de privacidade e autorizou.'}</Marcar><Enviar f={f}>Incluir</Enviar></>}</form></Janela>;
}

export function Estudantes() {
  const q = useEquipe<Formacao>('/formacao');
  const coord = useCoordenacao();
  const [est, setEst] = useState<Estudante | 'novo' | null>(null);
  const [atividade, setAtividade] = useState(false);
  const [apagar, setApagar] = useState<number | null>(null);
  const [corrigir, setCorrigir] = useState<Formacao['atividades'][number] | null>(null);
  const excluir = useAcao((id: number) => equipe('DELETE', `/atividades/${id}`));
  const ativos = (r: Formacao) => r.estudantes.filter((e) => !e.apagado);
  return (
    <div className="pilha larga"><header><h1>Estudantes</h1><p className="abre">Quem participa das atividades supervisionadas.</p></header>
      <Esperar q={q}>{(r) => <>
        <section className="pilha"><div className="linha entre"><h2>Turma</h2>{coord && <button className="botao claro menor" onClick={() => setEst('novo')}><Plus aria-hidden="true" /> Cadastrar</button>}</div>
          {r.estudantes.length === 0 ? <Vazio titulo="Nenhum estudante cadastrado">{!coord && <p>O cadastro é feito pela coordenação.</p>}</Vazio> : <ul className="lista">{r.estudantes.map((e) => <li key={e.id}><span className="figura">{e.nome[0]}</span><div><strong>{e.nome}</strong><span>{[e.turma, e.bolsista && 'bolsista', plural(e.atividades, 'atividade', 'atividades'), e.notaAntes !== null && `avaliação ${paraCampo(e.notaAntes)} → ${paraCampo(e.notaDepois) || '?'}`].filter(Boolean).join(' · ')}</span></div>{!e.autorizacao && !e.apagado && <Selo tom="amarelo">Falta autorização</Selo>}{coord && !e.apagado && <button className="botao claro menor" onClick={() => setEst(e)} aria-label={`Editar ${e.nome}`}>Editar</button>}</li>)}</ul>}</section>
        <section className="pilha"><div className="linha entre"><h2>Atividades</h2>{ativos(r).length > 0 && <button className="botao menor" onClick={() => setAtividade(true)}><Plus aria-hidden="true" /> Registrar atividade</button>}</div>
          {r.atividades.length === 0 ? <Vazio titulo="Nenhuma atividade registrada" /> : <ul className="lista">{r.atividades.map((a) => <li key={a.id}><span className="figura">{dia(a.data).slice(0, 2)}</span><div><strong>{a.descricao}</strong><span>{dia(a.data)}, com {a.supervisao}. {a.estudantes.join(', ')}</span></div>{coord && <><button className="elo" onClick={() => setCorrigir(a)}>Corrigir</button><button className="elo perigoso" onClick={() => setApagar(a.id)}>Excluir</button></>}</li>)}</ul>}</section>
        {atividade && <NovaAtividade r={r} aoFechar={() => setAtividade(false)} />}
      </>}</Esperar>
      {corrigir && <CorrigirAtividade a={corrigir} aoFechar={() => setCorrigir(null)} />}
      {est && <EditarEstudante e={est === 'novo' ? null : est} aoFechar={() => setEst(null)} />}
      {apagar !== null && <Confirmar perigo titulo="Excluir esta atividade?" texto={<p>O registro será apagado e não poderá ser recuperado.</p>} botao="Excluir atividade" aoFechar={() => setApagar(null)} acao={() => excluir.mutateAsync(apagar)} />}</div>
  );
}

function EditarEstudante({ e, aoFechar }: { e: Estudante | null; aoFechar: () => void }) {
  const f = useForm({ nome: e?.nome ?? '', turma: e?.turma ?? '', bolsista: e?.bolsista ?? false, autorizacao: e?.autorizacao ?? '', notaAntes: paraCampo(e?.notaAntes), notaDepois: paraCampo(e?.notaDepois) });
  const salvar = useAcao((c: object) => equipe(e ? 'PUT' : 'POST', `/estudantes${e ? `/${e.id}` : ''}`, c));
  const apagar = useAcao(() => equipe('DELETE', `/estudantes/${e!.id}/dados`));
  const [apagando, setApagando] = useState(false);
  if (apagando) return <Confirmar perigo titulo={`Apagar os dados de ${e!.nome}?`} texto={<><p>Nome, turma e autorização serão apagados e não poderão ser recuperados. As atividades e as notas continuam nas somas, sem dizer de quem são.</p><p>O nome pode continuar em Quem faz, ensaios, relatórios e oficinas: procure em Ajustes, Dados de uma pessoa.</p></>} botao="Apagar dados" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return <Janela titulo={e ? e.nome : 'Cadastrar estudante'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, notaAntes: lerNumero(f.v.notaAntes, 'notaAntes', 'Avaliação antes'), notaDepois: lerNumero(f.v.notaDepois, 'notaDepois', 'Avaliação depois') }); avisar('Estudante salvo.'); aoFechar(); })}>
    <Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="turma" rotulo="Turma" opcional /><Texto f={f} nome="autorizacao" rotulo="Autorização institucional" dica="Onde o documento está guardado. Sem ela, a pessoa não entra em atividades." /><Marcar f={f} nome="bolsista">É bolsista do projeto</Marcar>
    <div className="dois"><Texto f={f} nome="notaAntes" rotulo="Avaliação antes" inputMode="decimal" dica="De 0 a 10." opcional /><Texto f={f} nome="notaDepois" rotulo="Avaliação depois" inputMode="decimal" opcional /></div><Enviar f={f}>Salvar</Enviar>{e && <button type="button" className="elo perigoso" onClick={() => setApagando(true)}>Apagar dados pessoais</button>}</form></Janela>;
}

/** O dia e quem participou continuam como foram registrados. */
function CorrigirAtividade({ a, aoFechar }: { a: Formacao['atividades'][number]; aoFechar: () => void }) {
  const f = useForm({ descricao: a.descricao, supervisao: a.supervisao });
  const salvar = useAcao(() => equipe('PUT', `/atividades/${a.id}`, f.v));
  return <Janela titulo="Corrigir atividade" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Atividade corrigida.'); aoFechar(); })}>
    <Texto f={f} nome="descricao" rotulo="O que foi feito" /><Texto f={f} nome="supervisao" rotulo="Quem supervisionou" autoComplete="off" /><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

function NovaAtividade({ r, aoFechar }: { r: Formacao; aoFechar: () => void }) {
  const f = useForm({ data: hoje(), descricao: '', supervisao: '', estudantes: [] as number[] });
  const salvar = useAcao((c: object) => equipe('POST', '/atividades', c));
  return <Janela titulo="Registrar atividade" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, data: f.v.data || null }); avisar('Atividade registrada.'); aoFechar(); })}>
    <Texto f={f} nome="descricao" rotulo="O que foi feito" /><div className="dois"><Texto f={f} nome="data" rotulo="Dia" type="date" max={hoje()} /><Texto f={f} nome="supervisao" rotulo="Quem supervisionou" /></div>
    <fieldset className="pilha curta" data-campo="estudantes" tabIndex={-1}><legend>Quem participou</legend>{r.estudantes.filter((e) => !e.apagado).map((e) => <label key={e.id} className="marcar"><input type="checkbox" checked={f.v.estudantes.includes(e.id)} onChange={(x) => f.mudar('estudantes', x.target.checked ? [...f.v.estudantes, e.id] : f.v.estudantes.filter((i) => i !== e.id))} /><span>{e.nome}</span></label>)}{f.erro?.campo === 'estudantes' && <p className="erro">{f.erro.texto}</p>}</fieldset>
    <Enviar f={f}>Registrar</Enviar></form></Janela>;
}

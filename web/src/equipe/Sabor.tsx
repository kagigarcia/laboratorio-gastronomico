import { Plus } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { consultas, equipe, useAcao, useEquipe } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { extenso, hoje, instante, lerG, numero, paraDataHora, plural, quando } from '../formato.ts';
import { BotaoQr } from '../qrcode.tsx';
import { ASPECTOS, AUTONOMIA, enderecoAutoavaliacao, enderecoProva, ESCALA, PONTOS } from '../sabor.ts';
import type { Autoavaliacao, Autonomia, Contagem, Criado, Laboratorio, Prova, TipoProva } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Medidor, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { ate } from './Fichas.tsx';
import { useCoordenacao } from './Moldura.tsx';

const QUEM: Record<TipoProva, string> = { aula: 'Com a turma, em aula', convidados: 'Com convidados' };
const abriu = (p: Prova) => paraDataHora(p.data).slice(0, 10) <= hoje();
const situacao = (p: Prova): [string, Tom] => p.respostas >= p.pessoas ? ['Completa', 'verde'] : p.encerrada ? ['Encerrada', 'cinza'] : abriu(p) ? ['Aberta', 'amarelo'] : ['Marcada', 'cinza'];

export function Provas() {
  const q = useEquipe<Prova[]>('/provas');
  const [nova, setNova] = useState(false);
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Prova de sabor</h1><p className="abre">Cada pessoa dá notas de 1 a 9, sem escrever o nome. Só entram protótipos seguros e com alergênicos informados.</p></div><button className="botao" onClick={() => setNova(true)}><Plus aria-hidden="true" /> Marcar prova</button></header>
      <Esperar q={q}>{(l) => l.length === 0 ? <Vazio titulo="Nenhuma prova marcada" figura={<Horti tipo="mamao" className="g" />}><p>Escolha um protótipo com a ficha completa para começar.</p></Vazio>
        : <ul className="lista">{l.map((p) => <li key={p.id}><Horti tipo={desenhoDe(p.prototipo)} /><div><Link to={`/equipe/sabor/${p.id}`}><strong>{p.prototipo}</strong></Link><span>{quando(p.data)}, {QUEM[p.tipo].toLowerCase()}. {p.respostas} de {plural(p.pessoas, 'nota', 'notas')}</span></div><Selo tom={situacao(p)[1]}>{situacao(p)[0]}</Selo><Link className="botao claro menor" to={`/equipe/sabor/${p.id}`} aria-label={`Abrir a prova de ${p.prototipo}`}>Abrir</Link></li>)}</ul>}</Esperar>
      {nova && <Marcar p={null} aoFechar={() => setNova(false)} />}</div>
  );
}

function Marcar({ p, aoFechar }: { p: Prova | null; aoFechar: () => void }) {
  const lab = useEquipe<Laboratorio>('/laboratorio');
  const ir = useNavigate();
  const f = useForm({ prototipoId: p ? String(p.prototipoId) : '', tipo: p?.tipo ?? 'aula' as TipoProva | '', data: paraDataHora(p?.data ?? null), pessoas: p ? String(p.pessoas) : '', liberadoPor: p?.liberadoPor ?? '', aprovacaoCep: p?.aprovacaoCep ?? '' });
  const salvar = useAcao((c: object) => equipe<Criado>(p ? 'PUT' : 'POST', `/provas${p ? `/${p.id}` : ''}`, c));
  return <Janela titulo={p ? 'Editar prova' : 'Marcar prova'} aoFechar={aoFechar}><Esperar q={lab}>{(r) => {
    const prontos = r.prototipos.filter((x) => x.fichaCompleta);
    return prontos.length === 0 ? <div className="pilha"><p>Nenhum protótipo está com a ficha técnica completa. Preencha ingredientes, preparo, pontos de controle e alergênicos.</p><Link className="botao" to="/equipe/prototipos">Ver protótipos</Link></div>
      : <form className="pilha" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync({ ...f.v, prototipoId: Number(f.v.prototipoId) || null, tipo: f.v.tipo || null, data: f.v.data ? instante(f.v.data.slice(0, 10), f.v.data.slice(11, 16)) : null, pessoas: lerG(f.v.pessoas, 'pessoas', 'Quantas pessoas') }); avisar('Prova salva.'); aoFechar(); await ir(`/equipe/sabor/${x.id}`); })}>
        <Seletor f={f} nome="prototipoId" rotulo="O que vai ser provado" vazio="Escolha" opcoes={prontos.map((x) => [String(x.id), `${x.codigo}, ${x.nome}`])} />
        <Escolha f={f} nome="tipo" rotulo="Quem vai provar" classe="dois-cartoes" opcoes={[{ valor: 'aula', titulo: 'A turma, em aula', texto: 'As notas servem para ajustar a receita. Não são resultado de pesquisa.' }, { valor: 'convidados', titulo: 'Convidados', texto: 'Precisa de validação técnica e de aprovação do comitê de ética antes.' }]} />
        <div className="dois"><Texto f={f} nome="data" rotulo="Dia e hora" type="datetime-local" /><Texto f={f} nome="pessoas" rotulo="Quantas pessoas" inputMode="numeric" /></div>
        <Texto f={f} nome="liberadoPor" rotulo="Docente que conferiu e liberou" dica="Quem viu a ficha, as medições e a conservação antes de servir." />
        {f.v.tipo === 'convidados' && <Texto f={f} nome="aprovacaoCep" rotulo="Parecer do comitê de ética" placeholder="CAAE e número do parecer" />}<Enviar f={f}>Salvar</Enviar></form>;
  }}</Esperar></Janela>;
}

export function ProvaPagina() {
  const { id } = useParams();
  const q = useEquipe<Prova[]>('/provas');
  const coord = useCoordenacao();
  const ir = useNavigate();
  const [editar, setEditar] = useState(false);
  const [excluir, setExcluir] = useState(false);
  const [encerrar, setEncerrar] = useState(false);
  const [liberacao, setLiberacao] = useState(false);
  const fechar = useAcao(() => equipe('POST', `/provas/${id}/encerramento`));
  return <Esperar q={q}>{(l) => {
    const p = l.find((x) => String(x.id) === id);
    if (!p) return <Vazio titulo="Prova não encontrada neste caderno"><Link className="botao" to="/equipe/sabor">Ver provas</Link></Vazio>;
    return (
      <div className="pilha larga"><Voltar para="/equipe/sabor">Prova de sabor</Voltar>
        <header className="linha entre"><div className="linha"><Horti tipo={desenhoDe(p.prototipo)} className="m" /><div><h1>{p.prototipo}</h1><p className="abre">{extenso(p.data)}. {QUEM[p.tipo]}, {plural(p.pessoas, 'pessoa', 'pessoas')}.</p></div></div><Selo tom={situacao(p)[1]}>{situacao(p)[0]}</Selo></header>
        <section className="cartao pilha"><h2>Colher as notas</h2><p>{p.respostas} de {plural(p.pessoas, 'nota recebida', 'notas recebidas')}. {p.encerrada ? 'Ninguém mais pode dar notas.' : abriu(p) ? <>Lance até <strong className="junto">{ate(p.lancarAte)}</strong>.</> : 'O lançamento abre no dia da prova. As fichas já podem ser impressas.'}</p>
          <div className="linha">{!p.encerrada && <BotaoQr url={enderecoProva(p.codigo)} titulo={`Prova de sabor: ${p.prototipo}`}>Mostrar QR Code</BotaoQr>}{abriu(p) && !p.encerrada && <Link className="botao claro menor" to={`/provar/${p.codigo}`}>Lançar notas</Link>}{!p.encerrada && <Link className="botao claro menor" to={`/equipe/sabor/${p.id}/fichas`}>Fichas em papel</Link>}</div>
          <p className="suave">Liberado por {p.liberadoPor}.{p.aprovacaoCep && ` Comitê de ética: ${p.aprovacaoCep}.`}</p></section>
        <section className="cartao pilha"><h2>Resultado</h2>{p.medias ? <Resultado p={p} /> : p.encerrada ? <p>Com menos de três notas, as médias não aparecem: daria para saber a opinião de cada pessoa.</p>
          : <><p>As médias aparecem quando a prova é encerrada, com pelo menos três notas. Antes disso, daria para saber a opinião de cada pessoa.</p>{p.respostas >= 3 && <div><button className="botao" onClick={() => setEncerrar(true)}>Encerrar e ver o resultado</button></div>}</>}</section>
        {(p.respostas === 0 || coord) && <div className="linha">{p.respostas === 0 && <button className="botao claro" onClick={() => setEditar(true)}>Editar prova</button>}{coord && (p.respostas > 0 || p.encerrada) && <button className="elo" onClick={() => setLiberacao(true)}>Corrigir quem liberou</button>}{coord && <button className="elo perigoso" onClick={() => setExcluir(true)}>Excluir prova</button>}</div>}
        {editar && <Marcar p={p} aoFechar={() => setEditar(false)} />}
        {liberacao && <CorrigirLiberacao p={p} aoFechar={() => setLiberacao(false)} />}
        {encerrar && <Confirmar titulo="Encerrar a prova?" texto={<p>Depois disso ninguém mais dá notas, nem no papel. Confira se todas as fichas já foram lançadas.</p>} botao="Encerrar e ver o resultado" aoFechar={() => setEncerrar(false)} acao={() => fechar.mutateAsync()} />}
        {excluir && <Confirmar perigo titulo="Excluir esta prova?" texto={<p>{p.respostas ? `${plural(p.respostas, 'nota será apagada', 'notas serão apagadas')} e não ${p.respostas === 1 ? 'poderá' : 'poderão'} ser ${p.respostas === 1 ? 'recuperada' : 'recuperadas'}.` : 'Ela ainda não tem notas.'}</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await equipe('DELETE', `/provas/${p.id}`); avisar('Prova excluída.'); await consultas.invalidateQueries({ refetchType: 'none' }); await ir('/equipe/sabor'); }} />}
      </div>
    );
  }}</Esperar>;
}

/** Com notas ou depois do prazo, a prova não muda mais. O nome de quem liberou, sim. */
function CorrigirLiberacao({ p, aoFechar }: { p: Prova; aoFechar: () => void }) {
  const f = useForm({ liberadoPor: p.liberadoPor });
  const salvar = useAcao(() => equipe('PUT', `/provas/${p.id}/liberacao`, f.v));
  return <Janela titulo="Corrigir quem liberou" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Nome corrigido.'); aoFechar(); })}>
    <Texto f={f} nome="liberadoPor" rotulo="Docente que conferiu e liberou" dica="As notas e o resultado não mudam." autoComplete="off" /><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

function Resultado({ p }: { p: Prova }) {
  const maior = Math.max(...p.notas, 1);
  return <>
    <div className="dois"><div className="pilha curta"><h3>Média, de 1 a 9</h3>{ASPECTOS.map(([k, nome]) => <div key={k} className="indicador"><p><span>{nome}</span><strong>{numero(p.medias![k])}</strong></p><Medidor valor={p.medias![k]} meta={9} rotulo={`${nome}: ${numero(p.medias![k])} de 9`} /></div>)}</div>
      <div className="pilha curta"><h3>Nota geral de cada pessoa</h3><ol className="colunas">{p.notas.map((n, i) => <li key={i} title={`${ESCALA[i]}: ${plural(n, 'pessoa', 'pessoas')}`}><span>{n || ''}</span><i style={{ height: `${(n / maior) * 100}%` }} /><b>{i + 1}</b><span className="so-leitor">{ESCALA[i]}</span></li>)}</ol><p className="pontas"><span>{ESCALA[0]}</span><span>{ESCALA[8]}</span></p></div></div>
    {p.comentarios.length > 0 && <div className="pilha curta"><h3>Comentários</h3><ul className="topicos">{p.comentarios.map((c, i) => <li key={i}>{c}</li>)}</ul></div>}
    <p className="suave">{p.tipo === 'aula' ? 'Notas de aula servem para ajustar a receita. No relatório final sai só quantas pessoas provaram, sem as médias.' : 'As médias entram no relatório final, com o número do parecer.'}</p></>;
}

// ---------- Autoavaliação dos estudantes ----------

export function AutoavaliacaoPagina() {
  const q = useEquipe<Autoavaliacao>('/autoavaliacao');
  const coord = useCoordenacao();
  const [apagar, setApagar] = useState(false);
  const abrir = useAcao(() => equipe('POST', '/autoavaliacao/codigo'));
  const fechar = useAcao(() => equipe('DELETE', '/autoavaliacao/codigo'));
  const limpar = useAcao(() => equipe('DELETE', '/autoavaliacao'));
  return (
    <div className="pilha larga"><header><h1>Autoavaliação</h1><p className="abre">Os estudantes dizem, sem nome, o que já fazem sozinhos. Junto com a nota de antes e depois, mostra o que a turma aprendeu.</p></header>
      <Esperar q={q}>{(a) => <>
        <section className="cartao pilha"><h2>Questionário</h2><p>{a.respostas} de {plural(a.estudantes, 'estudante respondeu', 'estudantes responderam')}.</p>
          {(abrir.error ?? fechar.error) && <p className="faixa tomate" role="alert">{(abrir.error ?? fechar.error)!.message}</p>}
          <div className="linha">{a.codigo ? <><BotaoQr url={enderecoAutoavaliacao(a.codigo)} titulo="Autoavaliação dos estudantes">Mostrar QR Code</BotaoQr><Link className="botao claro menor" to={`/autoavaliacao/${a.codigo}`}>Lançar respostas</Link><Link className="botao claro menor" to="/equipe/autoavaliacao/fichas">Fichas em papel</Link><button className="elo" disabled={fechar.isPending} onClick={() => fechar.mutate(undefined, { onSuccess: () => avisar('Questionário fechado.') })}>Fechar questionário</button></>
            : <button className="botao" disabled={abrir.isPending} onClick={() => abrir.mutate(undefined, { onSuccess: () => avisar('Questionário aberto.') })}>Abrir questionário</button>}</div></section>
        <section className="cartao pilha"><h2>Como a turma se vê</h2>{!a.rendimento ? <p>{a.codigo ? 'Feche o questionário para ver o resultado. Ele aparece com pelo menos três respostas, para ninguém ser identificado.' : 'O resultado aparece com pelo menos três respostas, para ninguém ser identificado.'}</p> : <><TabelaAutonomia a={a} />
          {([['O que aprenderam e vão usar', a.aprendi], ['O que ainda é difícil', a.falta]] as const).map(([t, l]) => l.length > 0 && <div key={t} className="pilha curta"><h3>{t}</h3><ul className="topicos">{l.map((x, i) => <li key={i}>{x}</li>)}</ul></div>)}</>}
          {coord && a.respostas > 0 && <div><button className="elo perigoso" onClick={() => setApagar(true)}>Apagar respostas</button></div>}</section>
        {apagar && <Confirmar perigo titulo="Apagar todas as respostas?" texto={<p>{plural(a.respostas, 'resposta será apagada', 'respostas serão apagadas')} deste caderno. Não há como recuperar.</p>} botao="Apagar" aoFechar={() => setApagar(false)} acao={async () => { await limpar.mutateAsync(); avisar('Respostas apagadas.'); }} />}
      </>}</Esperar></div>
  );
}

export const TabelaAutonomia = ({ a }: { a: Autoavaliacao }) => <div className="rolar"><table><thead><tr><th>O que foi avaliado</th>{(Object.keys(AUTONOMIA) as Autonomia[]).map((k) => <th key={k} className="num">{AUTONOMIA[k]}</th>)}</tr></thead>
  <tbody>{PONTOS.map(([k, nome]) => { const c: Contagem | null = a[k]; return <tr key={k}><td>{nome}</td>{(Object.keys(AUTONOMIA) as Autonomia[]).map((x) => <td key={x} className="num">{c?.[x] ?? '—'}</td>)}</tr>; })}</tbody></table></div>;

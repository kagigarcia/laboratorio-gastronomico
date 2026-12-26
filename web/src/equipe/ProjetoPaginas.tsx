import { ArrowRight, Flag, Printer, Target } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { Marcos } from '../desenhos.tsx';
import { dia, hoje, kg, lerG, numero, periodo, plural, porcento } from '../formato.ts';
import type { Criado, Entrega, Indicador, Painel, PainelPublico, Relatorio, RelatorioCompleto, Site, SituacaoEntrega } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Linhas, Medidor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { BotaoQr } from '../qrcode.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';
import { ForaDaSoma, preparo } from './Pessoas.tsx';

export const valor = (i: Indicador) => `${numero(i.realizado, 2).replace(/,00$/, '')}${i.unidade ? ` ${i.unidade}` : ''}`;
const mesNome = (m: string) => new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${m}-15T12:00:00Z`));

export function Indicadores() {
  const q = useEquipe<Painel>('/painel');
  const { data: s } = useSite();
  const coord = useCoordenacao();
  const [publicar, setPublicar] = useState(false);
  const [metas, setMetas] = useState(false);
  const pub = useAcao(() => equipe('POST', '/publicacoes'));
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Indicadores</h1><p className="abre">As quatro metas da proposta, calculadas a partir do que a equipe registra.</p></div>{coord && s && <button className="botao claro" onClick={() => setMetas(true)}><Target aria-hidden="true" /> Mudar metas</button>}</header>
      <Esperar q={q}>{(p) => s && <>
        <section className="cartao pilha"><h2>Caminho até {s.projeto.alvos.massa} kg</h2><Marcos marcos={p.marcos} gramas={p.massa.totalG} proposta={s.projeto.metaKg} /></section>
        <div className="metas">{Object.entries(s.projeto.metas).map(([n, nome]) => <section key={n} className="cartao pilha"><h2>{nome}</h2>{p.indicadores.filter((i) => String(i.meta) === n).map((i) => <div key={i.id} className="indicador">
          <p><span>{i.nome}</span><strong>{valor(i)} <small>de {i.alvo ?? i.previsto}</small></strong></p><Medidor valor={i.realizado} meta={i.alvo ?? i.previsto} rotulo={i.nome} /><p className="suave">{i.alvo && <>Meta da equipe{i.alvoEm ? ` atingida em ${dia(i.alvoEm)}` : ''}. Proposta, {i.previsto}{i.unidade && ` ${i.unidade}`}: </>}{andamento(i, s)}{i.detalhe && ` · ${i.detalhe}`}</p></div>)}</section>)}</div>
        <section className="cartao pilha"><h2>Atualização do site</h2><p>O site mostra só os totais do caderno oficial que a coordenação publicar. São no mínimo três atualizações durante o projeto, uma por mês no máximo.</p>
          {p.publicacoes.length > 0 && <ul className="lista simples">{p.publicacoes.map((x) => <li key={x.mes}><div><strong>{mesNome(x.mes)}</strong><span>{resumo(x)}</span></div></li>)}</ul>}
          {coord && <div><button className="botao claro" onClick={() => setPublicar(true)}>Publicar atualização</button></div>}</section>
        {metas && <MudarMetas p={p} aoFechar={() => setMetas(false)} />}
        {publicar && <Confirmar titulo="Publicar no site?" texto={<><p>Estes totais ficam visíveis para todos: <strong>{resumo(p.previa)}</strong>.</p><p>Depois de publicada, a atualização de {mesNome(p.previa.mes)} não pode ser alterada.</p></>} botao="Publicar" aoFechar={() => setPublicar(false)} acao={async () => { await pub.mutateAsync(); avisar('Publicado no site.'); }} />}
      </>}</Esperar></div>
  );
}
/** Situação diante da meta da proposta, com o dia quando o sistema sabe qual foi. */
const andamento = (i: Indicador, s: Site) => {
  const texto = i.realizado >= i.previsto ? `atingida${i.batidaEm ? ` em ${dia(i.batidaEm)}` : ''}` : `prazo ${s.projeto.meses[i.prazo - 1].rotulo}/${s.projeto.meses[i.prazo - 1].ano}`;
  return i.alvo ? texto : texto[0].toUpperCase() + texto.slice(1);
};

const AJUSTAVEIS = [['massa', 'Quilos de alimento'], ['operacoes', 'Triagens'], ['rodadas', 'Ensaios'], ['prototipos', 'Protótipos'], ['oficinas', 'Oficinas'], ['pessoas', 'Pessoas nas oficinas'], ['estudantes', 'Estudantes']] as const;
type Ajustavel = (typeof AJUSTAVEIS)[number][0];

/** A equipe mira mais alto sem mexer no que foi prometido na proposta. */
function MudarMetas({ p, aoFechar }: { p: Painel; aoFechar: () => void }) {
  const de = (id: Ajustavel) => p.indicadores.find((i) => i.id === id)!;
  const f = useForm(() => Object.fromEntries(AJUSTAVEIS.map(([id]) => [id, String(de(id).alvo ?? de(id).previsto)])) as Record<Ajustavel, string>);
  const salvar = useAcao(() => equipe('PUT', '/metas', { metas: Object.fromEntries(AJUSTAVEIS.map(([id, nome]) => [id, lerG(f.v[id], id, nome)])) }));
  return <Janela titulo="Metas da equipe" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Metas salvas.'); aoFechar(); })}>
    <p>Aumente quando quiser. A meta da proposta continua guardada, e é com ela que o relatório final presta contas.</p>
    <div className="dois">{AJUSTAVEIS.map(([id, nome]) => <Texto key={id} f={f} nome={id} rotulo={nome} unidade={id === 'massa' ? 'kg' : undefined} inputMode="numeric" autoComplete="off" dica={`Proposta: ${de(id).previsto}`} />)}</div>
    <Enviar f={f}>Salvar metas</Enviar></form></Janela>;
}

const resumo = (x: PainelPublico) => `${kg(x.massaG)}, ${plural(x.operacoes, 'triagem', 'triagens')}, ${plural(x.rodadas, 'ensaio', 'ensaios')}, ${plural(x.oficinas, 'oficina', 'oficinas')} e ${plural(x.pessoas, 'pessoa', 'pessoas')}`;

// ---------- Cronograma ----------

export const ENTREGA: Record<SituacaoEntrega, [string, Tom]> = { pendente: ['A fazer', 'cinza'], andamento: ['Em andamento', 'amarelo'], concluida: ['Concluída', 'cheio'] };

export function Cronograma() {
  const q = useEquipe<Painel>('/painel');
  const { data: s } = useSite();
  const [busca, setBusca] = useSearchParams();
  const [editar, setEditar] = useState<Entrega | null>(null);
  const abrir = busca.get('abrir');
  useEffect(() => { if (!abrir || !q.data) return; setEditar(q.data.entregas.find((e) => e.id === abrir) ?? null); setBusca({}, { replace: true }); }, [abrir, q.data]);
  return (
    <div className="pilha larga"><header><h1>Cronograma</h1><p className="abre">Doze meses{s && `, de ${periodo(s.projeto.meses)}`}.</p></header>
      <Esperar q={q}>{(p) => s && <>
        <div className="rolar"><table className="gantt"><thead><tr><th>Etapa</th>{s.projeto.meses.map((m, i) => <th key={m.id} className={i + 1 === p.mesAtual ? 'e' : ''}><abbr title={`${m.rotulo} de ${m.ano}`}>{m.rotulo}</abbr></th>)}</tr></thead>
          <tbody>{s.projeto.cronograma.map((l) => <tr key={l.n}><th scope="row">{l.nome}</th>{s.projeto.meses.map((m, i) => { const n = i + 1; const dentro = n >= l.de && n <= l.ate; return <td key={m.id} className={n === p.mesAtual ? 'e' : ''}>{dentro && <span className={`${n === l.de ? 'ini' : ''} ${n === l.ate ? 'fim' : ''}`}><span className="so-leitor">previsto</span></span>}</td>; })}</tr>)}</tbody></table></div>
        <section className="pilha"><h2>Entregas</h2><ul className="lista">{p.entregas.map((e) => { const m = s.projeto.meses[e.prazo - 1]; const atrasada = e.situacao !== 'concluida' && e.prazo < p.mesAtual; return <li key={e.id}><span className="figura mes"><b>{m.rotulo}</b>{String(m.ano).slice(2)}</span><div><strong>{e.titulo}</strong><span>{[e.libera && 'Necessária para receber doações reais', e.evidencia, e.anexos > 0 && plural(e.anexos, 'arquivo anexado', 'arquivos anexados'), e.observacao].filter(Boolean).join(' · ')}</span></div><Selo tom={atrasada ? 'tomate' : ENTREGA[e.situacao][1]}>{atrasada ? 'Atrasada' : ENTREGA[e.situacao][0]}</Selo>{e.publica && /^https?:/.test(e.evidencia ?? '') && <BotaoQr url={e.evidencia!} titulo={e.titulo}>QR Code</BotaoQr>}<button className="botao claro menor" onClick={() => setEditar(e)} aria-label={`Atualizar ${e.titulo}`}>Atualizar</button></li>; })}</ul></section>
      </>}</Esperar>
      {editar && <EditarEntrega e={editar} aoFechar={() => setEditar(null)} />}</div>
  );
}

function EditarEntrega({ e, aoFechar }: { e: Entrega; aoFechar: () => void }) {
  const coord = useCoordenacao();
  const f = useForm({ situacao: e.situacao, evidencia: e.evidencia ?? '', observacao: e.observacao ?? '', concluidaEm: e.concluidaEm ?? hoje() });
  const salvar = useAcao((c: object) => equipe('PUT', `/entregas/${e.id}`, c));
  return <Janela titulo={e.titulo} aoFechar={aoFechar}>{e.libera && !coord ? <p>Esta entrega libera as doações reais, por isso só a coordenação pode atualizar.</p> : <form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, concluidaEm: f.v.concluidaEm || null }); avisar('Entrega atualizada.'); aoFechar(); })}>
    {e.dica && <p className="faixa">{e.dica}</p>}
    <Escolha f={f} nome="situacao" rotulo="Como está?" classe="curtos" opcoes={(Object.keys(ENTREGA) as SituacaoEntrega[]).map((k) => ({ valor: k, titulo: ENTREGA[k][0] }))} />
    <Texto f={f} nome="evidencia" rotulo="Evidência" opcional dica={e.publica ? 'Com um link da internet, o material aparece em Aprender.' : 'Link ou onde o documento está guardado. Se anexar um arquivo, pode ficar em branco.'} /><Anexos tipo="entrega" alvo={e.id} titulo="Arquivos" />{f.v.situacao === 'concluida' && <Texto f={f} nome="concluidaEm" rotulo="Concluída em" type="date" max={hoje()} />}<Texto f={f} nome="observacao" rotulo="Observação" area linhas={3} opcional /><Enviar f={f}>Salvar</Enviar></form>}</Janela>;
}

// ---------- Relatórios ----------

export function Relatorios() {
  const q = useEquipe<Relatorio[]>('/relatorios');
  const [novo, setNovo] = useState(false);
  return <div className="pilha larga"><header className="linha entre"><div><h1>Relatórios</h1><p className="abre">Escolha o período. As tabelas saem prontas; você só escreve os textos.</p></div><button className="botao" onClick={() => setNovo(true)}>Novo relatório</button></header>
    <Link to="/equipe/relatorio-final" className="convite"><Flag aria-hidden="true" /><span><strong>Relatório técnico final</strong><small>Metas, evidências, custos, riscos e como repetir em outra escola. Já vai se montando sozinho.</small></span><ArrowRight aria-hidden="true" /></Link>
    <Esperar q={q}>{(l) => (l.length === 0 ? <Vazio titulo="Nenhum relatório ainda" /> : <ul className="lista">{l.map((r) => <li key={r.id}><div><Link to={`/equipe/relatorios/${r.id}`}><strong>{dia(r.de)} a {dia(r.ate)}</strong></Link><span>{r.bolsista ? `Bolsista: ${r.bolsista}` : 'Sem bolsista informado'}</span></div><Link className="botao claro menor" to={`/equipe/relatorios/${r.id}`}>Abrir</Link></li>)}</ul>)}</Esperar>
    {novo && <EditarRelatorio r={null} aoFechar={() => setNovo(false)} />}</div>;
}

function EditarRelatorio({ r, aoFechar }: { r: Relatorio | null; aoFechar: () => void }) {
  const ir = useNavigate();
  const f = useForm({ de: r?.de ?? `${hoje().slice(0, 7)}-01`, ate: r?.ate ?? hoje(), bolsista: r?.bolsista ?? '', resumo: r?.resumo ?? '', dificuldades: r?.dificuldades ?? '', proximos: r?.proximos ?? '' });
  const salvar = useAcao((c: object) => equipe<Criado>(r ? 'PUT' : 'POST', `/relatorios${r ? `/${r.id}` : ''}`, c));
  return <Janela titulo={r ? 'Editar textos' : 'Novo relatório'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync({ ...f.v, de: f.v.de || null, ate: f.v.ate || null }); avisar('Relatório salvo.'); aoFechar(); await ir(`/equipe/relatorios/${x.id}`); })}>
    <div className="dois"><Texto f={f} nome="de" rotulo="De" type="date" /><Texto f={f} nome="ate" rotulo="Até" type="date" /></div><Texto f={f} nome="bolsista" rotulo="Bolsista" opcional /><Texto f={f} nome="resumo" rotulo="O que foi feito" area opcional /><Texto f={f} nome="dificuldades" rotulo="Dificuldades e soluções" area opcional /><Texto f={f} nome="proximos" rotulo="Próximos passos" area opcional /><Enviar f={f}>Salvar relatório</Enviar></form></Janela>;
}

export function RelatorioPagina() {
  const { id } = useParams();
  const q = useEquipe<RelatorioCompleto>(`/relatorios/${id}`);
  const { data: s } = useSite();
  const [editar, setEditar] = useState(false);
  return <Esperar q={q}>{(x) => s && <div className="pilha larga">
    <div className="linha entre nao-imprimir"><Voltar para="/equipe/relatorios">Relatórios</Voltar><div className="linha"><button className="botao claro" onClick={() => setEditar(true)}>Editar textos</button><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir ou salvar em PDF</button></div></div>
    <article className="folha pilha">
      {x.simulado && <p className="faixa amarelo"><strong>Caderno de teste.</strong> Este relatório usa dados simulados e não serve como prestação de contas.</p>}
      <header><p className="suave">{s.projeto.programa}. {s.projeto.instituicao}</p><h1>Relatório de atividades</h1><p>{s.projeto.nome}</p><p><strong>Período:</strong> {dia(x.relatorio.de)} a {dia(x.relatorio.ate)}. <strong>Equipe:</strong> {new Intl.ListFormat('pt-BR').format(s.projeto.equipe)}.{x.relatorio.bolsista && <> <strong>Bolsista:</strong> {x.relatorio.bolsista}.</>}</p></header>
      <section><h2>O que foi feito</h2><Linhas>{x.relatorio.resumo}</Linhas></section>
      <section><h2>Indicadores</h2><div className="rolar"><table><thead><tr><th>Indicador</th><th className="num">Previsto</th><th className="num">No período</th><th className="num">Acumulado</th></tr></thead><tbody>{x.acumulado.map((i, n) => <tr key={i.id}><td>{i.nome}</td><td className="num">{i.previsto}{i.unidade && ` ${i.unidade}`}</td><td className="num">{valor(x.periodo[n])}</td><td className="num">{valor(i)}</td></tr>)}</tbody></table></div></section>
      <section><h2>Alimentos</h2><p>No período, {kg(x.massa.totalG)} contaram na meta: {kg(x.massa.doadoG)} doados e {kg(x.massa.pedagogicoG)} usados na cozinha. Ficaram fora da conta {kg(x.massa.recusadoG)} recusados na triagem e {kg(x.massa.perdaPreparoG)} de perda de preparo.</p>
        {x.lotes.length > 0 && <div className="rolar"><table><thead><tr><th>Lote</th><th>Data</th><th>Alimento</th><th className="num">Recebido</th><th className="num">Aprovado</th><th className="num">Na meta</th><th>Situação</th></tr></thead><tbody>{x.lotes.map((l) => <tr key={l.id}><td>{l.codigo}</td><td>{dia(l.recebidoEm)}</td><td>{l.alimento}</td><td className="num">{kg(l.recebidoG)}</td><td className="num">{kg(l.aprovadoG)}</td><td className="num">{kg(l.contadoG)}</td><td>{l.rotulo}</td></tr>)}</tbody></table></div>}</section>
      {x.ensaios.length > 0 && <section><h2>Ensaios</h2><div className="rolar"><table><thead><tr><th>Ficha</th><th>Data</th><th>Preparação</th><th className="num">Rendimento</th><th>Segurança</th></tr></thead><tbody>{x.ensaios.map((e) => <tr key={e.id}><td className="junto">{e.codigo}</td><td>{dia(e.data)}</td><td>{e.nome}</td><td className="num">{porcento(e.rendimento)}</td><td>{e.seguranca.texto}</td></tr>)}</tbody></table></div></section>}
      <section><h2>Entregas</h2><div className="rolar"><table><thead><tr><th>Entrega</th><th>Prazo</th><th>Situação</th><th>Evidência</th></tr></thead><tbody>{x.entregas.map((e) => <tr key={e.id}><td>{e.titulo}</td><td>{s.projeto.meses[e.prazo - 1].rotulo}/{s.projeto.meses[e.prazo - 1].ano}</td><td>{ENTREGA[e.situacao][0]}</td><td>{[e.evidencia, e.anexos > 0 && plural(e.anexos, 'arquivo no sistema', 'arquivos no sistema')].filter(Boolean).join('; ') || '—'}</td></tr>)}</tbody></table></div></section>
      {x.aprendizagem.estudantes > 0 && <section><h2>Aprendizagem</h2><p>{plural(x.aprendizagem.estudantes, 'estudante avaliado', 'estudantes avaliados')}{x.aprendizagem.antes === null ? '. Com menos de três, a média não aparece, para ninguém ser identificado.' : `: média ${numero(x.aprendizagem.antes)} antes e ${numero(x.aprendizagem.depois)} depois.`}</p></section>}
      {x.avaliacao.oficinas + x.avaliacao.foraDaSoma > 0 && <section><h2>Avaliação das oficinas</h2>{x.avaliacao.oficinas > 0 && <><p>Questionário anônimo de {x.avaliacao.total} perguntas em {plural(x.avaliacao.oficinas, 'oficina', 'oficinas')}. Média de acertos: {numero(x.avaliacao.antes.media)} antes ({plural(x.avaliacao.antes.respostas, 'resposta', 'respostas')}) e {numero(x.avaliacao.depois.media)} depois ({plural(x.avaliacao.depois.respostas, 'resposta', 'respostas')}). {preparo(x.avaliacao.depois) && `Ao final: ${preparo(x.avaliacao.depois).toLowerCase()}`}</p><p className="suave">Avaliação educativa, sem finalidade de pesquisa. A comparação é entre grupos: as respostas não identificam pessoas.</p></>}<ForaDaSoma n={x.avaliacao.foraDaSoma} /></section>}
      <section><h2>Dificuldades e soluções</h2><Linhas>{x.relatorio.dificuldades}</Linhas></section><section><h2>Próximos passos</h2><Linhas>{x.relatorio.proximos}</Linhas></section>
      {x.historico?.selo && <p className="suave">Emitido em {dia(hoje())}. Histórico do sistema até o registro nº {x.historico.numero}, selo {x.historico.selo}.</p>}
    </article>{editar && <EditarRelatorio r={x.relatorio} aoFechar={() => setEditar(false)} />}</div>}</Esperar>;
}

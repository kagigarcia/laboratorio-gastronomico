import { Paperclip, Plus, Printer } from 'lucide-react';
import { useState } from 'react';
import { equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { dia, hoje, itens, kg, lerNumero, numero, paraCampo, periodo, plural, porcento, reais } from '../formato.ts';
import { ASPECTOS } from '../sabor.ts';
import type { CategoriaCusto, Criado, Custo, Custos, NivelRisco, OrigemCusto, RelatorioFinal, ResumoCustos, Risco, Site, SituacaoRisco, TextosFinais } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Linhas, Medidor, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';
import { ForaDaSoma, preparo } from './Pessoas.tsx';
import { ENTREGA, valor } from './ProjetoPaginas.tsx';
import { TabelaAutonomia } from './Sabor.tsx';

// ---------- Custos ----------

const CATEGORIAS: Record<CategoriaCusto, string> = { ingredientes: 'Ingredientes', embalagens: 'Embalagens', material: 'Material de cozinha e limpeza', equipamento: 'Equipamento', transporte: 'Transporte', impressao: 'Impressão', servicos: 'Serviços', outros: 'Outros' };
const ORIGENS: Record<OrigemCusto, string> = { escola: 'Escola', programa: 'Programa CTC', doacao: 'Doação', equipe: 'Equipe' };

export function CustosPagina() {
  const q = useEquipe<Custos>('/custos');
  const [editar, setEditar] = useState<Custo | 'novo' | null>(null);
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Custos</h1><p className="abre">Quanto custa manter o laboratório, para outra escola saber o que esperar.</p></div><button className="botao" onClick={() => setEditar('novo')}><Plus aria-hidden="true" /> Registrar gasto</button></header>
      <Esperar q={q}>{(r) => r.custos.length === 0 ? <Vazio titulo="Nenhum gasto registrado"><p>Anote até o que a escola já tinha ou recebeu de graça: alguém pagou por isso.</p></Vazio> : <>
        <section className="cartao pilha"><div className="resultado"><div><span>Total</span><strong>{reais(r.resumo.totalCentavos)}</strong></div><div><span>Por mês, sem equipamentos</span><strong>{reais(r.resumo.mediaMensalCentavos)}</strong></div><div><span>Equipamentos</span><strong>{reais(r.resumo.equipamentoCentavos)}</strong></div></div>
          <div className="dois">{r.resumo.categorias.map((c) => <div key={c.categoria} className="indicador"><p><span>{CATEGORIAS[c.categoria]}</span><strong>{reais(c.valorCentavos)}</strong></p><Medidor valor={c.valorCentavos} meta={r.resumo.totalCentavos} rotulo={CATEGORIAS[c.categoria]} /></div>)}</div></section>
        <section className="pilha"><h2>Gastos</h2><ul className="lista">{r.custos.map((c) => <li key={c.id}><div><strong>{c.descricao}</strong><span>{dia(c.data)}, {CATEGORIAS[c.categoria].toLowerCase()}. Quem pagou: {ORIGENS[c.origem]}.{c.comprovantes > 0 && <> <Paperclip aria-hidden="true" className="clipe" /> {plural(c.comprovantes, 'comprovante', 'comprovantes')}</>}</span></div><b className="num">{reais(c.valorCentavos)}</b><button className="botao claro menor" onClick={() => setEditar(c)} aria-label={`Editar ${c.descricao}`}>Editar</button></li>)}</ul></section></>}</Esperar>
      {editar && <EditarCusto c={editar === 'novo' ? null : editar} aoFechar={() => setEditar(null)} />}</div>
  );
}

function EditarCusto({ c, aoFechar }: { c: Custo | null; aoFechar: () => void }) {
  const coord = useCoordenacao();
  const [salvo, setSalvo] = useState<number | null>(c?.id ?? null);
  const [excluir, setExcluir] = useState(false);
  const f = useForm({ descricao: c?.descricao ?? '', data: c?.data ?? hoje(), valorCentavos: c ? paraCampo(c.valorCentavos / 100) : '', categoria: (c?.categoria ?? '') as CategoriaCusto | '', origem: (c?.origem ?? '') as OrigemCusto | '' });
  const salvar = useAcao((x: object) => equipe<Criado>(salvo ? 'PUT' : 'POST', `/custos${salvo ? `/${salvo}` : ''}`, x));
  const apagar = useAcao(() => equipe('DELETE', `/custos/${salvo}`));
  if (excluir) return <Confirmar perigo titulo="Excluir este gasto?" texto={<p>O registro e o comprovante serão apagados.</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await apagar.mutateAsync(); avisar('Gasto excluído.'); aoFechar(); }} />;
  return <Janela titulo={c ? 'Editar gasto' : 'Registrar gasto'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => {
    const v = lerNumero(f.v.valorCentavos, 'valorCentavos', 'Valor');
    const x = await salvar.mutateAsync({ ...f.v, valorCentavos: v === null ? null : Math.round(v * 100), data: f.v.data || null, categoria: f.v.categoria || null, origem: f.v.origem || null });
    avisar('Gasto salvo.'); if (salvo) aoFechar(); else setSalvo(x.id);
  })}>
    <Texto f={f} nome="descricao" rotulo="O que foi" placeholder="Potes de vidro com tampa, 48 unidades" /><div className="dois"><Texto f={f} nome="valorCentavos" rotulo="Valor" unidade="R$" inputMode="decimal" /><Texto f={f} nome="data" rotulo="Data" type="date" max={hoje()} /></div>
    <div className="dois"><Seletor f={f} nome="categoria" rotulo="Tipo de gasto" vazio="Escolha" opcoes={Object.entries(CATEGORIAS)} /><Seletor f={f} nome="origem" rotulo="Quem pagou" vazio="Escolha" opcoes={Object.entries(ORIGENS)} /></div>
    {salvo ? <Anexos tipo="custo" alvo={salvo} titulo="Comprovante" dica="Foto ou PDF da nota. Confira se não aparece CPF de ninguém." /> : <p className="dica">Depois de salvar, você pode anexar o comprovante.</p>}
    <Enviar f={f}>Salvar</Enviar>{salvo && coord && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir gasto</button>}</form></Janela>;
}

// ---------- Riscos ----------

const NIVEL: Record<NivelRisco, string> = { baixo: 'Baixa', medio: 'Média', alto: 'Alta' };
const TAMANHO: Record<NivelRisco, string> = { baixo: 'pequeno', medio: 'médio', alto: 'grande' };
const PESO: Record<NivelRisco, number> = { baixo: 1, medio: 2, alto: 3 };
const SITUACAO: Record<SituacaoRisco, string> = { acompanhando: 'Acompanhando', aconteceu: 'Aconteceu', superado: 'Superado' };
/** Chance vezes tamanho do problema, de 1 a 9. */
const gravidade = (r: Risco): [string, Tom] => { const g = PESO[r.probabilidade] * PESO[r.impacto]; return g >= 6 ? ['Grave', 'tomate'] : g >= 3 ? ['Atenção', 'amarelo'] : ['Leve', 'cinza']; };

export function RiscosPagina() {
  const q = useEquipe<Risco[]>('/riscos');
  const [editar, setEditar] = useState<Risco | 'novo' | null>(null);
  const modelo = useAcao(() => equipe('POST', '/riscos/modelo'));
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Riscos</h1><p className="abre">O que pode dar errado e o que fazer. Reveja em cada reunião.</p></div><button className="botao" onClick={() => setEditar('novo')}><Plus aria-hidden="true" /> Incluir risco</button></header>
      {modelo.error && <p className="faixa tomate" role="alert">{modelo.error.message}</p>}
      <Esperar q={q}>{(l) => l.length === 0 ? <Vazio titulo="Nenhum risco registrado"><p>A proposta e o embasamento já descrevem oito riscos e o que fazer em cada um. Comece por eles e ajuste com a equipe.</p><button className="botao" disabled={modelo.isPending} onClick={() => modelo.mutate(undefined, { onSuccess: () => avisar('Matriz criada. Agora revise a chance e o tamanho de cada risco.') })}>Usar os riscos da proposta</button></Vazio>
        : <ul className="lista riscos">{l.map((r) => <li key={r.id}><Selo tom={r.situacao === 'superado' ? 'verde' : gravidade(r)[1]}>{r.situacao === 'superado' ? 'Superado' : gravidade(r)[0]}</Selo><div><strong>{r.descricao}</strong><span>{r.resposta}</span>{r.oQueFoiFeito && <span><strong>{r.situacao === 'aconteceu' ? 'Aconteceu.' : 'O que foi feito:'}</strong> {r.oQueFoiFeito}</span>}<small>Chance {NIVEL[r.probabilidade].toLowerCase()}, problema {TAMANHO[r.impacto]}</small></div><button className="botao claro menor" onClick={() => setEditar(r)} aria-label={`Editar: ${r.descricao}`}>Editar</button></li>)}</ul>}</Esperar>
      {editar && <EditarRisco r={editar === 'novo' ? null : editar} aoFechar={() => setEditar(null)} />}</div>
  );
}

function EditarRisco({ r, aoFechar }: { r: Risco | null; aoFechar: () => void }) {
  const coord = useCoordenacao();
  const [excluir, setExcluir] = useState(false);
  const f = useForm({ descricao: r?.descricao ?? '', probabilidade: r?.probabilidade ?? 'medio' as NivelRisco, impacto: r?.impacto ?? 'medio' as NivelRisco, resposta: r?.resposta ?? '', situacao: r?.situacao ?? 'acompanhando' as SituacaoRisco, oQueFoiFeito: r?.oQueFoiFeito ?? '' });
  const salvar = useAcao(() => equipe(r ? 'PUT' : 'POST', `/riscos${r ? `/${r.id}` : ''}`, f.v));
  const apagar = useAcao(() => equipe('DELETE', `/riscos/${r!.id}`));
  if (excluir) return <Confirmar perigo titulo="Excluir este risco?" texto={<p>Se ele deixou de existir, prefira marcar como superado: assim ele continua no relatório final.</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await apagar.mutateAsync(); avisar('Risco excluído.'); aoFechar(); }} />;
  return <Janela titulo={r ? 'Editar risco' : 'Incluir risco'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Risco salvo.'); aoFechar(); })}>
    <Texto f={f} nome="descricao" rotulo="O que pode dar errado" /><Texto f={f} nome="resposta" rotulo="O que fazer" area linhas={3} />
    <Escolha f={f} nome="probabilidade" rotulo="Chance de acontecer" classe="tres" opcoes={(Object.keys(NIVEL) as NivelRisco[]).map((k) => ({ valor: k, titulo: NIVEL[k] }))} />
    <Escolha f={f} nome="impacto" rotulo="Tamanho do problema" classe="tres" opcoes={(Object.keys(TAMANHO) as NivelRisco[]).map((k) => ({ valor: k, titulo: TAMANHO[k][0].toUpperCase() + TAMANHO[k].slice(1) }))} />
    <Escolha f={f} nome="situacao" rotulo="Como está hoje" classe="tres" opcoes={(Object.keys(SITUACAO) as SituacaoRisco[]).map((k) => ({ valor: k, titulo: SITUACAO[k] }))} />
    {f.v.situacao !== 'acompanhando' && <Texto f={f} nome="oQueFoiFeito" rotulo="O que foi feito" area linhas={3} opcional={f.v.situacao === 'superado'} />}
    <Enviar f={f}>Salvar</Enviar>{r && coord && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir risco</button>}</form></Janela>;
}

// ---------- Relatório final ----------

const TEXTOS: { campo: keyof TextosFinais; rotulo: string; dica: string }[] = [
  { campo: 'resumo', rotulo: 'Resumo', dica: 'O que o projeto fez e para quem, em um parágrafo.' },
  { campo: 'aprendizados', rotulo: 'O que aprendemos', dica: 'Inclua o que os estudantes ainda não conseguem fazer.' },
  { campo: 'falhas', rotulo: 'O que não funcionou', dica: 'Parcerias que não vingaram, prazos perdidos, planos trocados. As lições dos ensaios já entram sozinhas.' },
  { campo: 'replicacao', rotulo: 'Como repetir em outra escola', dica: 'Espaço, equipamentos, pessoas e parceiros mínimos.' },
  { campo: 'proximos', rotulo: 'Próximos passos', dica: 'O que continua, com quem e o que ainda falta.' },
];

export function RelatorioFinalPagina() {
  const q = useEquipe<RelatorioFinal>('/relatorio-final');
  const { data: s } = useSite();
  const [editar, setEditar] = useState(false);
  return <Esperar q={q}>{(x) => {
    const faltam = TEXTOS.filter((t) => !x.textos[t.campo]).map((t) => t.rotulo);
    return s && <div className="pilha larga">
      <div className="linha entre nao-imprimir"><Voltar para="/equipe/relatorios">Relatórios</Voltar><div className="linha"><button className="botao claro" onClick={() => setEditar(true)}>Escrever textos</button><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir ou salvar em PDF</button></div></div>
      {faltam.length > 0 && <p className="faixa amarelo nao-imprimir"><strong>Ainda falta escrever:</strong> {faltam.join('; ')}.</p>}
      <Final x={x} s={s} />{editar && <EditarTextos t={x.textos} aoFechar={() => setEditar(false)} />}</div>;
  }}</Esperar>;
}

function EditarTextos({ t, aoFechar }: { t: TextosFinais; aoFechar: () => void }) {
  const f = useForm({ resumo: t.resumo ?? '', aprendizados: t.aprendizados ?? '', falhas: t.falhas ?? '', replicacao: t.replicacao ?? '', proximos: t.proximos ?? '' });
  const salvar = useAcao(() => equipe('PUT', '/relatorio-final', f.v));
  return <Janela titulo="Textos do relatório final" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Textos salvos.'); aoFechar(); })}>
    {TEXTOS.map((x) => <Texto key={x.campo} f={f} nome={x.campo} rotulo={x.rotulo} dica={x.dica} area linhas={4} opcional />)}<Enviar f={f}>Salvar textos</Enviar></form></Janela>;
}

const TabelaCustos = ({ c }: { c: ResumoCustos }) => <div className="rolar"><table><thead><tr><th>Tipo de gasto</th><th className="num">Valor</th></tr></thead><tbody>{c.categorias.map((x) => <tr key={x.categoria}><td>{CATEGORIAS[x.categoria]}</td><td className="num">{reais(x.valorCentavos)}</td></tr>)}<tr className="total"><td>Total</td><td className="num">{reais(c.totalCentavos)}</td></tr></tbody></table></div>;

function Final({ x, s }: { x: RelatorioFinal; s: Site }) {
  const { projeto } = s;
  const licoes = x.ensaios.filter((e) => e.licao);
  const massa = x.indicadores.find((i) => i.id === 'massa')!;
  const avancam = x.prototipos.filter((p) => p.uso === 'podeAvancar').length;
  return (
    <article className="folha pilha final">
      {x.simulado && <p className="faixa amarelo"><strong>Caderno de teste.</strong> Este relatório usa dados simulados e não serve como prestação de contas.</p>}
      <header><p className="suave">{projeto.programa}. {projeto.instituicao}</p><h1>Relatório técnico final</h1><p>{projeto.nome}</p><p><strong>Período:</strong> {periodo(projeto.meses)}. <strong>Equipe:</strong> {new Intl.ListFormat('pt-BR').format(projeto.equipe)}. <strong>Emitido em:</strong> {dia(x.geradoEm)}.</p></header>
      <section><h2>Resumo</h2><p className="principal"><strong>{kg(x.massa.totalG)}</strong> de alimentos com destino comprovado, de {projeto.metaKg} kg previstos na proposta.{massa.batidaEm && ` A meta foi atingida em ${dia(massa.batidaEm)}.`}{massa.alvo && ` A equipe aumentou a própria meta para ${massa.alvo} kg${massa.alvoEm ? `, atingida em ${dia(massa.alvoEm)}` : ''}.`}</p><Linhas>{x.textos.resumo}</Linhas></section>
      <section><h2>Metas</h2><div className="rolar"><table><thead><tr><th>Indicador</th><th className="num">Previsto</th><th className="num">Realizado</th><th>Atingida em</th><th>Evidência</th></tr></thead><tbody>{Object.entries(projeto.metas).map(([n, nome]) => [<tr key={n}><th colSpan={5} scope="rowgroup">{nome}</th></tr>, ...x.indicadores.filter((i) => String(i.meta) === n).map((i) => <tr key={i.id}><td>{i.nome}</td><td className="num">{i.previsto}{i.unidade && ` ${i.unidade}`}</td><td className="num">{valor(i)}</td><td>{i.batidaEm ? dia(i.batidaEm) : i.realizado >= i.previsto ? 'Atingida' : '—'}</td><td>{i.evidencia}</td></tr>)])}</tbody></table></div></section>
      <section><h2>Entregas</h2><div className="rolar"><table><thead><tr><th>Entrega</th><th>Prazo</th><th>Situação</th><th>Evidência</th></tr></thead><tbody>{x.entregas.map((e) => { const m = projeto.meses[e.prazo - 1]; return <tr key={e.id}><td>{e.titulo}</td><td className="junto">{m.rotulo}/{m.ano}</td><td>{ENTREGA[e.situacao][0]}</td><td>{[e.evidencia, e.anexos > 0 && plural(e.anexos, 'arquivo no sistema', 'arquivos no sistema')].filter(Boolean).join('; ') || '—'}</td></tr>; })}</tbody></table></div></section>
      <section><h2>Alimentos</h2><p>Chegaram {kg(x.massa.recebidoG)}. Foram doados {kg(x.massa.doadoG)} e usados na cozinha {kg(x.massa.pedagogicoG)}. Ficaram fora da conta {kg(x.massa.recusadoG)} recusados na triagem e {kg(x.massa.perdaPreparoG)} de perda de preparo.</p></section>
      <section><h2>Ensaios e viabilidade</h2>{x.ensaios.length === 0 ? <p>Nenhum ensaio registrado.</p> : <><div className="rolar"><table><thead><tr><th>Ficha</th><th>Preparação</th><th className="num">Rendimento</th><th>Segurança</th></tr></thead><tbody>{x.ensaios.map((e) => <tr key={e.id}><td className="junto">{e.codigo}</td><td>{e.nome}</td><td className="num">{porcento(e.rendimento)}</td><td>{e.seguranca.texto}</td></tr>)}</tbody></table></div>
        {x.prototipos.length > 0 && <><p>{plural(x.prototipos.length, 'protótipo', 'protótipos')}. Com validação técnica para avançar: {avancam}. Só para uso educativo: {x.prototipos.length - avancam}.</p><div className="rolar"><table><thead><tr><th>Protótipo</th><th>Uso</th><th>Limitações e validação</th><th className="num">Custo por porção</th></tr></thead><tbody>{x.prototipos.map((p) => <tr key={p.id}><td>{p.codigo}, {p.nome}</td><td>{p.uso === 'podeAvancar' ? 'Pode avançar' : 'Só educativo'}</td><td>{[p.validacao, p.limitacoes].filter(Boolean).join(' ') || '—'}</td><td className="num">{reais(p.custoCentavos)}</td></tr>)}</tbody></table></div></>}</>}</section>
      {x.provas.length > 0 && <section><h2>Provas de sabor</h2><ul className="topicos">{x.provas.map((p) => <li key={p.id}><strong>{p.prototipo}</strong>, {dia(p.data)}: {plural(p.respostas, 'pessoa deu notas', 'pessoas deram notas')}{p.tipo === 'aula' ? ', em aula, só para ajustar a receita.' : `, com aprovação do comitê de ética (${p.aprovacaoCep}). ${p.medias ? `Médias de 1 a 9: ${ASPECTOS.map(([k, n]) => `${n.toLowerCase()} ${numero(p.medias![k])}`).join(', ')}.` : 'Poucas respostas para calcular médias.'}`}</li>)}</ul></section>}
      <section><h2>O que a turma e o público aprenderam</h2>
        <p>As avaliações são educativas, sem finalidade de pesquisa.</p>
        {x.aprendizagem.estudantes > 0 && <p>{plural(x.aprendizagem.estudantes, 'estudante avaliado', 'estudantes avaliados')}{x.aprendizagem.antes === null ? '. Com menos de três, a média não aparece, para ninguém ser identificado.' : <>: média {numero(x.aprendizagem.antes)} antes e {numero(x.aprendizagem.depois)} depois, de 0 a 10. {x.semMelhora === null ? '' : x.semMelhora === 0 ? 'Todas as notas subiram.' : `${plural(x.semMelhora, 'nota não subiu', 'notas não subiram')}.`}</>}</p>}
        {x.autoavaliacao.rendimento && <><p>Autoavaliação de {plural(x.autoavaliacao.respostas, 'estudante', 'estudantes')}, sem nomes:</p><TabelaAutonomia a={x.autoavaliacao} /></>}
        {x.oficinas.oficinas > 0 && <p>Nas oficinas, a média de acertos foi de {numero(x.oficinas.antes.media)} antes para {numero(x.oficinas.depois.media)} depois, em {x.oficinas.total} perguntas. {preparo(x.oficinas.depois) && `Ao final: ${preparo(x.oficinas.depois).toLowerCase()}`} A comparação é entre grupos, porque ninguém se identifica.</p>}
        <ForaDaSoma n={x.oficinas.foraDaSoma} />
        {x.textos.aprendizados && <Linhas>{x.textos.aprendizados}</Linhas>}</section>
      <section><h2>O que não funcionou</h2>{licoes.length > 0 && <ul className="topicos">{licoes.map((e) => <li key={e.id}><strong>{e.nome}:</strong> {itens(e.licao).join(' ')}{e.ajustes && ` Na próxima vez: ${itens(e.ajustes).join(' ')}`}</li>)}</ul>}{(x.textos.falhas || licoes.length === 0) && <Linhas>{x.textos.falhas}</Linhas>}</section>
      <section><h2>Custos</h2>{x.custos.totalCentavos === 0 ? <p>Nenhum gasto registrado.</p> : <><TabelaCustos c={x.custos} /><p>Sem os equipamentos, o laboratório custou em média {reais(x.custos.mediaMensalCentavos)} por mês, em {plural(x.custos.meses, 'mês', 'meses')} de registro. Quem pagou: {x.custos.origens.map((o) => `${ORIGENS[o.origem]}, ${reais(o.valorCentavos)}`).join('; ')}.</p></>}</section>
      {x.riscos.length > 0 && <section><h2>Riscos</h2><div className="rolar"><table><thead><tr><th>Risco</th><th>Chance e problema</th><th>O que fazer</th><th>Situação</th></tr></thead><tbody>{x.riscos.map((r) => <tr key={r.id}><td>{r.descricao}</td><td>{NIVEL[r.probabilidade]}, {TAMANHO[r.impacto]}</td><td>{r.resposta}</td><td>{SITUACAO[r.situacao]}{r.oQueFoiFeito && `. ${r.oQueFoiFeito}`}</td></tr>)}</tbody></table></div></section>}
      <section><h2>Como repetir em outra escola</h2>{x.textos.replicacao && <Linhas>{x.textos.replicacao}</Linhas>}<p>Antes da primeira doação, a escola precisa ter:</p><ul className="topicos">{x.entregas.filter((e) => e.libera).map((e) => <li key={e.id}>{e.titulo}</li>)}<li>Triagem com as {projeto.criterios.length} perguntas de segurança, uma balança e uma instituição com responsável técnico</li></ul></section>
      <section><h2>Próximos passos</h2><Linhas>{x.textos.proximos}</Linhas></section>
      {x.historico?.selo && <p className="suave">Histórico do sistema até o registro nº {x.historico.numero}, selo {x.historico.selo}.</p>}
    </article>
  );
}

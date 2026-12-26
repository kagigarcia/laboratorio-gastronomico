import { Plus, Printer, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { consultas, equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { dia, gramas, hoje, kg, lerG, lerNumero, numero, paraCampo, plural, porcento, reais } from '../formato.ts';
import type { Criado, Ensaio, Familia, Laboratorio, Nivel, Prototipo, Resultado } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Linhas, Marcar, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';

const RESULTADO: Record<Resultado, [string, Tom]> = { ajustar: ['Ajustar', 'amarelo'], promissor: ['Promissor', 'verde'], descartado: ['Descartado', 'cinza'] };
const SEGURO: Record<Nivel, [string, Tom]> = { ok: ['Controle atingido', 'verde'], atencao: ['Atenção', 'amarelo'], naoServir: ['Não servir', 'tomate'] };
/** Que medição cada preparo precisa. */
const PEDE_PH: Familia[] = ['conservas', 'fermentados', 'molhos'];

export function Ensaios() {
  const q = useEquipe<Laboratorio>('/laboratorio');
  const { data: s } = useSite();
  return (
    <div className="pilha larga">
      <header className="linha entre"><div><h1>Ensaios</h1><p className="abre">Cada teste na cozinha tem uma ficha.</p></div><div className="linha"><Link className="botao claro" to="/equipe/fichas/ensaio"><Printer aria-hidden="true" /> Ficha em papel</Link><Link className="botao" to="/equipe/ensaios/novo"><Plus aria-hidden="true" /> Novo ensaio</Link></div></header>
      <Esperar q={q}>{(r) => <>
        {r.lotes.length > 0 && <section className="pilha"><h2>Na bancada</h2><ul className="lista">{r.lotes.map((l) => <li key={l.id}><Horti tipo={desenhoDe(l.alimento)} /><div><strong>{l.alimento}, {kg(l.saldoG)}</strong><span>{l.codigo}, liberado para a cozinha</span></div><Link className="botao claro menor" to={`/equipe/ensaios/novo?lote=${l.id}`}>Usar</Link></li>)}</ul></section>}
        <section className="pilha"><h2>Fichas</h2>{r.ensaios.length === 0 ? <Vazio titulo="Nenhum ensaio registrado" figura={<Horti tipo="berinjela" className="g" />} /> : <div className="grade">{r.ensaios.map((e) => <Link key={e.id} to={`/equipe/ensaios/${e.id}`} className="cartao pilha curta">
          <span className="linha"><Horti tipo={desenhoDe(e.nome)} /><span><strong>{e.nome}</strong><br /><span className="suave">{e.codigo}, {dia(e.data)}</span></span></span>
          <span className="linha"><Selo tom={SEGURO[e.seguranca.nivel][1]}>{SEGURO[e.seguranca.nivel][0]}</Selo><Selo tom={RESULTADO[e.resultado][1]}>{RESULTADO[e.resultado][0]}</Selo></span>
          <span>{s?.projeto.familias[e.familia].nome}. Rendimento: {porcento(e.rendimento)}</span></Link>)}</div>}</section>
      </>}</Esperar>
    </div>
  );
}

export function EnsaioPagina() {
  const { id } = useParams();
  const [busca] = useSearchParams();
  const q = useEquipe<Laboratorio>('/laboratorio');
  return <Esperar q={q}>{(r) => {
    const e = id === 'novo' ? null : r.ensaios.find((x) => String(x.id) === id);
    return e === undefined ? <Vazio titulo="Ensaio não encontrado neste caderno"><Link className="botao" to="/equipe/ensaios">Ver ensaios</Link></Vazio> : <Ficha key={id} e={e} r={r} loteInicial={busca.get('lote') ?? ''} />;
  }}</Esperar>;
}

interface Ing { chave: number; loteId: string; nome: string; bruto: string; liquido: string; pronto: string }
let chaves = 0;
const ing = (x: Partial<Ing> = {}): Ing => ({ chave: ++chaves, loteId: '', nome: '', bruto: '', liquido: '', pronto: '', ...x });

function Ficha({ e, r, loteInicial }: { e: Ensaio | null; r: Laboratorio; loteInicial: string }) {
  const { data: s } = useSite();
  const coord = useCoordenacao();
  const ir = useNavigate();
  const [excluir, setExcluir] = useState(false);
  const f = useForm(() => ({
    nome: e?.nome ?? '', familia: (e?.familia ?? '') as Familia | '', data: e?.data ?? hoje(), responsavel: e?.responsavel ?? s?.usuario?.nome ?? '', processo: e?.processo ?? '', pesoFinalG: paraCampo(e?.pesoFinalG),
    ph: paraCampo(e?.ph), umidade: paraCampo(e?.umidade), atividadeAgua: paraCampo(e?.atividadeAgua), sensorial: e?.sensorial ?? '', ajustes: e?.ajustes ?? '', alergenicos: e?.alergenicos ?? '', fotos: e?.fotos ?? '',
    resultado: (e?.resultado ?? '') as Resultado | '', licao: e?.licao ?? '', licaoNoLivro: e?.licaoNoLivro ?? false,
    ingredientes: e ? e.ingredientes.map((i) => ing({ loteId: i.loteId ? String(i.loteId) : '', nome: i.nome, bruto: paraCampo(i.brutoG), liquido: paraCampo(i.liquidoG), pronto: paraCampo(i.prontoG) }))
      : [ing(loteInicial ? { loteId: loteInicial, nome: r.lotes.find((l) => String(l.id) === loteInicial)?.alimento ?? '' } : {})],
  }));
  const salvar = useAcao((c: object) => equipe<Criado>(e ? 'PUT' : 'POST', `/ensaios${e ? `/${e.id}` : ''}`, c));
  const familia = f.v.familia && s?.projeto.familias[f.v.familia];
  const opcoes: [string, string][] = r.lotes.map((l) => [String(l.id), `${l.codigo}, ${l.alimento} (${kg(l.saldoG)})`]);
  // Na edição, o lote já usado aqui continua na lista mesmo sem saldo.
  for (const i of e?.ingredientes ?? []) if (i.loteId && !opcoes.some(([v]) => v === String(i.loteId))) opcoes.push([String(i.loteId), `${i.loteCodigo}, já usado aqui`]);
  const mudar = (n: number, x: Partial<Ing>) => f.definir((v) => ({ ...v, ingredientes: v.ingredientes.map((i, k) => (k === n ? { ...i, ...x } : i)) }));

  const enviar = f.enviar(async () => {
    const v = f.v;
    const g = await salvar.mutateAsync({
      ...v, familia: v.familia || null, resultado: v.resultado || null, data: v.data || null, pesoFinalG: lerG(v.pesoFinalG, 'pesoFinalG', 'Peso final'), ph: lerNumero(v.ph, 'ph', 'pH'),
      umidade: lerNumero(v.umidade, 'umidade', 'Umidade'), atividadeAgua: lerNumero(v.atividadeAgua, 'atividadeAgua', 'Atividade de água'),
      ingredientes: v.ingredientes.map((i, n) => ({ loteId: i.loteId ? Number(i.loteId) : null, nome: i.nome, brutoG: lerG(i.bruto, `ingredientes.${n}.brutoG`, `${i.nome || 'Ingrediente'}, peso bruto`), liquidoG: lerG(i.liquido, `ingredientes.${n}.liquidoG`, `${i.nome || 'Ingrediente'}, peso líquido`), prontoG: lerG(i.pronto, `ingredientes.${n}.prontoG`, `${i.nome || 'Ingrediente'}, peso pronto`) })),
    });
    avisar(`${g.codigo} salvo.`);
    await ir(`/equipe/ensaios/${g.id}`, { replace: true });
  });
  return (
    <div className="pilha larga">
      <Voltar para="/equipe/ensaios">Ensaios</Voltar>
      <header><h1>{e ? e.nome : 'Novo ensaio'}</h1>{e && <p className="abre">{e.codigo}{e.prototipoCodigo && <>, deu origem ao <Link to={`/equipe/prototipos/${e.prototipoId}`}>{e.prototipoCodigo}</Link></>}</p>}</header>
      {e && <section className="resultado"><div><span>Rendimento</span><strong>{porcento(e.rendimento)}</strong></div>{e.ingredientes.filter((i) => i.loteId).map((i) => <div key={i.nome}><span>Fator de correção, {i.nome.toLowerCase()}</span><strong>{numero(i.fatorCorrecao, 2)}</strong></div>)}<p><Selo tom={SEGURO[e.seguranca.nivel][1]}>{SEGURO[e.seguranca.nivel][0]}</Selo> {e.seguranca.texto}</p></section>}
      <form className="pilha larga formulario" onSubmit={enviar}>
        <section className="cartao pilha"><h2>O que vai ser feito</h2><Texto f={f} nome="nome" rotulo="Nome da preparação" placeholder="Picles de chuchu" />
          {s && <Escolha f={f} nome="familia" rotulo="Tipo de preparo" classe="curtos" opcoes={(Object.keys(s.projeto.familias) as Familia[]).map((k) => ({ valor: k, titulo: s.projeto.familias[k].nome }))} />}
          {familia && <div className="faixa amarelo"><div><p><strong>Cuidado:</strong> {familia.controle}</p><p><strong>Não sirva se houver:</strong> {familia.naoServir}</p></div></div>}
          <div className="dois"><Texto f={f} nome="data" rotulo="Data" type="date" max={hoje()} /><Texto f={f} nome="responsavel" rotulo="Responsável" /></div></section>
        <section className="cartao pilha" data-campo="ingredientes" tabIndex={-1}><h2>Ingredientes</h2><p className="dica">Bruto é o peso antes de limpar e descascar. Líquido é o que foi mesmo para a receita. A diferença é a perda de preparo e não conta na meta.</p>
          {f.v.ingredientes.map((i, n) => {
            const err = (c: string) => f.erro?.campo === `ingredientes.${n}.${c}`;
            const cel = (rotulo: string, c: 'nome' | 'bruto' | 'liquido' | 'pronto', api: string) => <label className={err(api) ? 'com-erro' : ''}><span>{rotulo}</span><input name={`ingredientes.${n}.${api}`} inputMode={c === 'nome' ? 'text' : 'decimal'} autoComplete="off" value={i[c]} onChange={(x) => mudar(n, { [c]: x.target.value })} /></label>;
            return <div className="ingrediente" key={i.chave} role="group" aria-label={`Ingrediente ${n + 1}`}>
              <label className={err('loteId') ? 'com-erro' : ''}><span>De onde veio</span><select name={`ingredientes.${n}.loteId`} value={i.loteId} onChange={(x) => mudar(n, { loteId: x.target.value, ...(!i.nome && { nome: r.lotes.find((l) => String(l.id) === x.target.value)?.alimento ?? '' }) })}><option value="">Compra</option>{opcoes.map(([v, t]) => <option key={v} value={v}>{t}</option>)}</select></label>
              {cel('Nome', 'nome', 'nome')}{cel('Bruto (g)', 'bruto', 'brutoG')}{cel('Líquido (g)', 'liquido', 'liquidoG')}{cel('Pronto (g)', 'pronto', 'prontoG')}
              <button type="button" className="fechar" disabled={f.v.ingredientes.length === 1} aria-label={`Tirar ${i.nome || 'ingrediente'}`} onClick={() => f.definir((v) => ({ ...v, ingredientes: v.ingredientes.filter((_, k) => k !== n) }))}><Trash2 /></button></div>;
          })}
          {f.erro?.campo?.startsWith('ingredientes') && <p className="erro" role="alert">{f.erro.texto}</p>}
          <div><button type="button" className="botao claro menor" onClick={() => f.definir((v) => ({ ...v, ingredientes: [...v.ingredientes, ing()] }))}><Plus aria-hidden="true" /> Mais um ingrediente</button></div></section>
        <section className="cartao pilha"><h2>Preparo e medições</h2><Texto f={f} nome="processo" rotulo="Passo a passo" area linhas={6} dica="Escreva tempos e temperaturas." />
          <div className="dois"><Texto f={f} nome="pesoFinalG" rotulo="Peso final" unidade="g" opcional />
            {(!f.v.familia || PEDE_PH.includes(f.v.familia) || f.v.ph) && <Texto f={f} nome="ph" rotulo="pH medido" inputMode="decimal" dica="O limite é 4,5." opcional />}
            {(!f.v.familia || !PEDE_PH.includes(f.v.familia) || f.v.umidade) && <Texto f={f} nome="umidade" rotulo="Umidade final" unidade="%" dica="O limite é 10%." opcional />}
            {(!f.v.familia || !PEDE_PH.includes(f.v.familia) || f.v.atividadeAgua) && <Texto f={f} nome="atividadeAgua" rotulo="Atividade de água" inputMode="decimal" dica="O limite é 0,60." opcional />}</div></section>
        <section className="cartao pilha"><h2>Como ficou</h2><Escolha f={f} nome="resultado" rotulo="Resultado" classe="tres" opcoes={[{ valor: 'ajustar', titulo: 'Ajustar', texto: 'Repetir com mudanças.' }, { valor: 'promissor', titulo: 'Promissor', texto: 'Pode virar protótipo.' }, { valor: 'descartado', titulo: 'Descartado', texto: 'Não vale seguir.' }]} />
          <Texto f={f} nome="sensorial" rotulo="Cor, cheiro, sabor e textura" area linhas={3} opcional dica="Só com a turma, em aula. Teste com convidados precisa de comitê de ética." />
          <Texto f={f} nome="licao" rotulo="O que não deu certo e por quê" area linhas={3} opcional dica="Vale para o livro e para o relatório final. Conte sem citar nomes." /><Texto f={f} nome="ajustes" rotulo="O que mudar na próxima vez" area linhas={3} opcional />
          {f.v.licao.trim() && <Marcar f={f} nome="licaoNoLivro">Contar no livro, na parte “O que não deu certo”</Marcar>}
          <div className="dois"><Texto f={f} nome="alergenicos" rotulo="Alergênicos" opcional /><Texto f={f} nome="fotos" rotulo="Link de fotos já guardadas" opcional /></div>
          {e ? <Anexos tipo="ensaio" alvo={e.id} titulo="Fotos do ensaio" /> : <p className="dica">Depois de salvar, você pode anexar fotos.</p>}</section>
        <div className="salvar"><Enviar f={f} classe="grande">Salvar ensaio</Enviar>{e && coord && !e.prototipoId && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir ficha</button>}</div>
      </form>
      {excluir && e && <Confirmar perigo titulo={`Excluir ${e.codigo}?`} texto={<p>A ficha e as fotos serão apagadas e não poderão ser recuperadas. O peso usado volta para o saldo do lote.</p>} botao="Excluir ficha" aoFechar={() => setExcluir(false)} acao={async () => { await equipe('DELETE', `/ensaios/${e.id}`); avisar('Ficha excluída.'); await consultas.invalidateQueries({ refetchType: 'none' }); await ir('/equipe/ensaios'); }} />}
    </div>
  );
}

// ---------- Protótipos ----------

export function Prototipos() {
  const q = useEquipe<Laboratorio>('/laboratorio');
  const ir = useNavigate();
  const criar = useAcao((ensaioId: number) => equipe<Criado>('POST', '/prototipos', { ensaioId }));
  return (
    <div className="pilha larga"><header><h1>Protótipos</h1><p className="abre">Os melhores ensaios viram ficha técnica e procedimento.</p></header>
      {criar.error && <p className="faixa tomate" role="alert">{criar.error.message}</p>}
      <Esperar q={q}>{(r) => {
        const candidatos = r.ensaios.filter((e) => e.resultado === 'promissor' && !e.prototipoId);
        return <>
          {r.prototipos.length === 0 && candidatos.length === 0 && <Vazio titulo="Ainda não há protótipos" figura={<Horti tipo="mamao" className="g" />}><p>Marque um ensaio como promissor para ele aparecer aqui.</p></Vazio>}
          <div className="grade">{r.prototipos.map((p) => <article key={p.id} className="cartao pilha curta"><div className="linha"><Horti tipo={desenhoDe(p.nome)} /><div><h2>{p.nome}</h2><p className="suave">{p.codigo}</p></div></div>
            <p className="linha">{p.uso === 'educativo' ? <Selo>Só educativo</Selo> : <Selo tom="cheio">Pode avançar</Selo>}{p.publicado && <Selo tom="verde">No site</Selo>}</p>
            <p>{!p.fichaCompleta || !p.procedimento ? `Falta: ${[!p.fichaCompleta && 'ficha técnica', !p.procedimento && 'procedimento'].filter(Boolean).join(' e ')}.` : 'Ficha e procedimento completos.'}</p>
            <div className="linha fundo"><Link className="botao claro menor" to={`/equipe/prototipos/${p.id}`}>Editar</Link><Link className="botao claro menor" to={`/equipe/prototipos/${p.id}/ficha`}><Printer aria-hidden="true" /> Ficha e rótulo</Link></div></article>)}</div>
          {candidatos.length > 0 && <section className="pilha"><h2>Ensaios promissores</h2><ul className="lista">{candidatos.map((e) => <li key={e.id}><Horti tipo={desenhoDe(e.nome)} /><div><strong>{e.nome}</strong><span>{e.codigo}, {dia(e.data)}</span></div><button className="botao menor" disabled={criar.isPending} onClick={() => criar.mutate(e.id, { onSuccess: (p) => void ir(`/equipe/prototipos/${p.id}`) })}>Transformar em protótipo</button></li>)}</ul></section>}
        </>;
      }}</Esperar></div>
  );
}

function useProto() {
  const { id } = useParams();
  return { q: useEquipe<Laboratorio>('/laboratorio'), achar: (r: Laboratorio) => { const p = r.prototipos.find((x) => String(x.id) === id); return p && { p, e: r.ensaios.find((x) => x.id === p.ensaioId)! }; } };
}
const SemProto = () => <Vazio titulo="Protótipo não encontrado neste caderno"><Link className="botao" to="/equipe/prototipos">Ver protótipos</Link></Vazio>;

export function PrototipoPagina() {
  const { q, achar } = useProto();
  return <Esperar q={q}>{(r) => { const x = achar(r); return x ? <EditarProto key={x.p.id} {...x} /> : <SemProto />; }}</Esperar>;
}

function EditarProto({ p, e }: { p: Prototipo; e: Ensaio }) {
  const ir = useNavigate();
  const t = (v: string | null) => v ?? '';
  const f = useForm({ nome: p.nome, porcoes: paraCampo(p.porcoes), custoCentavos: p.custoCentavos === null ? '' : paraCampo(p.custoCentavos / 100), responsavel: t(p.responsavel), modoPreparo: t(p.modoPreparo), pontosControle: t(p.pontosControle), alergenicos: t(p.alergenicos), procedimento: t(p.procedimento), limitacoes: t(p.limitacoes), embalagem: t(p.embalagem), uso: p.uso, validacao: t(p.validacao), armazenamento: t(p.armazenamento), publicado: p.publicado });
  const salvar = useAcao((c: object) => equipe('PUT', `/prototipos/${p.id}`, c));
  return (
    <div className="pilha larga"><Voltar para="/equipe/prototipos">Protótipos</Voltar>
      <header><h1>{p.nome}</h1><p className="abre">{p.codigo}. Ingredientes, rendimento e medições vêm do ensaio <Link to={`/equipe/ensaios/${e.id}`}>{e.codigo}</Link>.</p></header>
      <p className={`faixa ${e.seguranca.nivel === 'ok' ? 'verde' : e.seguranca.nivel === 'atencao' ? 'amarelo' : 'tomate'}`}>{e.seguranca.texto}</p>
      <form className="pilha larga formulario" onSubmit={f.enviar(async () => { const c = lerNumero(f.v.custoCentavos, 'custoCentavos', 'Custo'); await salvar.mutateAsync({ ...f.v, porcoes: lerG(f.v.porcoes, 'porcoes', 'Porções'), custoCentavos: c === null ? null : Math.round(c * 100) }); avisar('Protótipo salvo.'); await ir('/equipe/prototipos'); })}>
        <section className="cartao pilha"><h2>Ficha técnica</h2><Texto f={f} nome="nome" rotulo="Nome" /><div className="tres-col"><Texto f={f} nome="porcoes" rotulo="Porções" inputMode="numeric" opcional /><Texto f={f} nome="custoCentavos" rotulo="Custo por porção" unidade="R$" dica="Só referência: nada é vendido." opcional /><Texto f={f} nome="responsavel" rotulo="Responsável" opcional /></div>
          <Texto f={f} nome="modoPreparo" rotulo="Modo de preparo numerado" area linhas={6} /><Texto f={f} nome="pontosControle" rotulo="Pontos de controle" area dica="pH, tempo, temperatura e sinais de descarte." /><Texto f={f} nome="alergenicos" rotulo="Alergênicos" /></section>
        <section className="cartao pilha"><h2>Procedimento</h2><Texto f={f} nome="procedimento" rotulo="Quem faz, o que mede, o que anota e quando descarta" area linhas={6} /><div className="dois"><Texto f={f} nome="limitacoes" rotulo="Limitações" area opcional /><Texto f={f} nome="embalagem" rotulo="Embalagem demonstrativa" area opcional /></div></section>
        <section className="cartao pilha"><h2>Conclusão</h2><Escolha f={f} nome="uso" rotulo="Viabilidade e riscos" classe="dois-cartoes" opcoes={[{ valor: 'educativo', titulo: 'Só educativo', texto: 'Fica na aula e no e-book.' }, { valor: 'podeAvancar', titulo: 'Pode avançar', texto: 'Exige medição dentro do limite e validação técnica.' }]} />
          <div className="dois"><Texto f={f} nome="validacao" rotulo="Validação técnica" dica="Laudo ou parecer." opcional={f.v.uso === 'educativo'} /><Texto f={f} nome="armazenamento" rotulo="Armazenamento e validade" dica="Só com validação técnica." opcional /></div>
          <Marcar f={f} nome="publicado">Mostrar esta receita no site e no livro</Marcar>
          <Anexos tipo="prototipo" alvo={p.id} titulo="Foto para o livro" dica="A primeira foto aparece no site e no livro. Não use foto de pessoas sem autorização." /></section>
        <div className="salvar"><Enviar f={f} classe="grande">Salvar protótipo</Enviar></div>
      </form></div>
  );
}

export function FichaTecnica() {
  const { q, achar } = useProto();
  const { data: s } = useSite();
  return <Esperar q={q}>{(r) => {
    const x = achar(r);
    if (!x || !s) return <SemProto />;
    const { p, e } = x;
    return (
      <div className="pilha larga"><div className="linha entre nao-imprimir"><Voltar para="/equipe/prototipos">Protótipos</Voltar><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir ou salvar em PDF</button></div>
        <article className="folha pilha"><header><p className="suave">Ficha técnica {p.codigo}, {s.projeto.familias[e.familia].nome}. {s.projeto.instituicao}. Ensaio {e.codigo}, {dia(e.data)}. Responsável: {p.responsavel ?? e.responsavel}</p><h1>{p.nome}</h1></header>
          <p>Rendimento {porcento(e.rendimento)}, peso final {gramas(e.pesoFinalG)}{p.porcoes && `, ${plural(p.porcoes, 'porção', 'porções')}`}{p.custoCentavos !== null && `. Custo técnico de referência: ${reais(p.custoCentavos)} por porção (não é preço de venda)`}.</p>
          <div className="rolar"><table><thead><tr><th>Ingrediente</th><th>Origem</th><th className="num">Bruto</th><th className="num">Líquido</th><th className="num">FC</th><th className="num">IC</th></tr></thead><tbody>{e.ingredientes.map((i, n) => <tr key={n}><td>{i.nome}</td><td>{i.loteCodigo ?? 'Compra'}</td><td className="num">{gramas(i.brutoG)}</td><td className="num">{gramas(i.liquidoG)}</td><td className="num">{numero(i.fatorCorrecao, 2)}</td><td className="num">{numero(i.indiceCoccao, 2)}</td></tr>)}</tbody></table></div>
          {([['Modo de preparo', p.modoPreparo], ['Pontos de controle', p.pontosControle], ['Procedimento', p.procedimento], ['Alergênicos', p.alergenicos], ['Armazenamento e validade', p.armazenamento ?? 'Sem validação técnica: não há prazo de validade definido.'], ['Limitações', p.limitacoes]] as const).map(([t, v]) => <section key={t}><h2>{t}</h2><Linhas>{v}</Linhas></section>)}
          <p>Medições: pH {numero(e.ph, 2)}; umidade {e.umidade === null ? '—' : `${numero(e.umidade)}%`}; atividade de água {numero(e.atividadeAgua, 2)}. {e.seguranca.texto}</p>
          <section className="etiqueta"><Horti tipo={desenhoDe(p.nome)} /><div><p>Rótulo demonstrativo. Venda proibida.</p><h2>{p.nome}</h2><p>Ingredientes: {e.ingredientes.map((i) => i.nome.toLowerCase()).join(', ')}.</p><p><strong>Alergênicos:</strong> {p.alergenicos ?? 'a preencher'}</p><p>{p.uso === 'educativo' ? 'Protótipo educativo. Não destinado a doação, venda ou degustação pública.' : `Validação técnica: ${p.validacao}.`}</p>{p.embalagem && <p>Embalagem: {p.embalagem}</p>}</div></section>
        </article></div>
    );
  }}</Esperar>;
}

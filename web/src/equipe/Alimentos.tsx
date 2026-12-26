import { Download, MessageCircle, Phone, Plus, Printer, ShieldCheck, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams, useSearchParams } from 'react-router';
import { enderecoEquipe, equipe, useAcao, useEquipe } from '../api.ts';
import { versaoDoAviso } from '../aviso.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CONDICAO, dia, hoje, kg, kgParaCampo, lerKg, plural, quando } from '../formato.ts';
import type { Criado, Etapa, Livro, Lote, Oferta, Ofertante, Parceiros, Receptor, SituacaoLote } from '../tipos.ts';
import { avisar, Balanca, Caminho, Confirmar, Enviar, ErroCampo, Esperar, Janela, Marcar, PedirMotivo, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { BarraMeta } from './Hoje.tsx';
import { useCoordenacao } from './Moldura.tsx';

// ---------- Ofertas ----------

export function Ofertas() {
  const q = useEquipe<Oferta[]>('/ofertas');
  const [busca, setBusca] = useSearchParams();
  const [receber, setReceber] = useState<Oferta | null>(null);
  const [recusar, setRecusar] = useState<Oferta | null>(null);
  const cadastrar = useAcao((o: Oferta) => equipe<Criado>('POST', `/ofertas/${o.id}/ofertante`));
  const [corrigir, setCorrigir] = useState<Oferta | null>(null);
  const coord = useCoordenacao();
  const recusa = useAcao((x: { id: number; motivo: string }) => equipe<{ cadastroContinua: boolean }>('POST', `/ofertas/${x.id}/recusa`, { motivo: x.motivo }));
  const aberta = Number(busca.get('abrir'));
  return (
    <div className="pilha larga">
      <header className="linha entre"><div><h1>Ofertas</h1><p className="abre">Quem quer doar e está esperando uma resposta.</p></div><Link className="botao claro" to="/equipe/fichas/doacao"><Printer aria-hidden="true" /> Ficha em papel</Link></header>
      {cadastrar.error && <p className="faixa tomate" role="alert">{cadastrar.error.message}</p>}
      <Esperar q={q}>{(l) => {
        const novas = l.filter((o) => o.situacao === 'nova').sort((a, b) => a.retirarAte.localeCompare(b.retirarAte));
        const outras = l.filter((o) => o.situacao !== 'nova');
        return <>
          {novas.length === 0 ? <Vazio titulo="Nenhuma oferta esperando" figura={<Horti tipo="caixote" className="g" />}><p>As ofertas feitas em “Doar” aparecem aqui.</p></Vazio>
            : <div className="grade">{novas.map((o) => (
              <article key={o.id} className={`cartao pilha oferta ${aberta === o.id ? 'destaque' : ''}`} ref={(e) => { if (e && aberta === o.id) { e.scrollIntoView({ block: 'center' }); setBusca({}, { replace: true }); } }}>
                <header className="linha"><Horti tipo={desenhoDe(o.alimento)} /><div><h2>{o.alimento}, {kg(o.quantidadeG)}</h2><p className="suave">{CONDICAO[o.condicao]} · {o.protocolo}</p></div></header>
                <p><Selo tom={o.vencida ? 'tomate' : 'amarelo'}>{o.vencida ? 'Prazo vencido' : 'Retirar até'} {quando(o.retirarAte)}</Selo></p>
                {o.produtos.length > 3 && <p>{o.produtos.join(', ')}</p>}
                {coord && (o.emPapel || o.versaoAviso) && <p className="dica">{o.versaoAviso ? `Leu o aviso de privacidade de ${versaoDoAviso(o.versaoAviso)}.` : 'A autorização está na ficha em papel.'}</p>}
                <dl className="ficha-curta"><div><dt>Quem</dt><dd>{o.nome}{o.ofertanteCodigo && ` (${o.ofertanteCodigo})`}</dd></div><div><dt>Onde</dt><dd>{o.local}</dd></div></dl>
                <Contato valor={o.contato} texto={`Olá! Aqui é da Rede Solidária do CEET Vasco Coutinho. Recebemos sua oferta de ${o.produtos.length ? 'uma ' : ''}${o.alimento.toLowerCase()} (${o.protocolo}). Vamos combinar a retirada?`} />
                <div className="linha fundo">
                  {o.ofertanteId ? <button className="botao" onClick={() => setReceber(o)}>Chegou: pesar</button>
                    : <button className="botao" disabled={cadastrar.isPending} onClick={() => cadastrar.mutate(o, { onSuccess: (r) => avisar(`${o.nome} agora é ${r.codigo}.`) })}>Cadastrar quem doa</button>}
                  <button className="elo" onClick={() => setRecusar(o)}>Recusar</button>{coord && <button className="elo" onClick={() => setCorrigir(o)}>Corrigir contato</button>}
                </div>
                {o.ofertanteId && !o.ofertanteComAnuencia && <p className="dica">Falta registrar o termo de anuência de {o.ofertanteCodigo} em <Link to="/equipe/parceiros">Parceiros</Link>.</p>}
              </article>))}</div>}
          {outras.length > 0 && <section className="pilha"><h2>Já respondidas</h2><ul className="lista">{outras.map((o) => <li key={o.id}><Horti tipo={desenhoDe(o.alimento)} /><div><strong>{o.alimento}, {kg(o.quantidadeG)}</strong><span>{o.protocolo}, {dia(o.criadaEm)}{o.motivo && `. ${o.motivo}`}{coord && o.situacao === 'recebida' && (o.versaoAviso ? `. Aviso de privacidade de ${versaoDoAviso(o.versaoAviso)}` : o.emPapel && '. Autorização na ficha em papel')}</span></div>
            {o.situacao === 'recebida' ? <Selo tom="verde">Virou {o.loteCodigo}</Selo> : <Selo tom="tomate">Recusada</Selo>}</li>)}</ul></section>}
        </>;
      }}</Esperar>
      {receber && (receber.produtos.length > 0 ? <PesarCaixa o={receber} aoFechar={() => setReceber(null)} /> : <Pesar o={receber} aoFechar={() => setReceber(null)} />)}
      {recusar && <PedirMotivo titulo={`Recusar ${recusar.alimento.toLowerCase()}`} texto="Quem ofereceu vê este motivo no link de acompanhamento. O nome, o contato e o local desta oferta são apagados." botao="Recusar oferta" sugestoes={['Não temos transporte nesse horário', 'Já passou do ponto de aproveitamento', 'Origem não identificada']}
        aoFechar={() => setRecusar(null)} acao={async (motivo) => { const r = await recusa.mutateAsync({ id: recusar.id, motivo }); avisar(r.cadastroContinua ? 'Oferta recusada. O cadastro deste doador continua em Parceiros.' : 'Oferta recusada e contato apagado.'); }} />}
      {corrigir && <CorrigirContato o={corrigir} aoFechar={() => setCorrigir(null)} />}
    </div>
  );
}

function CorrigirContato({ o, aoFechar }: { o: Oferta; aoFechar: () => void }) {
  const f = useForm({ nome: o.nome ?? '', contato: o.contato ?? '', local: o.local ?? '' });
  const salvar = useAcao(() => equipe('PUT', `/ofertas/${o.id}/contato`, f.v));
  return <Janela titulo={`Corrigir ${o.protocolo}`} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Dados corrigidos.'); aoFechar(); })}>
    <Texto f={f} nome="nome" rotulo="Nome" autoComplete="off" /><Texto f={f} nome="contato" rotulo="Telefone ou e-mail" autoComplete="off" /><Texto f={f} nome="local" rotulo="Local de retirada" autoComplete="off" /><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

function Contato({ valor, texto }: { valor: string | null; texto: string }) {
  if (!valor) return null;
  // O que veio do site vai codificado: um “?” no endereço poderia preencher outros campos do e-mail.
  if (valor.includes('@')) return <p><a href={`mailto:${encodeURIComponent(valor).replace('%40', '@')}`}>{valor}</a></p>;
  const n = valor.replace(/\D/g, '').replace(/^55(?=\d{10,11}$)/, '');
  return <p className="linha"><a className="botao claro menor" href={`https://wa.me/55${n}?text=${encodeURIComponent(texto)}`} target="_blank" rel="noreferrer"><MessageCircle aria-hidden="true" /> WhatsApp</a><a className="botao claro menor" href={`tel:+55${n}`}><Phone aria-hidden="true" /> {valor}</a></p>;
}

/** Caixa com vários produtos: um peso para cada, porque cada um vira um lote. */
function PesarCaixa({ o, aoFechar }: { o: Oferta; aoFechar: () => void }) {
  const f = useForm({ recebidoEm: hoje(), itens: o.produtos.map((nome, chave) => ({ chave, nome, kg: '' })) });
  const salvar = useAcao((c: object) => equipe<Criado>('POST', `/ofertas/${o.id}/lote`, c));
  const [criado, setCriado] = useState<Criado | null>(null);
  const mudar = (n: number, x: object) => { f.falhar(null); f.definir((v) => ({ ...v, itens: v.itens.map((i, k) => (k === n ? { ...i, ...x } : i)) })); };
  const soma = f.v.itens.reduce((t, i) => t + (Number(i.kg.replace(',', '.')) || 0) * 1000, 0);
  if (criado) return <Janela titulo="Caixa registrada" aoFechar={aoFechar}><div className="pilha"><p>Cada produto virou um lote: <strong>{criado.codigo}</strong>. Separe e escreva o código em cada um. O próximo passo é a triagem.</p><Link className="botao" to="/equipe/lotes">Ver lotes</Link></div></Janela>;
  return (
    <Janela titulo="Pesar a caixa" aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => setCriado(await salvar.mutateAsync({ ofertanteId: o.ofertanteId, recebidoEm: f.v.recebidoEm || null, itens: f.v.itens.map((i, n) => ({ alimento: i.nome, recebidoG: lerKg(i.kg, `itens.${n}.recebidoG`, i.nome || 'Produto') })) })))}>
        <p>Pese cada produto separado. Tire da lista o que não veio.</p>
        <ul className="itens-caixa" data-campo="itens" tabIndex={-1}>{f.v.itens.map((i, n) => <li key={i.chave} className={f.erro?.campo?.startsWith(`itens.${n}.`) ? 'com-erro' : ''}>
          <label><span>Produto</span><input name={`itens.${n}.alimento`} value={i.nome} autoComplete="off" onChange={(e) => mudar(n, { nome: e.target.value })} /></label>
          <label><span>Peso (kg)</span><input name={`itens.${n}.recebidoG`} value={i.kg} inputMode="decimal" autoComplete="off" onChange={(e) => mudar(n, { kg: e.target.value })} /></label>
          <button type="button" className="fechar" disabled={f.v.itens.length === 1} aria-label={`Tirar ${i.nome || 'produto'}`} onClick={() => f.definir((v) => ({ ...v, itens: v.itens.filter((_, k) => k !== n) }))}><Trash2 /></button></li>)}</ul>
        <ErroCampo f={f} nome="itens" />
        <div className="linha entre"><button type="button" className="botao claro menor" onClick={() => f.definir((v) => ({ ...v, itens: [...v.itens, { chave: Date.now(), nome: '', kg: '' }] }))}><Plus aria-hidden="true" /> Outro produto</button><p>Soma: <strong>{kg(soma)}</strong>. A oferta era de {kg(o.quantidadeG)}.</p></div>
        <Texto f={f} nome="recebidoEm" rotulo="Dia em que chegou" type="date" max={hoje()} />
        <Enviar f={f}>Criar lotes</Enviar>
      </form>
    </Janela>
  );
}

function Pesar({ o, aoFechar }: { o: Oferta; aoFechar: () => void }) {
  const f = useForm({ recebidoG: '', recebidoEm: hoje() });
  const salvar = useAcao((c: object) => equipe<Criado>('POST', `/ofertas/${o.id}/lote`, c));
  const [criado, setCriado] = useState<Criado | null>(null);
  if (criado) return <Janela titulo={`${criado.codigo} criado`} aoFechar={aoFechar}><div className="pilha"><p>Escreva <strong>{criado.codigo}</strong> na caixa. O próximo passo é a triagem.</p><Link className="botao" to={`/equipe/lotes/${criado.id}/triagem`}>Fazer triagem agora</Link><button className="botao claro" onClick={aoFechar}>Fazer depois</button></div></Janela>;
  return (
    <Janela titulo={`Pesar ${o.alimento.toLowerCase()}`} aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => setCriado(await salvar.mutateAsync({ ofertanteId: o.ofertanteId, recebidoG: lerKg(f.v.recebidoG, 'recebidoG', 'Peso'), recebidoEm: f.v.recebidoEm || null })))}>
        <Balanca f={f} nome="recebidoG" rotulo="Peso na balança" dica={`A oferta era de ${kg(o.quantidadeG)}.`} />
        <Texto f={f} nome="recebidoEm" rotulo="Dia em que chegou" type="date" max={hoje()} />
        <Enviar f={f}>Criar lote</Enviar>
      </form>
    </Janela>
  );
}

// ---------- Livro de lotes ----------

export const TOM: Record<SituacaoLote, Tom> = { emTriagem: 'amarelo', disponivel: 'amarelo', reservado: 'amarelo', emEnsaio: 'amarelo', confirmado: 'cheio', recusado: 'tomate', semDestino: 'tomate', anulado: 'cinza' };
const FILTROS = [['todos', 'Todos'], ['abertos', 'Em andamento'], ['fechados', 'Encerrados']] as const;
const aberto = (l: Lote) => ['emTriagem', 'disponivel', 'reservado'].includes(l.situacao) || (l.situacao === 'emEnsaio' && l.saldoG > 0);

export function Lotes() {
  const q = useEquipe<Livro>('/lotes');
  const [filtro, setFiltro] = useState<(typeof FILTROS)[number][0]>('todos');
  return (
    <div className="pilha larga">
      <header className="linha entre"><div><h1>Livro de lotes</h1><p className="abre">Cada alimento recebido, da balança ao destino.</p></div><a className="botao claro" href={enderecoEquipe('/lotes/planilha')} download><Download aria-hidden="true" /> Baixar planilha</a></header>
      <Esperar q={q}>{({ lotes, massa }) => {
        const visiveis = lotes.filter((l) => filtro === 'todos' || aberto(l) === (filtro === 'abertos'));
        return <>
          <section className="balanco"><div className="cartao"><BarraMeta m={massa} /></div>
            <dl><div><dt>Triado</dt><dd>{kg(massa.recebidoG)}</dd></div><div><dt>Aprovado</dt><dd>{kg(massa.aprovadoG)}</dd></div><div><dt>Recusado</dt><dd>{kg(massa.recusadoG)}</dd></div><div><dt>Perda de preparo</dt><dd>{kg(massa.perdaPreparoG)}</dd></div></dl></section>
          <div className="fichas" role="group" aria-label="Filtrar lotes">{FILTROS.map(([v, t]) => <button key={v} aria-pressed={filtro === v} onClick={() => setFiltro(v)}>{t}</button>)}</div>
          {visiveis.length === 0 ? <Vazio titulo="Nenhum lote aqui" figura={<Horti tipo="caixote" className="g" />}><p>Um lote nasce quando a equipe pesa o alimento em Ofertas.</p></Vazio>
            : <ul className="lista lotes">{visiveis.map((l) => <li key={l.id}><Horti tipo={desenhoDe(l.alimento)} />
              <div><Link to={`/equipe/lotes/${l.id}`}><strong>{l.alimento}, {kg(l.recebidoG)}</strong></Link><span>{l.codigo}, {dia(l.recebidoEm)}, de {l.ofertanteCodigo}</span></div>
              <span className="conta-meta">{l.contadoG > 0 ? <>conta <strong>{kg(l.contadoG)}</strong></> : ''}</span><Selo tom={l.vencido ? 'tomate' : TOM[l.situacao] === 'amarelo' && l.contadoG > 0 ? 'verde' : TOM[l.situacao]}>{l.vencido ? 'Prazo vencido' : l.rotulo}</Selo></li>)}</ul>}
        </>;
      }}</Esperar>
    </div>
  );
}

/** Monta o caminho a partir do que já foi registrado. */
function etapas(l: Lote): Etapa[] {
  const e: Etapa[] = [{ titulo: 'Recebido e pesado', texto: `${kg(l.recebidoG)}, de ${l.ofertanteCodigo}.`, estado: 'feita', em: l.recebidoEm }];
  if (l.situacao === 'emTriagem') return [...e, { titulo: 'Triagem', texto: 'Cinco perguntas decidem o que pode ser aproveitado.', estado: 'atual', em: null }, { titulo: 'Destino', texto: 'Doação ou cozinha.', estado: 'futura', em: null }];
  if (l.triadoEm) e.push({ titulo: 'Triagem', texto: `${kg(l.aprovadoG)} aprovados${l.recusadoG ? `, ${kg(l.recusadoG)} recusados (${l.motivoRecusa}${l.destinoRecusa ? `; ${l.destinoRecusa.toLowerCase()}` : ''})` : ''}. Por ${l.triadoPor}.`, estado: l.aprovadoG ? 'feita' : 'interrompida', em: l.triadoEm });
  if (l.situacao === 'disponivel') e.push({ titulo: 'Esperando uma instituição', texto: `Retirar em ${l.pontoRetirada} até ${quando(l.retirarAte)}.`, estado: 'atual', em: null });
  if (l.situacao === 'reservado') e.push({ titulo: `Reservado para ${l.receptorCodigo}`, texto: `Retirar em ${l.pontoRetirada} até ${quando(l.retirarAte)}. Conta na meta quando o peso for confirmado.`, estado: 'atual', em: null });
  if (l.situacao === 'confirmado') e.push({ titulo: 'Entrega confirmada', texto: `${l.receptorCodigo} recebeu ${kg(l.entregueG)}.${l.divergencia ? ` Diferença: ${l.divergencia}.` : ''} ${l.comprovante}.`, estado: 'feita', em: l.confirmadoEm });
  if (l.destino === 'pedagogico') e.push({ titulo: l.usadoG ? 'Usado na cozinha' : 'Liberado para a cozinha', texto: l.usadoG ? `${kg(l.usadoG)} em ${l.ensaios.join(', ')}; ${kg(l.perdaG)} de perda de preparo. Saldo: ${kg(l.saldoG)}.` : 'Informe este lote em uma ficha de ensaio.', estado: l.saldoG === 0 ? 'feita' : 'atual', em: null });
  if (l.situacao === 'semDestino' || l.situacao === 'anulado') e.push({ titulo: l.situacao === 'anulado' ? 'Registro anulado' : 'Encerrado sem destino', texto: l.observacao ?? '', estado: 'interrompida', em: null });
  return e;
}

export function LotePagina() {
  const { id } = useParams();
  const lote = useEquipe<Lote>(`/lotes/${id}`);
  const livro = useEquipe<Livro>('/lotes');
  const coord = useCoordenacao();
  const [janela, setJanela] = useState<'reservar' | 'confirmar' | 'liberar' | 'encerrar' | 'reabrir' | 'anular' | null>(null);
  const acao = useAcao((x: { metodo: 'POST' | 'DELETE'; rota: string; corpo?: object; aviso: string }) => equipe(x.metodo, `/lotes/${id}${x.rota}`, x.corpo).then(() => avisar(x.aviso)));
  const fechar = () => setJanela(null);
  return (
    <div className="pilha larga"><Voltar para="/equipe/lotes">Livro de lotes</Voltar>
      <Esperar q={lote}>{(l) => (
        <div className="lote">
          <header className="rastro"><Horti tipo={desenhoDe(l.alimento)} className="g" /><div><p className="suave">{l.codigo}</p><h1>{l.alimento}, {kg(l.recebidoG)}</h1><p><Selo tom={l.vencido ? 'tomate' : TOM[l.situacao]}>{l.vencido ? 'Prazo vencido' : l.rotulo}</Selo> {l.contadoG > 0 && <>Conta <strong>{kg(l.contadoG)}</strong> na meta.</>}</p></div></header>
          <Caminho etapas={etapas(l)} />
          <section className="cartao pilha acoes-lote"><h2>O que fazer</h2>
            {l.situacao === 'emTriagem' && <Link className="botao" to={`/equipe/lotes/${l.id}/triagem`}>Fazer triagem</Link>}
            {l.situacao === 'disponivel' && !l.vencido && <button className="botao" onClick={() => setJanela('reservar')}>Reservar para uma instituição</button>}
            {l.situacao === 'reservado' && <><button className="botao" onClick={() => setJanela('confirmar')}>Confirmar entrega</button><p className="dica">A própria instituição também pode confirmar pelo acesso dela.</p><button className="botao claro" onClick={() => setJanela('liberar')}>Cancelar reserva</button></>}
            {l.situacao === 'emEnsaio' && l.saldoG > 0 && <Link className="botao" to={`/equipe/ensaios/novo?lote=${l.id}`}>Registrar ensaio</Link>}
            {(['disponivel', 'reservado'].includes(l.situacao) || (l.situacao === 'emEnsaio' && l.saldoG > 0)) && <button className="botao claro" onClick={() => setJanela('encerrar')}>Encerrar sem destino</button>}
            {['confirmado', 'anulado'].includes(l.situacao) || (l.situacao === 'emEnsaio' && l.saldoG <= 0) ? <p>Este lote está encerrado.</p> : null}
            {coord && l.usadoG === 0 && <>{['disponivel', 'emEnsaio', 'recusado', 'semDestino'].includes(l.situacao) && <button className="elo" onClick={() => setJanela('reabrir')}>Refazer a triagem</button>}{l.situacao !== 'anulado' && <button className="elo perigoso" onClick={() => setJanela('anular')}>Anular registro errado</button>}</>}
            {l.situacao === 'emTriagem' && <Link className="elo" to={`/equipe/fichas/triagem?lote=${l.id}`}><Printer aria-hidden="true" /> Imprimir ficha de triagem</Link>}
            {l.situacao === 'reservado' && <Link className="elo" to={`/equipe/fichas/entrega?lote=${l.id}`}><Printer aria-hidden="true" /> Imprimir termo de entrega</Link>}
            <button className="elo" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir caminho</button>
          </section>
          <Anexos tipo="lote" alvo={l.id} titulo="Comprovante e fotos" dica="Termo de entrega assinado, foto da balança ou da caixa." />
          {janela === 'reservar' && <Reservar receptores={livro.data?.receptores ?? []} aoFechar={fechar} acao={(receptorId) => acao.mutateAsync({ metodo: 'POST', rota: '/reserva', corpo: { receptorId }, aviso: 'Lote reservado.' })} />}
          {janela === 'confirmar' && <ConfirmarEntrega l={l} aoFechar={fechar} acao={(corpo) => acao.mutateAsync({ metodo: 'POST', rota: '/confirmacao', corpo, aviso: 'Entrega confirmada. O peso já conta na meta.' })} />}
          {janela === 'liberar' && <Confirmar titulo="Cancelar a reserva?" texto={<p>O lote volta para a lista de disponíveis.</p>} botao="Cancelar reserva" aoFechar={fechar} acao={() => acao.mutateAsync({ metodo: 'DELETE', rota: '/reserva', aviso: 'Reserva cancelada.' })} />}
          {janela === 'encerrar' && <PedirMotivo titulo="Encerrar sem destino" texto="O peso que não teve destino comprovado não conta na meta." botao="Encerrar lote" sugestoes={['Ninguém retirou no prazo', 'Estragou antes da retirada']} aoFechar={fechar} acao={(motivo) => acao.mutateAsync({ metodo: 'POST', rota: '/encerramento', corpo: { motivo }, aviso: 'Lote encerrado.' })} />}
          {janela === 'reabrir' && <Confirmar titulo="Refazer a triagem?" texto={<p>As respostas e os pesos da triagem de {l.codigo} serão apagados para você preencher de novo.</p>} botao="Refazer triagem" aoFechar={fechar} acao={() => acao.mutateAsync({ metodo: 'DELETE', rota: '/triagem', aviso: 'Triagem reaberta.' })} />}
          {janela === 'anular' && <PedirMotivo titulo={`Anular ${l.codigo}`} texto="Use só para registro feito por engano. O lote continua no livro, marcado como anulado, e deixa de contar." botao="Anular registro" aoFechar={fechar} acao={(motivo) => acao.mutateAsync({ metodo: 'POST', rota: '/anulacao', corpo: { motivo }, aviso: 'Registro anulado.' })} />}
        </div>
      )}</Esperar></div>
  );
}

function Reservar({ receptores, acao, aoFechar }: { receptores: { id: number; codigo: string }[]; acao: (id: number) => Promise<unknown>; aoFechar: () => void }) {
  const f = useForm({ receptorId: receptores.length === 1 ? String(receptores[0].id) : '' });
  return <Janela titulo="Reservar para uma instituição" aoFechar={aoFechar}>{receptores.length === 0 ? <p>Nenhuma instituição está apta. Em <Link to="/equipe/parceiros">Parceiros</Link>, registre o termo de anuência e o responsável técnico.</p>
    : <form className="pilha" onSubmit={f.enviar(async () => { await acao(Number(f.v.receptorId)); aoFechar(); })}><Seletor f={f} nome="receptorId" rotulo="Instituição" vazio="Escolha" opcoes={receptores.map((r) => [String(r.id), r.codigo])} /><Enviar f={f}>Reservar</Enviar></form>}</Janela>;
}

function ConfirmarEntrega({ l, acao, aoFechar }: { l: Lote; acao: (c: object) => Promise<unknown>; aoFechar: () => void }) {
  const f = useForm({ recebidoG: kgParaCampo(l.aprovadoG), divergencia: '', comprovante: '' });
  const diferente = f.v.recebidoG.trim() !== kgParaCampo(l.aprovadoG);
  return (
    <Janela titulo="Confirmar entrega" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await acao({ recebidoG: lerKg(f.v.recebidoG, 'recebidoG', 'Peso recebido'), divergencia: diferente ? f.v.divergencia : null, comprovante: f.v.comprovante }); aoFechar(); })}>
      <Balanca f={f} nome="recebidoG" rotulo="Peso recebido pela instituição" dica={`A triagem aprovou ${kg(l.aprovadoG)}.`} />{diferente && <Texto f={f} nome="divergencia" rotulo="Por que o peso é diferente?" />}
      <Texto f={f} nome="comprovante" rotulo="Comprovante assinado" dica="Número do termo ou onde ele está guardado." /><Enviar f={f}>Confirmar entrega</Enviar></form></Janela>
  );
}

// ---------- Parceiros ----------

export function ParceirosPagina() {
  const q = useEquipe<Parceiros>('/parceiros');
  const coord = useCoordenacao();
  const [of, setOf] = useState<Ofertante | 'novo' | null>(null);
  const [rc, setRc] = useState<Receptor | 'novo' | null>(null);
  return (
    <div className="pilha larga">
      <header><h1>Parceiros</h1><p className="abre">{coord ? 'Quem doa e quem recebe, com seus termos de anuência.' : 'Nomes e contatos ficam só com a coordenação. A equipe trabalha com os códigos.'}</p></header>
      <Esperar q={q}>{(p) => <>
        <section className="pilha"><div className="linha entre"><h2>Quem doa</h2>{coord && <button className="botao claro menor" onClick={() => setOf('novo')}>Cadastrar</button>}</div>
          {p.ofertantes.length === 0 ? <Vazio titulo="Ninguém cadastrado ainda"><p>O cadastro também nasce a partir de uma oferta.</p></Vazio> : <ul className="lista">{p.ofertantes.map((o) => <li key={o.id}><span className="figura">{o.codigo.slice(3)}</span><div><strong>{o.nome ?? o.codigo}</strong><span>{[o.nome && o.codigo, o.tipo, o.contato, plural(o.lotes, 'lote', 'lotes')].filter(Boolean).join(' · ')}</span></div>
            {!o.ativo ? <Selo>Inativo</Selo> : o.anuenciaEm ? <Selo tom="verde">Anuência em {dia(o.anuenciaEm)}</Selo> : <Selo tom="amarelo">Falta anuência</Selo>}{coord && <button className="botao claro menor" onClick={() => setOf(o)} aria-label={`Editar ${o.codigo}`}>Editar</button>}</li>)}</ul>}</section>
        <section className="pilha"><div className="linha entre"><h2>Quem recebe</h2>{coord && <button className="botao claro menor" onClick={() => setRc('novo')}>Cadastrar</button>}</div>
          {p.receptores.length === 0 ? <Vazio titulo="Nenhuma instituição ainda" /> : <ul className="lista">{p.receptores.map((r) => <li key={r.id}><span className="figura">{r.codigo.slice(3)}</span><div><strong>{r.nome ?? r.codigo}</strong><span>{[r.nome && r.codigo, r.capacidade, r.rtNome && `RT: ${r.rtNome}`].filter(Boolean).join(' · ')}</span></div>
            {!r.ativo ? <Selo>Inativa</Selo> : r.apto ? <Selo tom="verde"><ShieldCheck aria-hidden="true" /> Apta</Selo> : <Selo tom="amarelo">Falta {[!r.anuenciaEm && 'anuência', coord && !(r.rtNome && r.rtRegistro) && 'responsável técnico'].filter(Boolean).join(' e ') || 'completar o cadastro'}</Selo>}{coord && <button className="botao claro menor" onClick={() => setRc(r)} aria-label={`Editar ${r.codigo}`}>Editar</button>}</li>)}</ul>}</section>
      </>}</Esperar>
      {of && <EditarOfertante o={of === 'novo' ? null : of} aoFechar={() => setOf(null)} />}
      {rc && <EditarReceptor r={rc === 'novo' ? null : rc} aoFechar={() => setRc(null)} />}
    </div>
  );
}

function EditarOfertante({ o, aoFechar }: { o: Ofertante | null; aoFechar: () => void }) {
  const f = useForm({ nome: o?.nome ?? '', contato: o?.contato ?? '', tipo: o?.tipo ?? '', local: o?.local ?? '', anuenciaEm: o?.anuenciaEm ?? '', anuenciaEvidencia: o?.anuenciaEvidencia ?? '', ativo: o?.ativo ?? true });
  const salvar = useAcao(() => equipe<Criado>(o ? 'PUT' : 'POST', `/ofertantes${o ? `/${o.id}` : ''}`, { ...f.v, anuenciaEm: f.v.anuenciaEm || null }));
  const apagar = useAcao(() => equipe('DELETE', `/ofertantes/${o!.id}/dados`));
  const [apagando, setApagando] = useState(false);
  if (apagando) return <Confirmar perigo titulo={`Apagar os dados de ${o!.codigo}?`} texto={<p>Nome, contato, local, termo e arquivos anexados serão apagados e não poderão ser recuperados. Os pesos dos lotes continuam no livro, sem identificar a pessoa.</p>} botao="Apagar dados pessoais" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return (
    <Janela titulo={o ? `Editar ${o.codigo}` : 'Cadastrar quem doa'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const r = await salvar.mutateAsync(); avisar(`${r.codigo} salvo.`); aoFechar(); })}>
      <Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="contato" rotulo="Telefone ou e-mail" opcional /><div className="dois"><Texto f={f} nome="tipo" rotulo="Tipo" opcional placeholder="Feira, sítio, comércio" /><Texto f={f} nome="local" rotulo="Local" opcional /></div>
      <h3>Termo de anuência</h3><div className="dois"><Texto f={f} nome="anuenciaEm" rotulo="Assinado em" type="date" max={hoje()} /><Texto f={f} nome="anuenciaEvidencia" rotulo="Onde está guardado" /></div>
      {o ? <Anexos tipo="ofertante" alvo={o.id} titulo="Termo digitalizado" /> : <p className="dica">Depois de salvar, você pode anexar o termo.</p>}
      <Marcar f={f} nome="ativo">Cadastro ativo</Marcar><Enviar f={f}>Salvar</Enviar>{o && <button type="button" className="elo perigoso" onClick={() => setApagando(true)}>Apagar dados pessoais</button>}</form></Janela>
  );
}

function EditarReceptor({ r, aoFechar }: { r: Receptor | null; aoFechar: () => void }) {
  const f = useForm({ nome: r?.nome ?? '', contato: r?.contato ?? '', capacidade: r?.capacidade ?? '', rtNome: r?.rtNome ?? '', rtRegistro: r?.rtRegistro ?? '', anuenciaEm: r?.anuenciaEm ?? '', anuenciaEvidencia: r?.anuenciaEvidencia ?? '', ativo: r?.ativo ?? true });
  const salvar = useAcao(() => equipe<Criado>(r ? 'PUT' : 'POST', `/receptores${r ? `/${r.id}` : ''}`, { ...f.v, anuenciaEm: f.v.anuenciaEm || null }));
  const apagar = useAcao(() => equipe('DELETE', `/receptores/${r!.id}/dados`));
  const [apagando, setApagando] = useState(false);
  if (apagando) return <Confirmar perigo titulo={`Apagar os dados de ${r!.codigo}?`} texto={<p>Contato, responsável técnico, termo e arquivos anexados serão apagados e não poderão ser recuperados. O nome da instituição e os pesos entregues continuam, e também os termos de entrega anexados aos lotes e os acessos desligados. Confira os lotes e use Apagar dados em Ajustes, Quem tem acesso.</p>} botao="Apagar dados" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return (
    <Janela titulo={r ? `Editar ${r.codigo}` : 'Cadastrar instituição'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync(); avisar(`${x.codigo} salva.`); aoFechar(); })}>
      <Texto f={f} nome="nome" rotulo="Nome da instituição" /><div className="dois"><Texto f={f} nome="contato" rotulo="Telefone ou e-mail" opcional /><Texto f={f} nome="capacidade" rotulo="Quanto consegue retirar" opcional placeholder="Até 30 kg por vez" /></div>
      <h3>Responsável técnico</h3><p className="dica">Exigido pela Lei nº 15.224/2025, art. 14. Sem ele, a instituição não consegue reservar.</p><div className="dois"><Texto f={f} nome="rtNome" rotulo="Nome" /><Texto f={f} nome="rtRegistro" rotulo="Registro profissional" placeholder="CRN 0000" /></div>
      <h3>Termo de anuência</h3><div className="dois"><Texto f={f} nome="anuenciaEm" rotulo="Assinado em" type="date" max={hoje()} /><Texto f={f} nome="anuenciaEvidencia" rotulo="Onde está guardado" /></div>
      {r ? <Anexos tipo="receptor" alvo={r.id} titulo="Termo digitalizado" /> : <p className="dica">Depois de salvar, você pode anexar o termo.</p>}
      <Marcar f={f} nome="ativo">Cadastro ativo</Marcar>
      {r?.ativo && !f.v.ativo && (r.acessos > 0 || r.reservados > 0) && <div className="faixa amarelo">{r.acessos > 0 && <p>Ao salvar, {plural(r.acessos, 'acesso desta instituição é desligado', 'acessos desta instituição são desligados')}.</p>}{r.reservados > 0 && <p>Ela ainda tem {plural(r.reservados, 'lote reservado', 'lotes reservados')}. Confirme a entrega com o termo assinado ou cancele a reserva em Lotes.</p>}</div>}
      <Enviar f={f}>Salvar</Enviar>{r && !r.ativo && <button type="button" className="elo perigoso" onClick={() => setApagando(true)}>Apagar dados das pessoas</button>}</form></Janela>
  );
}

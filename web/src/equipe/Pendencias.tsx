import { Plus } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router';
import { equipe, useAcao, useEquipe } from '../api.ts';
import { dia, hoje, plural } from '../formato.ts';
import type { Criado, Pendencia, SituacaoPendencia } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Marcar, Medidor, Selo, Texto, useForm, Vazio, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';

const SITUACAO: Record<SituacaoPendencia, [string, Tom]> = { aberta: ['A resolver', 'amarelo'], andamento: ['Em andamento', 'amarelo'], resolvida: ['Resolvida', 'verde'], dispensada: ['Não se aplica', 'cinza'] };
export const emAberto = (p: { situacao: SituacaoPendencia }) => p.situacao === 'aberta' || p.situacao === 'andamento';
const ehLink = (t: string | null) => /^https?:\/\//i.test(t ?? '');

/** O que falta decidir ou providenciar. A lista é da coordenação: tudo pode ser incluído, editado e excluído. */
export function PendenciasPagina() {
  const q = useEquipe<Pendencia[]>('/pendencias');
  const coord = useCoordenacao();
  const [busca, setBusca] = useSearchParams();
  const [editar, setEditar] = useState<Pendencia | 'nova' | null>(null);
  const sugerir = useAcao(() => equipe('POST', '/pendencias/modelo'));
  const abrir = busca.get('abrir');
  useEffect(() => { if (!abrir || !q.data) return; if (coord) setEditar(q.data.find((p) => String(p.id) === abrir) ?? null); setBusca({}, { replace: true }); }, [abrir, q.data, coord]);
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Pendências</h1><p className="abre">O que a escola, a SECTI e a equipe ainda precisam decidir ou providenciar.</p></div>{coord && <button className="botao" onClick={() => setEditar('nova')}><Plus aria-hidden="true" /> Incluir pendência</button>}</header>
      {sugerir.error && <p className="faixa tomate" role="alert">{sugerir.error.message}</p>}
      <Esperar q={q}>{(l) => {
        if (l.length === 0) return <Vazio titulo="Nenhuma pendência na lista">{coord ? <><p>Comece por uma lista sugerida, com privacidade, segurança e hospedagem. Depois mude o que quiser.</p><button className="botao" disabled={sugerir.isPending} onClick={() => sugerir.mutate(undefined, { onSuccess: () => avisar('Lista criada. Agora edite do seu jeito.') })}>Usar a lista sugerida</button></> : <p>Quem monta a lista é a coordenação.</p>}</Vazio>;
        const [abertas, prontas] = [l.filter(emAberto), l.filter((p) => !emAberto(p))];
        return <>
          <section className="pilha curta"><p><strong>{prontas.length} de {plural(l.length, 'pendência resolvida', 'pendências resolvidas')}</strong></p><Medidor valor={prontas.length} meta={l.length} rotulo="Pendências resolvidas" /></section>
          {abertas.length > 0 && <Lista titulo="Falta resolver" l={abertas} aoEditar={coord ? setEditar : undefined} />}
          {prontas.length > 0 && <Lista titulo="Já resolvidas" l={prontas} aoEditar={coord ? setEditar : undefined} />}</>;
      }}</Esperar>
      {editar && <EditarPendencia p={editar === 'nova' ? null : editar} aoFechar={() => setEditar(null)} />}</div>
  );
}

const Lista = ({ titulo, l, aoEditar }: { titulo: string; l: Pendencia[]; aoEditar?: (p: Pendencia) => void }) => (
  <section className="pilha"><h2>{titulo}</h2><ul className="lista riscos">{l.map((p) => {
    const atrasada = emAberto(p) && !!p.prazo && p.prazo < hoje();
    const notas = [p.quemDecide, emAberto(p) && p.prazo && `até ${dia(p.prazo)}`, emAberto(p) && p.trava && 'precisa estar resolvida antes das doações reais', p.noAviso && (p.situacao === 'resolvida' ? 'aparece no aviso de privacidade' : emAberto(p) && 'vai para o aviso de privacidade quando resolver'), p.anexos > 0 && plural(p.anexos, 'arquivo anexado', 'arquivos anexados')].filter(Boolean).join(' · ');
    return <li key={p.id}><Selo tom={atrasada ? 'tomate' : SITUACAO[p.situacao][1]}>{atrasada ? 'Atrasada' : SITUACAO[p.situacao][0]}</Selo>
      <div><strong>{p.titulo}</strong>{emAberto(p) && p.detalhe && <span>{p.detalhe}</span>}{p.decisao && <span className="linhas"><strong>{p.situacao === 'dispensada' ? 'Por quê:' : p.resolvidaEm ? `Decidido em ${dia(p.resolvidaEm)}:` : 'Até agora:'}</strong> {p.decisao}</span>}
        {p.evidencia && <span>{ehLink(p.evidencia) ? <a href={p.evidencia} target="_blank" rel="noreferrer">Abrir documento</a> : `Documento: ${p.evidencia}`}</span>}{notas && <small>{notas}</small>}</div>
      {aoEditar && <button className="botao claro menor" onClick={() => aoEditar(p)} aria-label={`Editar: ${p.titulo}`}>Editar</button>}</li>;
  })}</ul></section>
);

function EditarPendencia({ p, aoFechar }: { p: Pendencia | null; aoFechar: () => void }) {
  const [salva, setSalva] = useState<number | null>(p?.id ?? null);
  const documentos = useRef<HTMLParagraphElement>(null);
  useEffect(() => { if (!p && salva) documentos.current?.focus(); }, [salva]);
  const [excluir, setExcluir] = useState(false);
  const f = useForm({
    titulo: p?.titulo ?? '', detalhe: p?.detalhe ?? '', quemDecide: p?.quemDecide ?? '', prazo: p?.prazo ?? '', situacao: p?.situacao ?? 'aberta' as SituacaoPendencia,
    decisao: p?.decisao ?? '', evidencia: p?.evidencia ?? '', resolvidaEm: p?.resolvidaEm ?? hoje(), trava: p?.trava ?? false, noAviso: p?.noAviso ?? false,
  });
  const salvar = useAcao(() => equipe<Criado>(salva ? 'PUT' : 'POST', `/pendencias${salva ? `/${salva}` : ''}`, { ...f.v, prazo: f.v.prazo || null, resolvidaEm: f.v.resolvidaEm || null, revisao: p?.revisao ?? 1 }));
  const apagar = useAcao(() => equipe('DELETE', `/pendencias/${salva}`));
  const pronta = !emAberto(f.v);
  if (excluir) return <Confirmar perigo titulo="Excluir esta pendência?" texto={<p>Ela e os arquivos anexados serão apagados. Se só não vale para o projeto, prefira marcar “Não se aplica”: assim fica registrado o porquê.</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await apagar.mutateAsync(); avisar('Pendência excluída.'); aoFechar(); }} />;
  return <Janela titulo={salva ? 'Editar pendência' : 'Incluir pendência'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync(); if (salva) { avisar('Pendência salva.'); aoFechar(); } else setSalva(x.id); })}>
    <Texto f={f} nome="titulo" rotulo="O que falta" /><Texto f={f} nome="detalhe" rotulo="Explicação" area linhas={3} opcional />
    <div className="dois"><Texto f={f} nome="quemDecide" rotulo="Quem decide" opcional /><Texto f={f} nome="prazo" rotulo="Prazo" type="date" opcional /></div>
    <Escolha f={f} nome="situacao" rotulo="Como está?" classe="dois-cartoes" opcoes={(Object.keys(SITUACAO) as SituacaoPendencia[]).map((k) => ({ valor: k, titulo: SITUACAO[k][0] }))} />
    <Texto f={f} nome="decisao" rotulo={f.v.situacao === 'dispensada' ? 'Por que não se aplica' : 'O que ficou decidido'} area linhas={3} opcional={!pronta} />
    {pronta && <Texto f={f} nome="resolvidaEm" rotulo="Data da decisão" type="date" max={hoje()} />}
    <Texto f={f} nome="evidencia" rotulo="Onde está o documento" opcional dica="Um link ou o lugar em que está guardado." />
    {!p && salva && <p className="faixa" role="status" tabIndex={-1} ref={documentos}><strong>Pendência salva.</strong> Se quiser, anexe o documento. Depois, pode fechar.</p>}
    {salva ? <Anexos tipo="pendencia" alvo={salva} titulo="Documentos" dica="Só a coordenação abre." /> : <p className="dica">Depois de salvar, você pode anexar o documento assinado.</p>}
    <Marcar f={f} nome="trava">As doações reais só começam depois que isto estiver resolvido.</Marcar>
    <Marcar f={f} nome="noAviso">Quando resolver, mostrar o título e a decisão no aviso de privacidade.</Marcar>
    {f.v.noAviso && <p className="dica">Todo mundo vai ler. Escreva o título como resposta, por exemplo “Como conferimos quem pede”, e não coloque nome nem contato de pessoas.</p>}
    <Enviar f={f}>Salvar</Enviar>{salva && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir pendência</button>}</form></Janela>;
}

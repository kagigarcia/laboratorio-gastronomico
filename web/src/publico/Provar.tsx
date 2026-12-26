import { useQuery } from '@tanstack/react-query';
import { TriangleAlert } from 'lucide-react';
import { useEffect, useRef, type ReactNode } from 'react';
import { Link, useParams } from 'react-router';
import { pedir } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { ASPECTOS, AUTONOMIA, ESCALA, PONTOS } from '../sabor.ts';
import type { Autonomia, ProvaPublica } from '../tipos.ts';
import { Enviar, Escolha, Esperar, Marcar, Texto, useForm, Vazio } from '../ui.tsx';

/** Leva o foco ao título quando a tela muda, para quem usa leitor de tela. */
function useTitulo(mudou: unknown) {
  const titulo = useRef<HTMLHeadingElement>(null);
  const primeira = useRef(true);
  useEffect(() => { if (primeira.current) { primeira.current = false; return; } titulo.current?.focus(); window.scrollTo({ top: 0 }); }, [mudou]);
  return titulo;
}
const Obrigado = ({ titulo, texto, outra, refTitulo }: { titulo: string; texto: ReactNode; outra: () => void; refTitulo: React.RefObject<HTMLHeadingElement | null> }) =>
  <div className="estreita"><header className="pronto pilha centro"><Horti tipo="tomate" className="g" /><h1 ref={refTitulo} tabIndex={-1}>{titulo}</h1><p>{texto}</p><div className="acoes"><button className="botao" onClick={outra}>Próxima pessoa</button></div></header></div>;
const Fechado = ({ titulo, texto }: { titulo: string; texto: string }) => <div className="estreita"><Vazio titulo={titulo}><p>{texto}</p><Link className="botao" to="/">Ir para o início</Link></Vazio></div>;

// ---------- Prova de sabor ----------

export function Provar() {
  const { codigo = '' } = useParams();
  const rota = `/api/provas/${encodeURIComponent(codigo)}`;
  const q = useQuery({ queryKey: ['provar', codigo], queryFn: () => pedir<ProvaPublica>('GET', rota), retry: false });
  if (q.error) return <Fechado titulo="Prova fechada" texto={q.error.message} />;
  return <Esperar q={q}>{(p) => <Notas p={p} rota={rota} />}</Esperar>;
}

const SEM_NOTAS = { aceite: false, aparencia: null as number | null, aroma: null as number | null, sabor: null as number | null, textura: null as number | null, geral: null as number | null, comentario: '', enviada: false, vez: 0 };

function Notas({ p, rota }: { p: ProvaPublica; rota: string }) {
  const f = useForm(SEM_NOTAS);
  const { v } = f;
  const titulo = useTitulo(`${v.enviada}${v.vez}`);
  if (v.enviada) return <Obrigado refTitulo={titulo} titulo="Notas enviadas" texto="Obrigado! Elas ajudam a cozinha a ajustar a receita." outra={() => f.definir((x) => ({ ...SEM_NOTAS, vez: x.vez + 1 }))} />;
  return (
    <div className="estreita pilha larga">
      <header className="linha"><Horti tipo={desenhoDe(p.prototipo)} className="m" /><div><p className="suave">Prova de sabor{p.simulado && ' · registro de teste'}</p><h1 ref={titulo} tabIndex={-1}>{p.prototipo}</h1></div></header>
      <form className="pilha larga" key={v.vez} onSubmit={f.enviar(async () => { const { enviada: _e, vez: _v, ...corpo } = v; await pedir('POST', rota, corpo); f.mudar('enviada', true); })}>
        <section className="cartao pilha"><h2>Antes de provar</h2><p><strong>Ingredientes:</strong> {new Intl.ListFormat('pt-BR').format(p.ingredientes.map((x) => x.toLowerCase()))}.</p>
          <p className="faixa tomate com-icone"><TriangleAlert aria-hidden="true" /><span><strong>Alergênicos:</strong> {p.alergenicos}</span></p>
          <p>Participar é opcional e não pedimos seu nome. Se tiver alergia, restrição ou dúvida, não prove. Menor de 18 anos só com autorização do responsável.</p>
          <Marcar f={f} nome="aceite">Li os ingredientes e quero participar.</Marcar></section>
        {v.aceite && <><p className="abre">De 1 a 9, quanto você gostou?</p>
          {ASPECTOS.map(([k, nome]) => <Escala key={k} nome={k} rotulo={nome} valor={v[k]} aoMudar={(n) => f.mudar(k, n)} erro={f.erro?.campo === k ? f.erro.texto : undefined} />)}
          <Texto f={f} nome="comentario" rotulo="O que mudaria nesta receita?" area linhas={3} opcional dica="Não escreva nomes." />
          <div className="acoes"><Enviar f={f} classe="grande">Enviar notas</Enviar></div></>}
      </form>
    </div>
  );
}

function Escala({ nome, rotulo, valor, aoMudar, erro }: { nome: string; rotulo: string; valor: number | null; aoMudar: (n: number) => void; erro?: string }) {
  return (
    <fieldset className="escala" data-campo={nome} tabIndex={-1}><legend>{rotulo}<span aria-live="polite">{valor && ESCALA[valor - 1]}</span></legend>
      <div>{ESCALA.map((t, i) => <label key={t} title={t}><input type="radio" name={nome} value={i + 1} checked={valor === i + 1} onChange={() => aoMudar(i + 1)} aria-label={`${i + 1}, ${t.toLowerCase()}`} /><b aria-hidden="true">{i + 1}</b></label>)}</div>
      <p className="pontas" aria-hidden="true"><span>{ESCALA[0]}</span><span>{ESCALA[8]}</span></p>
      {erro && <p className="erro">{erro}</p>}</fieldset>
  );
}

// ---------- Autoavaliação dos estudantes ----------

export function Autoavaliar() {
  const { codigo = '' } = useParams();
  const rota = `/api/autoavaliacoes/${encodeURIComponent(codigo)}`;
  const q = useQuery({ queryKey: ['autoavaliar', codigo], queryFn: () => pedir<{ simulado: boolean }>('GET', rota), retry: false });
  if (q.error) return <Fechado titulo="Questionário fechado" texto={q.error.message} />;
  return <Esperar q={q}>{(x) => <Perguntas simulado={x.simulado} rota={rota} />}</Esperar>;
}

const EM_BRANCO = { rendimento: '' as Autonomia | '', boasPraticas: '' as Autonomia | '', registro: '' as Autonomia | '', aprendi: '', falta: '', enviada: false, vez: 0 };

function Perguntas({ simulado, rota }: { simulado: boolean; rota: string }) {
  const f = useForm(EM_BRANCO);
  const { v } = f;
  const titulo = useTitulo(`${v.enviada}${v.vez}`);
  if (v.enviada) return <Obrigado refTitulo={titulo} titulo="Resposta enviada" texto="Obrigado! Ela ajuda a planejar as próximas aulas." outra={() => f.definir((x) => ({ ...EM_BRANCO, vez: x.vez + 1 }))} />;
  return (
    <div className="estreita pilha larga">
      <header><p className="suave">Para estudantes do projeto{simulado && ' · registro de teste'}</p><h1 ref={titulo} tabIndex={-1}>O que você já faz sem ajuda?</h1><p className="abre">Não vale nota e não pedimos seu nome. Dizer que ainda não sabe ajuda tanto quanto dizer que sabe.</p></header>
      <form className="pilha larga" key={v.vez} onSubmit={f.enviar(async () => { await pedir('POST', rota, { rendimento: v.rendimento || null, boasPraticas: v.boasPraticas || null, registro: v.registro || null, aprendi: v.aprendi, falta: v.falta }); f.mudar('enviada', true); })}>
        {PONTOS.map(([k, nome, texto]) => <Escolha key={k} f={f} nome={k} rotulo={<>{nome}<small className="dica">{texto}</small></>} classe="tres" opcoes={(Object.keys(AUTONOMIA) as Autonomia[]).map((a) => ({ valor: a, titulo: AUTONOMIA[a] }))} />)}
        <Texto f={f} nome="aprendi" rotulo="O que você aprendeu e vai usar" area linhas={2} opcional /><Texto f={f} nome="falta" rotulo="O que ainda é difícil" area linhas={2} opcional dica="Não escreva nomes." />
        <div className="acoes"><Enviar f={f} classe="grande">Enviar resposta</Enviar></div>
      </form>
    </div>
  );
}

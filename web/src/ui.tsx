import { Check, ChevronLeft, CircleAlert, Minus, Plus, X } from 'lucide-react';
import { useEffect, useId, useRef, useState, useSyncExternalStore, type FormEvent, type InputHTMLAttributes, type ReactNode } from 'react';
import { Link } from 'react-router';
import { ErroApi } from './api.ts';
import { dia, instante, isoDia, opcoesPrazo, paraDataHora } from './formato.ts';
import type { EstadoEtapa, Etapa } from './tipos.ts';

// ---------- Avisos rápidos ----------

let aviso: { id: number; texto: string } | null = null;
const ouvintes = new Set<() => void>();
const mudar = (novo: typeof aviso) => { aviso = novo; for (const f of ouvintes) f(); };
export function avisar(texto: string) {
  const id = Date.now();
  mudar({ id, texto });
  setTimeout(() => aviso?.id === id && mudar(null), 4500);
}
export function Avisos() {
  const a = useSyncExternalStore((f) => { ouvintes.add(f); return () => ouvintes.delete(f); }, () => aviso);
  return <div className="avisos" role="status">{a && <p key={a.id}><Check aria-hidden="true" /> {a.texto}</p>}</div>;
}

// ---------- Formulários ----------

export interface Erro { campo?: string; texto: string }
export interface Form<T> {
  v: T; erro: Erro | null; enviando: boolean;
  mudar: <K extends keyof T>(campo: K, valor: T[K]) => void;
  definir: (f: (v: T) => T) => void;
  enviar: (f: () => Promise<unknown>) => (e?: FormEvent) => Promise<void>;
  falhar: (e: Erro | null) => void;
}
/** Estado de um formulário. Erros da API aparecem ao lado do campo certo. */
export function useForm<T extends object>(inicial: T | (() => T)): Form<T> {
  const [v, definir] = useState(inicial);
  const [erro, falhar] = useState<Erro | null>(null);
  const [enviando, setEnviando] = useState(false);
  useEffect(() => {
    const alvo = erro?.campo && document.querySelector<HTMLElement>(`[name="${CSS.escape(erro.campo)}"], [data-campo="${CSS.escape(erro.campo)}"]`);
    if (!alvo) return;
    // O campo pode estar em uma parte fechada da tela: sem abrir, ninguém veria a mensagem.
    for (let parte = alvo.closest('details'); parte; parte = parte.parentElement?.closest('details') ?? null) parte.open = true;
    alvo.focus();
    // A mensagem vem embaixo do campo e pode ficar fora da parte visível, principalmente em janela e no celular.
    (document.getElementById(alvo.getAttribute('aria-describedby') ?? '') ?? alvo.querySelector('.erro') ?? alvo).scrollIntoView({ block: 'nearest' });
  }, [erro]);
  return {
    v, erro, enviando, falhar, definir,
    mudar: (campo, valor) => { definir((x) => ({ ...x, [campo]: valor })); if (erro?.campo === campo) falhar(null); },
    enviar: (f) => async (e) => {
      e?.preventDefault();
      falhar(null);
      setEnviando(true);
      try { await f(); }
      catch (x) { falhar(x instanceof ErroApi ? { campo: x.campo, texto: x.message } : { texto: 'Algo deu errado. Tente de novo.' }); if (!(x instanceof ErroApi)) console.error(x); }
      finally { setEnviando(false); }
    },
  };
}
type Chave<T, V> = { [K in keyof T]-?: T[K] extends V ? K : never }[keyof T] & string;

function Moldura({ id, rotulo, dica, erro, opcional, children }: { id: string; rotulo: ReactNode; dica?: ReactNode; erro?: string; opcional?: boolean; children: ReactNode }) {
  return (
    <div className={`campo ${erro ? 'com-erro' : ''}`}>
      <label htmlFor={id}>{rotulo}{opcional && <span className="opcional"> opcional</span>}</label>
      {children}
      {erro ? <p className="erro" id={`${id}-d`}><CircleAlert aria-hidden="true" /> {erro}</p> : dica && <p className="dica" id={`${id}-d`}>{dica}</p>}
    </div>
  );
}

interface PropsTexto<T> { f: Form<T>; nome: Chave<T, string>; rotulo: ReactNode; dica?: ReactNode; opcional?: boolean; area?: boolean; unidade?: string; linhas?: number }
export function Texto<T extends object>({ f, nome, rotulo, dica, opcional, area, unidade, linhas = 4, ...resto }: PropsTexto<T> & Omit<InputHTMLAttributes<HTMLInputElement>, 'value' | 'onChange'>) {
  const id = useId();
  const erro = f.erro?.campo === nome ? f.erro.texto : undefined;
  const comum = {
    id, name: nome, value: f.v[nome] as string, 'aria-invalid': !!erro, 'aria-describedby': erro || dica ? `${id}-d` : undefined,
    onChange: (e: { target: { value: string } }) => f.mudar(nome, e.target.value as T[typeof nome]),
  };
  return (
    <Moldura {...{ id, rotulo, dica, erro, opcional }}>
      {area ? <textarea rows={linhas} {...comum} placeholder={resto.placeholder} maxLength={resto.maxLength} />
        : unidade ? <span className="com-unidade"><input inputMode="decimal" autoComplete="off" {...resto} {...comum} /><span aria-hidden="true">{unidade}</span></span>
          : <input {...resto} {...comum} />}
    </Moldura>
  );
}

export function Seletor<T extends object>({ f, nome, rotulo, dica, opcoes, vazio }: { f: Form<T>; nome: Chave<T, string>; rotulo: ReactNode; dica?: ReactNode; opcoes: [string, string][]; vazio?: string }) {
  const id = useId();
  const erro = f.erro?.campo === nome ? f.erro.texto : undefined;
  return (
    <Moldura {...{ id, rotulo, dica, erro }}>
      <select id={id} name={nome} value={f.v[nome] as string} aria-invalid={!!erro} aria-describedby={erro || dica ? `${id}-d` : undefined} onChange={(e) => f.mudar(nome, e.target.value as T[typeof nome])}>
        {vazio !== undefined && <option value="">{vazio}</option>}
        {opcoes.map(([v, t]) => <option key={v} value={v}>{t}</option>)}
      </select>
    </Moldura>
  );
}

export interface Opcao<V extends string> { valor: V; titulo: string; texto?: string; figura?: ReactNode }
/** Escolha única em cartões grandes, fáceis de tocar. */
export function Cartoes<V extends string>({ rotulo, nome, valor, aoMudar, opcoes, erro, classe = '' }: { rotulo: ReactNode; nome: string; valor: V | ''; aoMudar: (v: V) => void; opcoes: Opcao<V>[]; erro?: string; classe?: string }) {
  const id = useId();
  return (
    <fieldset className={`cartoes ${classe}`} data-campo={nome} tabIndex={-1} aria-describedby={erro ? `${id}-d` : undefined}>
      <legend>{rotulo}</legend>
      <div>
        {opcoes.map((o) => (
          <label key={o.valor}>
            <input type="radio" name={id} value={o.valor} checked={valor === o.valor} onChange={() => aoMudar(o.valor)} />
            {o.figura}<span><strong>{o.titulo}</strong>{o.texto && <small>{o.texto}</small>}</span>
          </label>
        ))}
      </div>
      {erro && <p className="erro" id={`${id}-d`}><CircleAlert aria-hidden="true" /> {erro}</p>}
    </fieldset>
  );
}
export function Escolha<T extends object, K extends Chave<T, string>>({ f, nome, ...r }: { f: Form<T>; nome: K; rotulo: ReactNode; opcoes: Opcao<Exclude<T[K], ''> & string>[]; classe?: string }) {
  return <Cartoes nome={nome} valor={f.v[nome] as (Exclude<T[K], ''> & string) | ''} aoMudar={(v) => f.mudar(nome, v)} erro={f.erro?.campo === nome ? f.erro.texto : undefined} {...r} />;
}

/** Caixa de marcar. Com `numero`, guarda o número que a pessoa confirmou: se ele subir na tela, a caixa volta desmarcada. */
export function Marcar<T extends object>({ f, nome, numero, children }: { f: Form<T>; children: ReactNode } & ({ nome: Chave<T, boolean>; numero?: undefined } | { nome: Chave<T, number>; numero: number })) {
  const id = useId();
  const erro = f.erro?.campo === nome ? f.erro.texto : undefined;
  const marcada = numero === undefined ? f.v[nome] as boolean : f.v[nome] as number >= numero;
  return (
    <div className={erro ? 'com-erro' : ''}>
      <label className="marcar"><input type="checkbox" name={nome} checked={marcada} aria-invalid={!!erro} aria-describedby={erro ? `${id}-d` : undefined}
        onChange={(e) => f.mudar(nome, (numero === undefined ? e.target.checked : e.target.checked ? numero : 0) as T[typeof nome])} /><span>{children}</span></label>
      {erro && <p className="erro" id={`${id}-d`}><CircleAlert aria-hidden="true" /> {erro}</p>}
    </div>
  );
}

/** Peso em kg com botões grandes de mais e menos. */
export function Balanca<T extends object>({ f, nome, rotulo, dica }: { f: Form<T>; nome: Chave<T, string>; rotulo: string; dica?: ReactNode }) {
  const id = useId();
  const atual = Number((f.v[nome] as string).replace(',', '.')) || 0;
  const por = (v: number) => f.mudar(nome, String(Math.max(0, Math.round(v * 1000) / 1000)).replace('.', ',') as T[typeof nome]);
  const erro = f.erro?.campo === nome ? f.erro.texto : undefined;
  return (
    <Moldura {...{ id, rotulo, dica, erro }}>
      <div className="balanca">
        <button type="button" onClick={() => por(atual - 1)} aria-label="Menos 1 quilo"><Minus /></button>
        <span><input id={id} name={nome} inputMode="decimal" autoComplete="off" value={f.v[nome] as string} placeholder="0" aria-invalid={!!erro} aria-describedby={erro || dica ? `${id}-d` : undefined} onChange={(e) => f.mudar(nome, e.target.value as T[typeof nome])} /><b aria-hidden="true">kg</b></span>
        <button type="button" onClick={() => por(atual + 1)} aria-label="Mais 1 quilo"><Plus /></button>
      </div>
    </Moldura>
  );
}

/** Prazo com atalhos; o calendário só aparece para quem precisa de outro dia. */
export function Prazo<T extends object>({ f, nome, rotulo }: { f: Form<T>; nome: Chave<T, string>; rotulo: string }) {
  const [opcoes] = useState(opcoesPrazo);
  const valor = f.v[nome] as string;
  const [outro, setOutro] = useState(!!valor && !opcoes.some((o) => o.valor === valor));
  const id = useId();
  const erro = f.erro?.campo === nome ? f.erro.texto : undefined;
  const por = (v: string) => f.mudar(nome, v as T[typeof nome]);
  return (
    <fieldset className="prazo" data-campo={nome} tabIndex={-1} aria-describedby={erro ? `${id}-d` : undefined}>
      <legend>{rotulo}</legend>
      <div className="fichas">
        {opcoes.map((o) => <label key={o.valor}><input type="radio" name={id} checked={!outro && valor === o.valor} onChange={() => { setOutro(false); por(o.valor); }} /><span>{o.rotulo}</span></label>)}
        <label><input type="radio" name={id} checked={outro} onChange={() => setOutro(true)} /><span>Outro dia</span></label>
      </div>
      {outro && <input type="datetime-local" aria-label={`${rotulo}: dia e hora`} value={paraDataHora(valor || null)} onChange={(e) => por(e.target.value ? instante(e.target.value.slice(0, 10), e.target.value.slice(11, 16)) : '')} />}
      {erro && <p className="erro" id={`${id}-d`}><CircleAlert aria-hidden="true" /> {erro}</p>}
    </fieldset>
  );
}

/** Erro geral, que não pertence a um campo visível. */
export const ErroGeral = <T extends object>({ f }: { f: Form<T> }) => f.erro && (!f.erro.campo || !(f.erro.campo in f.v)) ? <p className="faixa tomate" role="alert"><CircleAlert aria-hidden="true" /> {f.erro.texto}</p> : null;
/** Erro de uma lista de itens, que não tem um campo só para mostrar a mensagem. */
export const ErroCampo = <T extends object>({ f, nome }: { f: Form<T>; nome: string }) => f.erro?.campo === nome ? <p className="erro" role="alert"><CircleAlert aria-hidden="true" /> {f.erro.texto}</p> : null;
export const Enviar = <T extends object>({ f, children, classe = '' }: { f: Form<T>; children: ReactNode; classe?: string }) =>
  <><ErroGeral f={f} /><button type="submit" className={`botao ${classe}`} disabled={f.enviando}>{f.enviando ? 'Salvando…' : children}</button></>;

// ---------- Janela ----------

/** O fechamento de uma janela aberta dentro de outra também chega aqui: só vale o desta. */
export function Janela({ titulo, aoFechar, children }: { titulo: string; aoFechar: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => { ref.current?.showModal(); }, []);
  return (
    <dialog ref={ref} className="janela" aria-label={titulo} onClose={(e) => e.target === e.currentTarget && aoFechar()} onClick={(e) => e.target === ref.current && ref.current?.close()}>
      <div><header><h2>{titulo}</h2><button type="button" className="fechar" onClick={() => ref.current?.close()} aria-label="Fechar"><X /></button></header>{children}</div>
    </dialog>
  );
}
/** Pede um motivo antes de uma ação que muda o destino do alimento. */
export function PedirMotivo({ titulo, texto, rotulo = 'Motivo', botao, sugestoes = [], acao, aoFechar }: { titulo: string; texto: ReactNode; rotulo?: string; botao: string; sugestoes?: string[]; acao: (motivo: string) => Promise<unknown>; aoFechar: () => void }) {
  const f = useForm({ motivo: '' });
  return (
    <Janela titulo={titulo} aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => { await acao(f.v.motivo); aoFechar(); })}>
        <p>{texto}</p>
        {sugestoes.length > 0 && <div className="fichas">{sugestoes.map((s) => <button type="button" key={s} onClick={() => f.mudar('motivo', s)}>{s}</button>)}</div>}
        <Texto f={f} nome="motivo" rotulo={rotulo} />
        <Enviar f={f} classe="perigo">{botao}</Enviar>
      </form>
    </Janela>
  );
}
/** Sem formulário próprio: ela pode abrir dentro de um, e confirmar não pode salvar o que está atrás. */
export function Confirmar({ titulo, texto, botao, acao, aoFechar, perigo = false }: { titulo: string; texto: ReactNode; botao: string; acao: () => Promise<unknown>; aoFechar: () => void; perigo?: boolean }) {
  const f = useForm({});
  return (
    <Janela titulo={titulo} aoFechar={aoFechar}>
      <div className="pilha"><div>{texto}</div><ErroGeral f={f} /><button type="button" className={`botao ${perigo ? 'perigo' : ''}`} disabled={f.enviando} onClick={() => void f.enviar(async () => { await acao(); aoFechar(); })()}>{f.enviando ? 'Aguarde…' : botao}</button></div>
    </Janela>
  );
}

// ---------- Peças ----------

export type Tom = 'verde' | 'amarelo' | 'tomate' | 'cinza' | 'cheio';
export const Selo = ({ tom = 'cinza', children }: { tom?: Tom; children: ReactNode }) => <span className={`selo ${tom}`}>{children}</span>;
export const Voltar = ({ para, children }: { para: string; children: ReactNode }) => <Link to={para} className="voltar"><ChevronLeft aria-hidden="true" /> {children}</Link>;
export const Vazio = ({ titulo, children, figura }: { titulo: string; children?: ReactNode; figura?: ReactNode }) => <div className="vazio">{figura}<h3>{titulo}</h3>{children}</div>;

export function Esperar<T>({ q, children }: { q: { data: T | undefined; error: Error | null; refetch: () => unknown }; children: (d: T) => ReactNode }) {
  if (q.data !== undefined) return children(q.data);
  if (q.error) return <Vazio titulo="Não foi possível abrir"><p>{q.error.message}</p><button className="botao claro" onClick={() => void q.refetch()}>Tentar de novo</button></Vazio>;
  return <div className="esperar" role="status"><span className="so-leitor">Carregando</span></div>;
}

/** Barra de progresso com valor escrito: a cor nunca é a única informação. */
export function Medidor({ valor, meta, rotulo }: { valor: number; meta: number; rotulo: string }) {
  const p = Math.min(100, (valor / meta) * 100);
  return <div className="medidor" role="progressbar" aria-label={rotulo} aria-valuenow={Math.round(p)} aria-valuemin={0} aria-valuemax={100}><span style={{ width: `${p}%` }} className={p >= 100 ? 'completo' : ''} /></div>;
}

const ESTADO: Record<EstadoEtapa, string> = { feita: 'concluída', atual: 'em andamento', futura: 'ainda não começou', interrompida: 'interrompida' };
/** O caminho do alimento, em etapas. */
export function Caminho({ etapas }: { etapas: Etapa[] }) {
  return (
    <ol className="caminho">
      {etapas.map((e) => (
        <li key={e.titulo} className={e.estado} aria-current={e.estado === 'atual' ? 'step' : undefined}>
          <i aria-hidden="true">{e.estado === 'feita' ? <Check /> : e.estado === 'interrompida' ? <X /> : null}</i>
          <div><h3>{e.titulo}<span className="so-leitor"> ({ESTADO[e.estado]})</span></h3><p>{e.texto}</p>{e.em && <time dateTime={e.em}>{isoDia(new Date(e.em)) === isoDia(new Date()) ? 'hoje' : dia(e.em)}</time>}</div>
        </li>
      ))}
    </ol>
  );
}
export const Linhas = ({ children }: { children: string | null | undefined }) => <p className="linhas">{children || '—'}</p>;

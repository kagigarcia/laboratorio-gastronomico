import { useQuery } from '@tanstack/react-query';
import { Check, X } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Link, useParams } from 'react-router';
import { pedir } from '../api.ts';
import { Horti } from '../desenhos.tsx';
import type { Momento, Preparo, Questionario, Respondida } from '../tipos.ts';
import { Cartoes, Enviar, Escolha, Esperar, Texto, useForm, Vazio } from '../ui.tsx';

/** Questionário da oficina, aberto pelo QR Code. Não pede nome. */
export function Avaliar() {
  const { codigo = '' } = useParams();
  const rota = `/api/avaliacoes/${encodeURIComponent(codigo)}`;
  const q = useQuery({ queryKey: ['avaliar', codigo], queryFn: () => pedir<Questionario>('GET', rota), retry: false });
  if (q.error) return <div className="estreita"><Vazio titulo="Questionário fechado"><p>{q.error.message}</p><Link className="botao" to="/aprender">Ver oficinas</Link></Vazio></div>;
  return <Esperar q={q}>{(x) => <Perguntas q={x} rota={rota} />}</Esperar>;
}

const VAZIO = { momento: '' as Momento | '', respostas: [] as (number | null)[], preparo: '' as Preparo | '', comentario: '', resultado: null as Respondida | null, vez: 0 };

function Perguntas({ q, rota }: { q: Questionario; rota: string }) {
  const f = useForm(VAZIO);
  const { v } = f;
  const titulo = useRef<HTMLHeadingElement>(null);
  const primeira = useRef(true);
  useEffect(() => { if (primeira.current) { primeira.current = false; return; } titulo.current?.focus(); window.scrollTo({ top: 0 }); }, [v.resultado, v.vez]);
  if (v.resultado) return <Pronto r={v.resultado} titulo={titulo} outra={() => f.definir((x) => ({ ...VAZIO, momento: x.momento, vez: x.vez + 1 }))} />;
  return (
    <div className="estreita pilha larga">
      <header><p className="suave">{q.oficina}{q.simulado && ' · registro de teste'}</p><h1 ref={titulo} tabIndex={-1}>O que você já sabe?</h1><p className="abre">Seis perguntas rápidas. Não é prova e ninguém vai saber quem respondeu: não pedimos seu nome.</p></header>
      <form className="pilha larga" key={v.vez} onSubmit={f.enviar(async () => f.mudar('resultado', await pedir<Respondida>('POST', rota, { momento: v.momento || null, respostas: q.perguntas.map((_, i) => v.respostas[i] ?? null), preparo: v.preparo || null, comentario: v.comentario })))}>
        <Escolha f={f} nome="momento" rotulo="Você está respondendo" classe="dois-cartoes" opcoes={[{ valor: 'antes', titulo: 'Antes da oficina', texto: 'Ela ainda vai começar.' }, { valor: 'depois', titulo: 'Depois da oficina', texto: 'Ela acabou de terminar.' }]} />
        {q.perguntas.map((p, i) => <Cartoes key={p.id} nome={`respostas.${i}`} rotulo={`${i + 1}. ${p.texto}`} classe="uma-coluna" valor={v.respostas[i] == null ? '' : String(v.respostas[i])} opcoes={p.opcoes.map((t, n) => ({ valor: String(n), titulo: t }))}
          erro={f.erro?.campo === `respostas.${i}` ? 'Escolha uma resposta. Se não souber, marque “Não sei”.' : undefined}
          aoMudar={(n) => { f.definir((x) => { const r = [...x.respostas]; r[i] = Number(n); return { ...x, respostas: r }; }); if (f.erro?.campo === `respostas.${i}`) f.falhar(null); }} />)}
        <Escolha f={f} nome="preparo" rotulo="Você se sente preparado para aproveitar melhor os alimentos em casa?" classe="tres" opcoes={[{ valor: 'sim', titulo: 'Sim' }, { valor: 'emParte', titulo: 'Em parte' }, { valor: 'aindaNao', titulo: 'Ainda não' }]} />
        {v.momento === 'depois' && <Texto f={f} nome="comentario" rotulo="O que podemos melhorar?" area linhas={3} opcional dica="Não escreva nomes." />}
        <div className="acoes"><Enviar f={f} classe="grande">Enviar respostas</Enviar></div>
      </form>
    </div>
  );
}

function Pronto({ r, titulo, outra }: { r: Respondida; titulo: React.RefObject<HTMLHeadingElement | null>; outra: () => void }) {
  return (
    <div className="estreita pilha larga">
      <header className="pronto pilha centro"><Horti tipo={r.acertos === null ? 'cenoura' : 'tomate'} className="g" /><h1 ref={titulo} tabIndex={-1}>{r.acertos === null ? 'Respostas enviadas' : `Você acertou ${r.acertos} de ${r.total}`}</h1>
        <p>{r.acertos === null ? 'Obrigado! No fim da oficina, responda de novo para ver o que mudou.' : 'Obrigado por participar! Veja abaixo cada resposta.'}</p></header>
      {r.correcao.length > 0 && <ol className="correcao">{r.correcao.map((c) => <li key={c.pergunta} className={c.acertou ? 'certa' : ''}><i aria-hidden="true">{c.acertou ? <Check /> : <X />}</i><div><h2>{c.pergunta}<span className="so-leitor"> ({c.acertou ? 'acertou' : 'errou'})</span></h2><p><strong>{c.certa}.</strong> {c.porque}</p></div></li>)}</ol>}
      <div className="acoes"><button className="botao claro" onClick={outra}>Próxima pessoa</button><Link className="botao" to="/aprender">Ver receitas</Link></div>
    </div>
  );
}

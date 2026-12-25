import { QueryClient, useMutation, useQuery } from '@tanstack/react-query';
import { useSyncExternalStore } from 'react';
import type { Site } from './tipos.ts';

/** Erro com texto pronto para a pessoa ler e, quando houver, o campo do formulário a corrigir. */
export class ErroApi extends Error {
  constructor(mensagem: string, readonly campo?: string, readonly status = 400) { super(mensagem); }
}

// ---------- Caderno de teste ou oficial ----------

export type Caderno = 'teste' | 'oficial';
let caderno: Caderno | null = null;
const ouvintes = new Set<() => void>();
export function trocarCaderno(novo: Caderno | null) {
  caderno = novo;
  for (const f of ouvintes) f();
}
/** Caderno em uso. Sem escolha da pessoa, segue a fase do projeto. */
export function useCaderno(): Caderno {
  const escolhido = useSyncExternalStore((f) => { ouvintes.add(f); return () => ouvintes.delete(f); }, () => caderno);
  const { data } = useSite();
  return escolhido ?? (data?.modo === 'real' ? 'oficial' : 'teste');
}
const cadernoAtual = (): Caderno => caderno ?? (consultas.getQueryData<Site>(['site'])?.modo === 'real' ? 'oficial' : 'teste');

export const enderecoEquipe = (rota: string) => `/api/equipe${rota}?caderno=${cadernoAtual()}`;

// ---------- Pedidos ----------

export async function pedir<T = void>(metodo: 'GET' | 'POST' | 'PUT' | 'DELETE', endereco: string, corpo?: unknown): Promise<T> {
  let r: Response;
  try {
    r = await fetch(endereco, { method: metodo, ...(corpo !== undefined && { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) }) });
  } catch {
    throw new ErroApi('Sem conexão com o sistema. Confira a internet e tente de novo.', undefined, 0);
  }
  if (r.status === 204) return undefined as T;
  const dados = await r.json().catch(() => null);
  if (!r.ok) {
    if (r.status === 401 && endereco !== '/api/sessao') void consultas.invalidateQueries({ queryKey: ['site'] });
    throw new ErroApi(dados?.detail ?? 'Não foi possível concluir. Tente de novo.', dados?.campo, r.status);
  }
  return dados as T;
}
export const equipe = <T = void>(metodo: 'GET' | 'POST' | 'PUT' | 'DELETE', rota: string, corpo?: unknown) => pedir<T>(metodo, enderecoEquipe(rota), corpo);

export const consultas = new QueryClient({
  defaultOptions: { queries: { staleTime: 10_000, retry: (n, e) => n < 2 && e instanceof ErroApi && (e.status === 0 || e.status >= 500) } },
});

export const useSite = () => useQuery({ queryKey: ['site'], queryFn: () => pedir<Site>('GET', '/api/site'), staleTime: 60_000 });
export function useEquipe<T>(rota: string) {
  const c = useCaderno();
  return useQuery({ queryKey: ['equipe', c, rota], queryFn: () => equipe<T>('GET', rota) });
}
/** Ação que grava algo e atualiza tudo o que está na tela. */
export function useAcao<A = void, R = unknown>(f: (a: A) => Promise<R>) {
  return useMutation({ mutationFn: f, onSuccess: () => consultas.invalidateQueries() });
}

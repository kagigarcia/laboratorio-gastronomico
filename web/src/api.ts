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
    r = await fetch(endereco, { method: metodo, ...(corpo instanceof FormData ? { body: corpo } : corpo !== undefined && { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) }) });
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
/** Foto grande demora no celular e leva a localização junto. Aqui ela é reduzida e sai sem esses dados. */
async function reduzir(arquivo: File): Promise<File> {
  if (!/^image\/(jpeg|png|webp)$/.test(arquivo.type)) return arquivo;
  const foto = await createImageBitmap(arquivo).catch(() => null);
  if (!foto) return arquivo;
  const escala = Math.min(1, 2000 / Math.max(foto.width, foto.height));
  const tela = document.createElement('canvas');
  [tela.width, tela.height] = [Math.round(foto.width * escala), Math.round(foto.height * escala)];
  const c = tela.getContext('2d')!;
  c.fillStyle = '#fff';
  c.fillRect(0, 0, tela.width, tela.height);
  c.drawImage(foto, 0, 0, tela.width, tela.height);
  foto.close();
  const blob = await new Promise<Blob | null>((ok) => tela.toBlob(ok, 'image/jpeg', 0.86));
  return blob ? new File([blob], arquivo.name.replace(/\.\w+$/, '') + '.jpg', { type: 'image/jpeg' }) : arquivo;
}
export async function anexar(rota: string, original: File) {
  const arquivo = await reduzir(original);
  if (arquivo.size > 10_000_000) throw new ErroApi(`${original.name}: o limite é 10 MB.`);
  const corpo = new FormData();
  corpo.append('arquivo', arquivo);
  await equipe('POST', rota, corpo);
}

/** Ação que grava algo e atualiza tudo o que está na tela. */
export function useAcao<A = void, R = unknown>(f: (a: A) => Promise<R>) {
  return useMutation({ mutationFn: f, onSuccess: () => consultas.invalidateQueries() });
}

import { ErroApi } from './api.ts';

const FUSO = 'America/Sao_Paulo';
const n = (casas: number, min = 0) => new Intl.NumberFormat('pt-BR', { minimumFractionDigits: min, maximumFractionDigits: casas });
const f3 = n(3, 1), f1 = n(1), f2 = n(2, 2), f0 = n(0);

export const kg = (g: number | null | undefined) => (g == null ? '—' : `${f3.format(g / 1000)} kg`);
export const gramas = (g: number | null | undefined) => (g == null ? '—' : g >= 1000 ? kg(g) : `${f0.format(g)} g`);
export const numero = (v: number | null | undefined, casas: 1 | 2 = 1) => (v == null ? '—' : (casas === 2 ? f2 : f1).format(v));
export const porcento = (v: number | null | undefined) => (v == null ? '—' : `${f0.format(v * 100)}%`);
export const reais = (centavos: number | null) => (centavos === null ? '—' : new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(centavos / 100));
export const plural = (q: number, um: string, varios: string) => `${f0.format(q)} ${q === 1 ? um : varios}`;

/** Aceita "12,5" e "12.5". Recusa "1.500", que pode ser mil e quinhentos ou um e meio. */
export function lerNumero(texto: string, campo: string, rotulo: string): number | null {
  const t = texto.trim();
  if (!t) return null;
  if (/^\d+\.\d{3}$/.test(t)) throw new ErroApi(`${rotulo}: escreva ${t.replace('.', '')} ou ${t.replace('.', ',')}, sem ponto.`, campo);
  if (!/^\d+([.,]\d+)?$/.test(t)) throw new ErroApi(`${rotulo}: use só números, como 12,5.`, campo);
  return Number(t.replace(',', '.'));
}
export const lerKg = (texto: string, campo: string, rotulo: string) => {
  const v = lerNumero(texto, campo, rotulo);
  return v === null ? null : Math.round(v * 1000);
};
export const lerG = (texto: string, campo: string, rotulo: string) => {
  const v = lerNumero(texto, campo, rotulo);
  return v === null ? null : Math.round(v);
};
/** Número para dentro de um campo de texto. */
export const paraCampo = (v: number | null | undefined) => (v == null ? '' : String(v).replace('.', ','));
export const kgParaCampo = (g: number | null | undefined) => (g == null ? '' : paraCampo(g / 1000));

// ---------- Datas, sempre no horário do Espírito Santo ----------

const fmt = (o: Intl.DateTimeFormatOptions) => new Intl.DateTimeFormat('pt-BR', { timeZone: FUSO, ...o });
const fDia = fmt({ day: '2-digit', month: '2-digit', year: 'numeric' }), fHora = fmt({ hour: '2-digit', minute: '2-digit' }), fExtenso = fmt({ weekday: 'long', day: 'numeric', month: 'long' });
const fIso = new Intl.DateTimeFormat('en-CA', { timeZone: FUSO, year: 'numeric', month: '2-digit', day: '2-digit' });

export const isoDia = (d: Date) => fIso.format(d);
export const hoje = () => isoDia(new Date());
const maisDias = (q: number) => isoDia(new Date(Date.now() + q * 86_400_000));
/** Data sem hora ("2027-02-01") vira 01/02/2027 sem mudar de dia por causa do fuso. */
export const dia = (v: string | null) => (v ? (v.length === 10 ? v.split('-').reverse().join('/') : fDia.format(new Date(v))) : '—');
export const hora = (v: string) => fHora.format(new Date(v)).replace(':', 'h').replace('h00', 'h');
export function quando(v: string | null) {
  if (!v) return 'data a definir';
  const d = isoDia(new Date(v));
  const nome = d === hoje() ? 'hoje' : d === maisDias(1) ? 'amanhã' : d === maisDias(-1) ? 'ontem' : fDia.format(new Date(v)).slice(0, d.slice(0, 4) === hoje().slice(0, 4) ? 5 : 10);
  return `${nome} às ${hora(v)}`;
}
export const extenso = (v: string | null) => (v ? `${fExtenso.format(new Date(v))}, ${hora(v)}` : 'Data a definir');
/** Dia e hora escolhidos na tela, gravados com o fuso do projeto. */
export const instante = (d: string, h: string) => `${d}T${h}:00-03:00`;
export const opcoesPrazo = () => [
  { rotulo: 'Hoje, 18h', valor: instante(hoje(), '18:00') }, { rotulo: 'Amanhã, 12h', valor: instante(maisDias(1), '12:00') },
  { rotulo: 'Amanhã, 18h', valor: instante(maisDias(1), '18:00') }, { rotulo: 'Daqui a 2 dias', valor: instante(maisDias(2), '18:00') },
].filter((o) => new Date(o.valor).getTime() > Date.now() + 30 * 60_000);
export const paraDataHora = (v: string | null) => {
  if (!v) return '';
  const d = new Date(v);
  return `${isoDia(d)}T${fHora.format(d)}`;
};
/** Do primeiro ao último mês: "janeiro a dezembro de 2027". */
export function periodo(meses: { ano: number; numero: number }[]) {
  const nome = (m: { numero: number }) => new Intl.DateTimeFormat('pt-BR', { month: 'long', timeZone: 'UTC' }).format(new Date(Date.UTC(2027, m.numero - 1, 15)));
  const [a, b] = [meses[0], meses[meses.length - 1]];
  return `${nome(a)}${a.ano === b.ano ? '' : ` de ${a.ano}`} a ${nome(b)} de ${b.ano}`;
}
export const CATEGORIA = { entradas: 'Entradas e lanches', principais: 'Pratos principais', acompanhamentos: 'Acompanhamentos', paes: 'Pães e massas', molhos: 'Caldos e molhos', doces: 'Doces e sobremesas', bebidas: 'Bebidas' } as const;
export const tempo = (m: number) => (m < 60 ? `${m} min` : `${Math.floor(m / 60)} h${m % 60 ? ` ${m % 60} min` : ''}`);
/** Texto escrito um item por linha, sem linhas vazias nem numeração digitada à mão. */
export const itens = (t: string | null) => (t ?? '').split('\n').map((x) => x.replace(/^\s*(?:\d+[.)]|[-•*])\s+/, '').trim()).filter(Boolean);
const chave = (t: string) => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
/** Procura uma palavra sem se importar com acento, maiúscula ou plural: "Farinha de banana" contém "Banana". */
export const contem = (texto: string, palavra: string) => !!palavra.trim() && chave(texto).includes(chave(palavra.trim()));
/** Endereço que só abre neste computador: o QR Code não funciona no celular. */
export const soNesteComputador = (url: string) => /^https?:\/\/(localhost|127\.|\[::1\])/.test(url);
export const CONDICAO = { foraPadrao: 'Fora do padrão', maduro: 'Maduro', excedente: 'Excedente' } as const;

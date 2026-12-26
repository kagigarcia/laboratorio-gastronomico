import { Check } from 'lucide-react';
import type { ReactNode } from 'react';
import { dia, kg } from './formato.ts';
import type { Marco } from './tipos.ts';

/** Hortifrúti desenhado do jeito que o mercado recusa: torto, com calombo, de duas pernas. */
const DESENHOS = {
  cenoura: <><path d="M44 27C37 18 29 16 24 5c11 0 19 6 24 13C48 10 52 4 59 0c2 10-1 19-6 27z" fill="#2f8f57" /><path d="M29 31c4-13 37-13 42 0 2 16-7 29-5 43 1 13-8 21-10 11-2-13-4-20-7-23-3 5-5 15-11 29-4 7-12 0-8-13 4-15-4-31-1-47z" fill="#ef7d22" /><path d="M34 40h11M58 48h10M33 55h9M60 66h6M35 70h6" stroke="#b9530b" strokeWidth="3" strokeLinecap="round" /></>,
  tomate: <><path d="M50 30c18-13 42 0 41 26-1 23-20 37-39 32C31 95 9 81 10 56 8 32 31 17 50 30z" fill="#e2432a" /><path d="M24 50c1-7 5-12 11-14" stroke="#fff" strokeOpacity=".55" strokeWidth="5" strokeLinecap="round" fill="none" /><path d="m50 33-15-3 9-6-7-12 13 8 3-14 6 14 14-5-7 12 10 5-16 2z" fill="#1f6b43" /></>,
  banana: <><path d="M20 16c1 34 22 58 60 57 10 0 13 10 4 14C45 101 4 70 9 20c0-8 11-11 11-4z" fill="#f9bf26" /><path d="M20 30c4 28 25 48 58 49" stroke="#c98a05" strokeWidth="3" strokeLinecap="round" fill="none" /><path d="M8 21 11 7l9 1 1 13zM80 73l12-1 2 11-10 4z" fill="#5a4215" /><path d="M31 63h.1M45 76h.1M25 47h.1" stroke="#7a5a1c" strokeWidth="6" strokeLinecap="round" /></>,
  abobora: <><path d="M46 30c-1-11-8-13-6-22l12-2c-1 9 7 13 6 24z" fill="#3c6b2c" /><path d="M50 32c21-13 46 3 43 31-3 25-27 33-43 25C33 97 8 87 7 61 6 35 30 19 50 32z" fill="#f08a1d" /><path d="M50 33c-11 13-12 41 0 54M50 33c13 14 13 41 0 54M29 32C15 45 16 74 29 86M72 32c14 14 13 41 0 54" stroke="#b85c06" strokeWidth="3.500" fill="none" strokeLinecap="round" /></>,
  berinjela: <><path d="M60 27c21 7 35 32 23 52-13 19-47 20-60 3-8-11 0-20 8-24-9 2-13-7-5-10 12-3 16-26 34-21z" fill="#5b2a68" /><path d="M73 45c6 8 7 18 3 25" stroke="#fff" strokeOpacity=".4" strokeWidth="5" strokeLinecap="round" fill="none" /><path d="M43 35c4-13 10-15 12-27l10 2c0 9 1 13 9 20-9 0-13 3-16 10-5-6-9-7-15-5z" fill="#2f8f57" /></>,
  batata: <><path d="M14 63C9 44 20 28 38 23c17-5 27 2 38 8 14 8 17 26 9 40-9 15-26 19-40 17-15-1-27-9-31-25z" fill="#c99a5b" /><path d="M31 44h.1M58 40h.1M42 66h.1M71 55h.1M59 75h.1" stroke="#8a6230" strokeWidth="6" strokeLinecap="round" /></>,
  pimentao: <><path d="M34 35c-14-4-22 10-18 27 3 21 17 32 28 24 6 8 18 6 22-3 15 2 23-19 17-37-3-15-18-18-27-11-7-7-16-5-22 0z" fill="#7fae2e" /><path d="M46 45c-5 13-5 26-2 39M63 45c5 12 6 25 3 37" stroke="#4f7615" strokeWidth="3.500" fill="none" strokeLinecap="round" /><path d="M46 38c3-11-6-15-2-27l11 1c-3 9 5 14 4 26z" fill="#2c5a2a" /></>,
  abacaxi: <><path d="M50 36C44 28 32 27 25 30c5-8 13-10 18-7C39 16 38 9 41 4c4 3 7 7 9 11 2-4 5-8 9-11 3 5 2 12-2 19 5-3 13-1 18 7-7-3-19-2-25 6z" fill="#2f8f57" /><path d="M50 33c17 0 25 14 25 32S66 96 50 96 25 83 25 65s8-32 25-32z" fill="#eda52a" /><path d="m31 45 36 45M27 62l26 33M44 35l30 37M69 45 33 90M73 62 47 95M56 35 26 72" stroke="#b86f12" strokeWidth="3" strokeLinecap="round" fill="none" /></>,
  folhas: <><path d="M51 92C31 92 10 80 13 62 3 53 12 39 21 39 18 25 33 19 41 25c5-13 22-12 26 0 12-3 21 8 16 18 11 6 11 20 2 25-1 17-17 25-34 24z" fill="#58a13c" /><path d="M51 92C50 71 51 51 55 34M51 74C42 64 33 59 24 58M52 60c9-7 16-10 23-11" stroke="#e4f3cf" strokeWidth="4" fill="none" strokeLinecap="round" /></>,
  mamao: <><path d="M55 9c17 4 19 24 25 40 8 22-6 43-28 43S15 73 23 50C29 32 34 5 55 9z" fill="#f2a33a" /><path d="M53 36c9 3 14 14 13 26-1 12-9 18-16 18s-15-9-13-22c1-11 8-24 16-22z" fill="#d9572b" /><path d="M50 50h.1M56 58h.1M47 62h.1M53 69h.1" stroke="#2c2318" strokeWidth="6" strokeLinecap="round" /><path d="m51 11 1-9 9 1-1 9z" fill="#3c6b2c" /></>,
  chuchu: <><path d="M49 15c14-4 18 11 25 25 11 21 5 48-18 51-9 1-7-5-12-5s-5 4-12 0C13 78 18 54 26 40c6-10 9-21 23-25z" fill="#a9cf5a" /><path d="M43 31c-7 11-13 23-12 37M57 32c7 12 11 23 9 38M50 30v44" stroke="#6f9730" strokeWidth="3.500" fill="none" strokeLinecap="round" /></>,
  caixote: <><path d="M30 44c-3-14 8-21 16-16 6-9 21-5 22 6 9 0 10 7 8 12z" fill="#58a13c" /><path d="M24 46c2-12 17-13 22-3 5-8 19-7 22 3z" fill="#e2432a" /><path d="M10 44h80l-5 45H15z" fill="#c99a5b" /><path d="M12 58h76M14 73h72" stroke="#8a6230" strokeWidth="4" /></>,
} satisfies Record<string, ReactNode>;

export type NomeDesenho = keyof typeof DESENHOS;

export const Horti = ({ tipo, className = '' }: { tipo: NomeDesenho; className?: string }) =>
  <svg viewBox="0 0 100 100" className={`horti ${className}`} aria-hidden="true">{DESENHOS[tipo]}</svg>;

const PALAVRAS: [RegExp, NomeDesenho][] = [
  [/^caixa com/, 'caixote'],
  [/cenoura/, 'cenoura'], [/tomate|caqui|maca|goiaba|beterraba|morango/, 'tomate'], [/banana/, 'banana'], [/abobora|moranga|laranja|tangerina|mexerica|manga/, 'abobora'],
  [/berinjela|uva|repolho roxo/, 'berinjela'], [/batata|inhame|aipim|mandioca|cara\b|taro/, 'batata'], [/pimentao|pepino|quiabo|abobrinha/, 'pimentao'],
  [/alface|couve|repolho|espinafre|folha|verdura|cheiro|rucula|brocolis/, 'folhas'], [/abacaxi/, 'abacaxi'], [/mamao|melao/, 'mamao'], [/chuchu|pera|limao|abacate|maxixe/, 'chuchu'],
];
/** Escolhe o desenho mais parecido com o alimento escrito pela pessoa. */
export function desenhoDe(alimento: string): NomeDesenho {
  const t = alimento.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  return PALAVRAS.find(([re]) => re.test(t))?.[1] ?? 'caixote';
}

const ORDEM: NomeDesenho[] = ['tomate', 'cenoura', 'folhas', 'banana', 'batata', 'berinjela', 'abobora', 'chuchu', 'mamao', 'pimentao'];

/** A meta em 100 desenhos: com a meta em 100 kg, cada um vale 1 kg. */
export function CemQuilos({ gramas, meta }: { gramas: number; meta: number }) {
  const cheios = Math.min(100, Math.floor(gramas / (meta * 10)));
  return (
    <div className="cem" role="img" aria-label={`${kg(gramas)} aproveitados, de ${meta}`}>
      {Array.from({ length: 100 }, (_, i) => <Horti key={i} tipo={ORDEM[(i * 7 + Math.floor(i / 10) * 3) % 10]} className={i < cheios ? 'cheio' : 'vazio'} />)}
    </div>
  );
}

/** Caminho até a meta de quilos. Cada ponto alcançado mostra o dia; o próximo mostra quanto falta. */
export function Marcos({ marcos, gramas, proposta }: { marcos: Marco[]; gramas: number; proposta: number }) {
  const proximo = marcos.find((m) => !m.em);
  const ultimo = marcos[marcos.length - 1];
  return (
    <div className="marcos"><ol>
      {marcos.map((m) => {
        const nome = m.kg === proposta ? 'Meta da proposta' : m === ultimo ? 'Meta da equipe' : null;
        return (
          <li key={m.kg} className={m.em ? 'feito' : m === proximo ? 'agora' : ''}>
            <i aria-hidden="true">{m.em && <Check />}</i>
            <div><strong>{m.kg.toLocaleString('pt-BR')} kg</strong>{nome && <span>{nome}</span>}{m.em ? <time dateTime={m.em}><span className="so-leitor">alcançado em </span>{dia(m.em)}</time> : m === proximo && <span>{gramas < m.kg * 1000 ? `faltam ${kg(m.kg * 1000 - gramas)}` : ''}</span>}</div>
          </li>
        );
      })}
    </ol></div>
  );
}

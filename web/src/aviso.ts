import { useRef } from 'react';
import { buscarSite, ErroApi, useSite } from './api.ts';
import { dia } from './formato.ts';
import type { Privacidade, Publico } from './tipos.ts';
import type { Form } from './ui.tsx';

/** "2027-01-15-2" é a segunda mudança daquele dia. */
export const versaoDoAviso = (v: string) => `${dia(v.slice(0, 10))}${v.length > 10 ? `, nº ${v.slice(11)}` : ''}`;

/**
 * Envia junto a versão do aviso que estava na tela, porque ela fica guardada com a autorização.
 * Se o aviso mudou nesse meio tempo, desmarca a autorização: a pessoa precisa ler de novo.
 */
export function useAvisoLido<T extends { consentimento: boolean }>(f: Form<T>) {
  const { data } = useSite();
  const lida = useRef<string>(undefined);
  lida.current ??= data?.privacidade.versao;
  return async <R>(enviar: (versaoAviso?: string) => Promise<R>): Promise<R> => {
    try { return await enviar(lida.current); } catch (e) {
      if (e instanceof ErroApi && e.status === 409 && e.campo === 'consentimento') {
        f.definir((x) => ({ ...x, consentimento: false }));
        lida.current = (await buscarSite().catch(() => null))?.privacidade.versao;
      }
      throw e;
    }
  };
}

/** Partes do aviso de privacidade. As chaves são as de Projeto.Publicos, no servidor. */
export const PUBLICOS: [Publico, string][] = [['doador', 'Quem doa'], ['oficina', 'Quem faz oficina'], ['menor', 'Menores de 18'], ['receita', 'Quem envia receita'], ['estudante', 'Estudantes'], ['instituicao', 'Instituições'], ['quem-faz', 'Quem faz'], ['equipe', 'Equipe']];

/** Nestas partes a escola precisa dizer até quando guarda depois do fim do projeto. Nas outras, o aviso já tem uma regra. */
export const PRECISA_PRAZO: readonly Publico[] = ['doador', 'oficina', 'estudante', 'instituicao'];

/** A resposta geral pode ficar em branco quando cada parte tem a sua. */
export const leiEmCadaParte = (p: Privacidade) => PUBLICOS.every(([k]) => p.usos[k]?.baseLegal);

/** O que a escola ainda precisa preencher para o aviso ficar completo. */
export function faltaNoAviso(p: Privacidade): string[] {
  const semPrazo = PUBLICOS.filter(([k]) => PRECISA_PRAZO.includes(k) && !p.usos[k]?.guarda).map(([, t]) => t.toLowerCase());
  return [!p.contato && 'contato do projeto', !p.responsavel && 'quem responde pelos dados', !p.baseLegal && !leiEmCadaParte(p) && 'por que a lei permite', !p.prazoDias && 'prazo dos contatos das oficinas',
    semPrazo.length > 0 && `até quando guardar depois do fim do projeto (${semPrazo.join(', ')})`].filter((x) => x !== false);
}

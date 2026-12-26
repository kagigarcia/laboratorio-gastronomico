import type { Autonomia } from './tipos.ts';

/** Escala hedônica de nove pontos (Peryam e Pilgrim, 1957). A nota é a posição na lista, de 1 a 9. */
export const ESCALA = ['Desgostei extremamente', 'Desgostei muito', 'Desgostei moderadamente', 'Desgostei ligeiramente', 'Não gostei nem desgostei', 'Gostei ligeiramente', 'Gostei moderadamente', 'Gostei muito', 'Gostei extremamente'] as const;
export const ASPECTOS = [['aparencia', 'Aparência'], ['aroma', 'Cheiro'], ['sabor', 'Sabor'], ['textura', 'Textura'], ['geral', 'No geral']] as const;
export const PONTOS = [
  ['rendimento', 'Rendimento', 'Pesar, limpar e calcular quanto do alimento foi aproveitado.'],
  ['boasPraticas', 'Boas práticas', 'Higienizar, separar o que está ruim e guardar na temperatura certa.'],
  ['registro', 'Registro', 'Preencher a ficha para outra pessoa conseguir repetir a receita.'],
] as const;
export const AUTONOMIA: Record<Autonomia, string> = { sozinho: 'Faço sem ajuda', comAjuda: 'Faço com ajuda', aindaNao: 'Ainda não sei fazer' };
export const enderecoProva = (codigo: string) => `${location.origin}/provar/${codigo}`;
export const enderecoAutoavaliacao = (codigo: string) => `${location.origin}/autoavaliacao/${codigo}`;

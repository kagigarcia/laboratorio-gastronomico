import { useSite } from './api.ts';
import type { Inscricao } from './tipos.ts';
import { ErroCampo, Escolha, Marcar, Texto, type Form } from './ui.tsx';

/** Dados de quem participa de oficina. São os mesmos no site, na chamada e na correção. */
export interface DadosPessoa { nome: string; menor: 'sim' | 'nao' | ''; contato: string; responsavel: string; contatoResponsavel: string; idadeConfirmada: number; consentimento: boolean }
export const pessoaVazia: DadosPessoa = { nome: '', menor: '', contato: '', responsavel: '', contatoResponsavel: '', idadeConfirmada: 0, consentimento: false };
export const pessoaDe = (i: Inscricao): DadosPessoa => ({ nome: i.nome, menor: i.menor === null ? '' : i.menor ? 'sim' : 'nao', contato: i.contato ?? '', responsavel: i.responsavel ?? '', contatoResponsavel: i.contatoResponsavel ?? '', idadeConfirmada: 0, consentimento: true });
export const paraEnviar = (v: DadosPessoa) => ({ ...v, menor: v.menor === '' ? null : v.menor === 'sim' });

/** A escola só aceita adultos nas oficinas, e esta pessoa é menor: não há mais nada a pedir. */
export function useSoAdultos(f: Form<DadosPessoa>) {
  return (useSite().data?.privacidade.idadeMinima ?? 0) >= 18 && f.v.menor === 'sim';
}

/** Pergunta a idade antes do contato: para menor de 18 anos, quem recebe os recados é o responsável. */
export function CamposPessoa({ f, peloSite, semResponsavel, nova }: { f: Form<DadosPessoa>; peloSite?: boolean; semResponsavel?: boolean; nova?: boolean }) {
  const menor = f.v.menor === 'sim';
  const idade = useSite().data?.privacidade.idadeMinima;
  const soAdultos = useSoAdultos(f) && nova;
  return <>
    <Texto f={f} nome="nome" rotulo="Nome completo" autoComplete={peloSite ? 'name' : 'off'} />
    <Escolha f={f} nome="menor" rotulo={peloSite ? 'Quantos anos você tem?' : 'Idade'} classe="dois-cartoes" opcoes={[{ valor: 'nao', titulo: '18 anos ou mais' }, { valor: 'sim', titulo: 'Menos de 18' }]} />
    {soAdultos && f.erro?.campo !== 'menor' && <p className="faixa amarelo" role="status">As oficinas são para quem tem 18 anos ou mais.</p>}
    {nova && menor && !soAdultos && (idade ? <Marcar f={f} nome="idadeConfirmada" numero={idade}>{peloSite ? 'Tenho' : 'A pessoa tem'} {idade} anos ou mais.</Marcar> : <ErroCampo f={f} nome="idadeConfirmada" />)}
    {menor && !soAdultos && <><Texto f={f} nome="responsavel" rotulo="Nome do responsável" dica={peloSite ? 'Mãe, pai ou quem responde por você.' : semResponsavel ? 'Foi apagado junto com os contatos da oficina.' : 'Mãe, pai ou quem responde pela pessoa.'} opcional={semResponsavel} autoComplete="off" /><Texto f={f} nome="contatoResponsavel" rotulo="Telefone ou e-mail do responsável" opcional={semResponsavel} autoComplete="off" /></>}
    {f.v.menor && !soAdultos && <Texto f={f} nome="contato" rotulo={menor && peloSite ? 'Seu telefone ou e-mail' : 'Telefone com DDD ou e-mail'} opcional={menor || !peloSite} autoComplete="off" />}
  </>;
}

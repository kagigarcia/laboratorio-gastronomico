import { ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { consultas, pedir, useSite } from './api.ts';
import { avisar, Confirmar, Enviar, Janela, Texto, useForm } from './ui.tsx';

/** Conta como terminou a ida à página do governo. */
export function AvisoOficial({ nome }: { nome: string }) {
  const como = useSearchParams()[0].get('oficial');
  const [tom, texto] = ({
    ligado: ['verde', `Pronto. Na próxima vez, use o botão “Entrar com ${nome}”.`],
    'sem-ligacao': ['amarelo', `Esta conta ainda não está ligada a um acesso. Entre com e-mail e senha uma vez e ligue o ${nome} em Ajustes.`],
    'outra-conta': ['tomate', `Esta conta do ${nome} já está ligada ao acesso de outra pessoa.`],
    cancelado: ['amarelo', 'Você cancelou a entrada. Nada mudou.'],
    fora: ['amarelo', `O ${nome} não respondeu. Entre com e-mail e senha.`],
    falhou: ['tomate', 'Não deu certo. Tente de novo.'],
  } as Record<string, [string, string]>)[como ?? ''] ?? [];
  return texto ? <p className={`faixa ${tom}`} role="status">{texto}</p> : null;
}

/** Pede a senha antes: quem achar o computador aberto não liga a própria conta ao acesso de outra pessoa. */
function Ligar({ nome, aoFechar }: { nome: string; aoFechar: () => void }) {
  const f = useForm({ senha: '' });
  return <Janela titulo={`Ligar o ${nome}`} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const { passe } = await pedir<{ passe: string }>('POST', '/api/oficial/ligar', f.v); location.href = `/api/oficial/ligar?passe=${encodeURIComponent(passe)}`; })}>
    <p>Confirme sua senha daqui. Depois você vai para a página do governo e volta sozinho.</p><Texto f={f} nome="senha" rotulo="Sua senha neste sistema" type="password" autoComplete="current-password" /><Enviar f={f}>Continuar</Enviar></form></Janela>;
}

/** Liga ou desliga a conta do governo do próprio acesso. Só aparece quando o login oficial está configurado. */
export function ContaOficial() {
  const { data: s } = useSite();
  const [desligar, setDesligar] = useState(false);
  const [ligar, setLigar] = useState(false);
  if (!s?.loginOficial || !s.usuario) return null;
  const nome = s.loginOficial;
  return <section className="cartao pilha"><h2>{nome}</h2><AvisoOficial nome={nome} />
    <p>{s.usuario.contaLigada ? `Sua conta está ligada. Você entra sem digitar a senha daqui.` : `Ligue sua conta uma vez para entrar sem digitar a senha daqui.`} Não guardamos seu CPF.</p>
    <div>{s.usuario.contaLigada ? <button className="botao claro" onClick={() => setDesligar(true)}>Desligar conta</button> : <button className="botao claro" onClick={() => setLigar(true)}><ShieldCheck aria-hidden="true" /> Ligar minha conta</button>}</div>
    {ligar && <Ligar nome={nome} aoFechar={() => setLigar(false)} />}
    {desligar && <Confirmar titulo={`Desligar o ${nome}?`} texto={<p>Você volta a entrar só com e-mail e senha.</p>} botao="Desligar" aoFechar={() => setDesligar(false)} acao={async () => { await pedir('DELETE', '/api/oficial'); await consultas.invalidateQueries({ queryKey: ['site'] }); avisar('Conta desligada.'); }} />}</section>;
}

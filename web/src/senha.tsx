import { useNavigate } from 'react-router';
import { consultas, pedir, sair } from './api.ts';
import { Horti } from './desenhos.tsx';
import type { Perfil, Sessao, Site } from './tipos.ts';
import { avisar, Enviar, Texto, useForm } from './ui.tsx';

export const regraDaSenha = (perfil: Perfil) => `Pelo menos ${perfil === 'coordenacao' ? 15 : 10} caracteres. Três ou quatro palavras que não combinam entre si funcionam bem.`;

function Campos({ u, provisoria }: { u: Sessao; provisoria?: boolean }) {
  const f = useForm({ atual: '', nova: '' });
  return <form className="pilha" onSubmit={f.enviar(async () => {
    const nova = await pedir<Sessao>('PUT', '/api/sessao/senha', f.v);
    f.definir(() => ({ atual: '', nova: '' }));
    consultas.setQueryData<Site>(['site'], (s) => s && { ...s, usuario: nova });
    avisar(u.contaLigada && !nova.contaLigada ? 'Senha trocada. Ligue de novo a sua conta do governo.' : provisoria ? 'Senha criada. Pode usar o sistema.' : 'Senha trocada. Nos outros aparelhos, entre de novo.');
  })}>
    <div className={provisoria ? 'pilha' : 'dois'}><Texto f={f} nome="atual" rotulo={provisoria ? 'Senha provisória' : 'Senha atual'} type="password" autoComplete="current-password" dica={provisoria ? 'A mesma que você acabou de usar para entrar.' : undefined} />
      <Texto f={f} nome="nova" rotulo="Senha nova" type="password" autoComplete="new-password" dica={regraDaSenha(u.perfil)} /></div>
    <div><Enviar f={f}>{provisoria ? 'Salvar e continuar' : 'Trocar senha'}</Enviar></div></form>;
}

export const TrocarSenha = ({ u }: { u: Sessao }) => <section className="cartao pilha"><h2>Trocar minha senha</h2><Campos u={u} /></section>;

/** Quem entrou com senha provisória só passa daqui depois de escolher a própria. */
export function EscolherSenha({ u }: { u: Sessao }) {
  const ir = useNavigate();
  return <div className="porta"><Horti tipo="pimentao" className="g" />
    <div className="cartao pilha"><h1>Escolha sua senha</h1><p>Olá, {u.nome.split(' ')[0]}. A senha que você recebeu é provisória, e outra pessoa a viu. Crie uma que só você saiba.</p>
      <Campos u={u} provisoria /><button type="button" className="elo" onClick={() => void sair().then(() => ir('/'))}>Sair</button></div></div>;
}

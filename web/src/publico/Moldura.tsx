import { AArrowUp, Accessibility, BookOpen, HandHeart, House, LogIn, Package, Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { useSite } from '../api.ts';
import { Horti } from '../desenhos.tsx';
import { Instalar } from '../instalar.tsx';
import { Marcas, useQuemFaz } from './Projeto.tsx';

const MENU = [['/', 'Início', House], ['/doar', 'Doar', HandHeart], ['/receber', 'Receber', Package], ['/aprender', 'Aprender', BookOpen], ['/quem-faz', 'Quem faz', Users]] as const;

export const Marca = ({ para = '/' }: { para?: string }) => <Link to={para} className="marca"><Horti tipo="cenoura" /> Rede Solidária</Link>;

/** Letra maior em todo o sistema. Só grava algo no aparelho de quem toca no botão, e apaga quando volta ao normal. */
export function LetraMaior() {
  const [maior, setMaior] = useState(() => localStorage.getItem('letra') === 'maior');
  useEffect(() => { document.documentElement.classList.toggle('letra-maior', maior); }, [maior]);
  const trocar = () => { if (maior) localStorage.removeItem('letra'); else localStorage.setItem('letra', 'maior'); setMaior(!maior); };
  return <button type="button" className="letra" aria-pressed={maior} onClick={trocar}><AArrowUp aria-hidden="true" /><span>{maior ? 'Letra normal' : 'Letra maior'}</span></button>;
}

export function Publico() {
  const { data } = useSite();
  const quemFaz = useQuemFaz();
  const { pathname } = useLocation();
  const u = data?.usuario;
  return (
    <div className={`publico ${pathname === '/' ? 'capa' : ''}`}>
      <a href="#conteudo" className="pular">Pular para o conteúdo</a>
      <header className="topo">
        <Marca />
        <nav aria-label="Principal" className="menu">{MENU.map(([para, nome, Icone]) => <NavLink key={para} to={para} end><Icone aria-hidden="true" /><span>{nome}</span></NavLink>)}</nav>
        <div className="topo-fim"><LetraMaior />{u ? <Link className="botao tinta menor" to={u.perfil === 'receptor' ? '/receber' : '/equipe'}>{u.perfil === 'receptor' ? 'Meus lotes' : 'Área da equipe'}</Link> : <Link className="botao tinta menor" to="/entrar"><LogIn aria-hidden="true" /> Entrar</Link>}</div>
      </header>
      <main id="conteudo"><Outlet /></main>
      <footer className="pe">
        <Marca />
        <p><strong>CEET Vasco Coutinho, SECTI, Fapes e Governo do Estado do Espírito Santo.</strong><br />{data && `${data.projeto.programa}. `}Projeto educativo e gratuito: nenhum alimento é vendido.</p>
        {quemFaz.data && pathname !== '/quem-faz' && <Marcas ids={quemFaz.data.marcas} />}
        <div className="linha"><Link to="/quem-faz">Quem faz</Link><Link to="/privacidade">Aviso de privacidade</Link><Link to="/acessibilidade"><Accessibility aria-hidden="true" /> Acessibilidade</Link><Instalar /></div>
      </footer>
    </div>
  );
}

import { AArrowUp, BookOpen, HandHeart, House, LogIn, Package } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { useSite } from '../api.ts';
import { Horti } from '../desenhos.tsx';

const MENU = [['/', 'Início', House], ['/doar', 'Doar', HandHeart], ['/receber', 'Receber', Package], ['/aprender', 'Aprender', BookOpen]] as const;

export const Marca = ({ para = '/' }: { para?: string }) => <Link to={para} className="marca"><Horti tipo="cenoura" /> Rede Solidária</Link>;

/** Letra maior em todo o sistema, lembrada neste aparelho. */
export function LetraMaior() {
  const [maior, setMaior] = useState(() => localStorage.getItem('letra') === 'maior');
  useEffect(() => { document.documentElement.classList.toggle('letra-maior', maior); localStorage.setItem('letra', maior ? 'maior' : 'normal'); }, [maior]);
  return <button type="button" className="letra" aria-pressed={maior} onClick={() => setMaior(!maior)}><AArrowUp aria-hidden="true" /><span>{maior ? 'Letra normal' : 'Letra maior'}</span></button>;
}

export function Publico() {
  const { data } = useSite();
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
        <p>{data?.projeto.instituicao}. {data?.projeto.programa}. Projeto educativo e gratuito: nenhum alimento é vendido.</p>
        <p><Link to="/privacidade">Aviso de privacidade</Link></p>
      </footer>
    </div>
  );
}

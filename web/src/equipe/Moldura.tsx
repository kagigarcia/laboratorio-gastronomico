import { CookingPot, LogOut, Settings, ShoppingBasket, Sun, Target, Users } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Link, Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { sair, trocarCaderno, useCaderno, useSite } from '../api.ts';
import { LetraMaior, Marca } from '../publico/Moldura.tsx';
import { EscolherSenha } from '../senha.tsx';
import { Esperar } from '../ui.tsx';

const AREAS = [
  { para: '/equipe', nome: 'Hoje', Icone: Sun, abas: [] },
  { para: '/equipe/ofertas', nome: 'Alimentos', Icone: ShoppingBasket, abas: [['/equipe/ofertas', 'Ofertas'], ['/equipe/lotes', 'Lotes'], ['/equipe/parceiros', 'Parceiros']] },
  { para: '/equipe/ensaios', nome: 'Cozinha', Icone: CookingPot, abas: [['/equipe/ensaios', 'Ensaios'], ['/equipe/prototipos', 'Protótipos'], ['/equipe/sabor', 'Sabor'], ['/equipe/receitas', 'Receitas'], ['/equipe/livro', 'Livro'], ['/equipe/roteiro', 'Roteiro']] },
  { para: '/equipe/formacao', nome: 'Pessoas', Icone: Users, abas: [['/equipe/formacao', 'Oficinas'], ['/equipe/estudantes', 'Estudantes'], ['/equipe/autoavaliacao', 'Autoavaliação']] },
  { para: '/equipe/indicadores', nome: 'Projeto', Icone: Target, abas: [['/equipe/indicadores', 'Indicadores'], ['/equipe/cronograma', 'Cronograma'], ['/equipe/relatorios', 'Relatórios'], ['/equipe/custos', 'Custos'], ['/equipe/riscos', 'Riscos'], ['/equipe/pendencias', 'Pendências'], ['/equipe/fichas', 'Fichas']] },
] as const;
const dentro = (caminho: string, para: string) => caminho === para || (para !== '/equipe' && caminho.startsWith(`${para}/`));

/** As abas da área. No celular elas rolam, e a aba aberta fica sempre à vista. */
function Abas({ area, pathname }: { area: (typeof AREAS)[number]; pathname: string }) {
  const nav = useRef<HTMLElement>(null);
  useEffect(() => {
    const [n, a] = [nav.current, nav.current?.querySelector<HTMLElement>('[aria-current]')];
    if (n && a) n.scrollLeft = a.offsetLeft - (n.clientWidth - a.offsetWidth) / 2;
  }, [pathname]);
  return <nav ref={nav} className="abas" aria-label={area.nome}>{area.abas.map(([p, n]) => <Link key={p} to={p} aria-current={dentro(pathname, p) ? 'page' : undefined}>{n}</Link>)}</nav>;
}

export const useCoordenacao = () => useSite().data?.usuario?.perfil === 'coordenacao';

export function Equipe() {
  const site = useSite();
  const { pathname, search } = useLocation();
  const ir = useNavigate();
  const caderno = useCaderno();
  return (
    <Esperar q={site}>{(s) => {
      if (!s.usuario) return <Navigate to="/entrar" replace state={{ de: pathname }} />;
      if (s.usuario.perfil === 'receptor') return <Navigate to={`/receber${search}`} replace />;
      if (s.usuario.senhaProvisoria) return <main id="conteudo"><EscolherSenha u={s.usuario} /></main>;
      const area = AREAS.find((a) => dentro(pathname, a.para) || a.abas.some(([p]) => dentro(pathname, p))) ?? (pathname === '/equipe/relatorio-final' ? AREAS[4] : undefined);
      return (
        <div className={`equipe caderno-${caderno}`}>
          <a href="#conteudo" className="pular">Pular para o conteúdo</a>
          <aside>
            <Marca para="/equipe" />
            <nav aria-label="Áreas">{AREAS.map((a) => <Link key={a.para} to={a.para} aria-current={a === area ? 'page' : undefined}><a.Icone aria-hidden="true" /><span>{a.nome}</span></Link>)}</nav>
            <div className="conta">
              <p>{s.usuario.nome}</p>
              <NavLink to="/equipe/ajustes"><Settings aria-hidden="true" /> <span>Ajustes</span></NavLink>
              <button onClick={() => void sair().then(() => ir('/'))}><LogOut aria-hidden="true" /> <span>Sair</span></button>
            </div>
          </aside>
          <div className="mesa">
            <div className="caderno">
              <div role="group" aria-label="Caderno em uso">
                <button aria-pressed={caderno === 'teste'} onClick={() => trocarCaderno('teste')}>Caderno de teste</button>
                <button aria-pressed={caderno === 'oficial'} onClick={() => trocarCaderno('oficial')}>Caderno oficial</button>
              </div>
              <p>{caderno === 'teste' ? 'Pode treinar à vontade: nada daqui entra nos números do projeto.' : s.modo === 'real' ? 'O que você registrar aqui conta para o projeto.' : 'Conta para o projeto. Doações reais ainda não começaram.'}</p>
              <LetraMaior />
              <Link to="/equipe/ajustes" className="so-celular" aria-label="Ajustes"><Settings /></Link>
            </div>
            {area && area.abas.length > 0 && <Abas area={area} pathname={pathname} />}
            <main id="conteudo" key={caderno}><Outlet /></main>
          </div>
        </div>
      );
    }}</Esperar>
  );
}

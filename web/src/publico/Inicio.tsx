import { ArrowRight, CalendarDays, Search } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { useSite } from '../api.ts';
import { CemQuilos, Horti } from '../desenhos.tsx';
import { dia, extenso, kg, plural } from '../formato.ts';
import { Esperar } from '../ui.tsx';

const PASSOS = [
  ['cenoura', 'Você oferece', 'Conta o que tem e até quando dá para retirar. Leva uns dois minutos.'],
  ['batata', 'A gente pesa', 'A equipe do curso recebe e pesa na balança.'],
  ['tomate', 'Cinco perguntas', 'Origem, firmeza, conservação, higiene e transporte. Estragado não passa.'],
  ['folhas', 'Vira comida', 'Vai para uma instituição com responsável técnico ou para a cozinha do curso.'],
] as const;

export function Inicio() {
  const site = useSite();
  const ir = useNavigate();
  const [codigo, setCodigo] = useState('');
  return (
    <>
      <section className="heroi">
        <div>
          <h1>Cenoura torta também alimenta.</h1>
          <p>Tem fruta ou hortaliça boa que o mercado recusa? O laboratório de gastronomia do CEET Vasco Coutinho confere a segurança e dá destino. De graça.</p>
          <div className="acoes"><Link className="botao grande" to="/doar">Quero doar <ArrowRight aria-hidden="true" /></Link><Link className="botao grande vazado" to="/receber">Sou instituição</Link></div>
        </div>
        <div className="feira" aria-hidden="true"><Horti tipo="cenoura" className="g" /><Horti tipo="tomate" /><Horti tipo="berinjela" /><Horti tipo="banana" /></div>
      </section>
      <Esperar q={site}>{(s) => (
        <>
          <section className="bloco meta">
            <div>
              <h2>{s.painel ? <><b>{kg(s.painel.massaG)}</b> salvos de {s.projeto.metaKg}</> : <>A meta: {s.projeto.metaKg} quilos</>}</h2>
              <p>{s.painel ? 'Cada desenho colorido é um quilo que chegou a uma instituição ou virou aula.' : 'Cada desenho é um quilo. Eles ganham cor quando o alimento chega a uma instituição ou vira aula. A contagem aparece aqui na primeira publicação do projeto.'}</p>
              {s.painel && <ul className="totais">
                <li>{plural(s.painel.operacoes, 'triagem feita', 'triagens feitas')}</li><li>{plural(s.painel.oficinas, 'oficina', 'oficinas')} com {plural(s.painel.pessoas, 'pessoa', 'pessoas')}</li>
                <li>{plural(s.painel.rodadas, 'ensaio', 'ensaios')} na cozinha</li><li className="suave">Atualizado em {dia(s.painel.publicadaEm)}</li></ul>}
            </div>
            <CemQuilos gramas={s.painel?.massaG ?? 0} />
          </section>
          <section className="bloco como">
            <h2>Da feira ao prato</h2>
            <ol>{PASSOS.map(([d, t, x]) => <li key={t}><Horti tipo={d} /><h3>{t}</h3><p>{x}</p></li>)}</ol>
          </section>
          <section className="bloco dupla">
            <form className="rastrear" onSubmit={(e) => { e.preventDefault(); if (codigo.trim()) void ir(`/acompanhar/${encodeURIComponent(codigo.trim().toUpperCase())}`); }}>
              <h2>Já doou? Veja onde foi parar</h2>
              <label htmlFor="codigo">Código da doação</label>
              <div><input id="codigo" value={codigo} onChange={(e) => setCodigo(e.target.value)} autoComplete="off" autoCapitalize="characters" spellCheck={false} /><button className="botao"><Search aria-hidden="true" /> Procurar</button></div>
            </form>
            <div className="agenda">
              <h2>Oficinas gratuitas</h2>
              {s.oficinas.length === 0 ? <p>Nenhuma oficina marcada por enquanto.</p> : <ul>{s.oficinas.slice(0, 3).map((o) => <li key={o.id}><CalendarDays aria-hidden="true" /><div><h3>{o.titulo}</h3><p>{extenso(o.data)}</p></div></li>)}</ul>}
              <Link to="/aprender" className="elo">Ver oficinas e receitas <ArrowRight aria-hidden="true" /></Link>
            </div>
          </section>
        </>
      )}</Esperar>
    </>
  );
}

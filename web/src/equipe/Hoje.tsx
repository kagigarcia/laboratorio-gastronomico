import { ArrowRight, CalendarCheck, Flag, ListChecks, ShieldCheck } from 'lucide-react';
import { Link } from 'react-router';
import { useEquipe, useSite } from '../api.ts';
import { desenhoDe, Horti, Marcos } from '../desenhos.tsx';
import { extenso, kg, plural } from '../formato.ts';
import type { Massa, Painel, Tarefa } from '../tipos.ts';
import { Esperar, Vazio } from '../ui.tsx';

function saudacao() {
  const h = Number(new Intl.DateTimeFormat('pt-BR', { timeZone: 'America/Sao_Paulo', hour: '2-digit', hourCycle: 'h23' }).format(new Date()));
  return h < 12 ? 'Bom dia' : h < 18 ? 'Boa tarde' : 'Boa noite';
}

export function Hoje() {
  const q = useEquipe<Painel>('/painel');
  const { data: s } = useSite();
  return (
    <Esperar q={q}>{(p) => {
      const agora = p.tarefas.filter((t) => t.urgente);
      const depois = p.tarefas.filter((t) => !t.urgente);
      return (
        <div className="hoje">
          <header><p className="suave">{extenso(new Date().toISOString()).split(',').slice(0, 2).join(',')}</p><h1>{saudacao()}, {s?.usuario?.nome.split(' ')[0]}.</h1>
            <p className="abre">{p.tarefas.length === 0 ? 'Tudo em dia por aqui.' : agora.length ? `${plural(agora.length, 'coisa precisa', 'coisas precisam')} de você agora.` : 'Nada urgente. Veja o que vem por aí.'}</p></header>
          <div className="tarefas">
            {p.tarefas.length === 0 && <Vazio titulo="Nenhuma tarefa pendente" figura={<Horti tipo="abobora" className="g" />}><p>Quando alguém oferecer um alimento, ele aparece aqui.</p></Vazio>}
            {agora.length > 0 && <section><h2>Agora</h2><Lista itens={agora} /></section>}
            {depois.length > 0 && <section><h2>Depois</h2><Lista itens={depois} /></section>}
          </div>
          <aside className="lateral">
            <section className="cartao pilha"><h2>Rumo aos {s?.projeto.alvos.massa} kg</h2><BarraMeta m={p.massa} />{s && <Marcos marcos={p.marcos} gramas={p.massa.totalG} proposta={s.projeto.metaKg} />}<Link className="elo" to="/equipe/lotes">Ver livro de lotes <ArrowRight aria-hidden="true" /></Link></section>
            {s && <section className="cartao pilha"><h2>{p.mesAtual < 1 ? 'O projeto ainda não começou' : p.mesAtual > 12 ? 'Projeto concluído' : `Mês ${p.mesAtual} de 12`}</h2>
              <ol className="meses" aria-hidden="true">{s.projeto.meses.map((m, i) => <li key={m.id} className={i + 1 < p.mesAtual ? 'foi' : i + 1 === p.mesAtual ? 'e' : ''}>{m.rotulo[0]}</li>)}</ol>
              <p>{plural(p.entregas.filter((e) => e.situacao === 'concluida').length, 'entrega concluída', 'entregas concluídas')} de {p.entregas.length}.</p><Link className="elo" to="/equipe/cronograma">Ver cronograma <ArrowRight aria-hidden="true" /></Link></section>}
          </aside>
        </div>
      );
    }}</Esperar>
  );
}

const Lista = ({ itens }: { itens: Tarefa[] }) => (
  <ul className="lista">{itens.map((t) => <li key={t.link + t.titulo}>
    {t.tipo === 'entrega' ? <span className="figura"><Flag /></span> : t.tipo === 'oficina' ? <span className="figura"><CalendarCheck /></span> : t.tipo === 'privacidade' ? <span className="figura"><ShieldCheck /></span> : t.tipo === 'pendencia' ? <span className="figura"><ListChecks /></span> : <Horti tipo={desenhoDe(t.titulo)} />}
    <div><strong>{t.titulo}</strong><span>{t.detalhe}</span></div><Link className={`botao menor ${t.urgente ? '' : 'claro'}`} to={t.link}>{t.botao}</Link></li>)}</ul>
);

/** Quanto falta para a meta de quilos, separado por destino. */
export function BarraMeta({ m }: { m: Massa }) {
  const alvo = useSite().data?.projeto.alvos.massa ?? 100;
  const meta = Math.max(alvo * 1000, m.totalG);
  return (
    <div className="barra-meta">
      <p className="numero"><strong>{kg(m.totalG)}</strong></p>
      <div className="pilha-barra" role="img" aria-label={`${kg(m.doadoG)} doados e ${kg(m.pedagogicoG)} usados na cozinha, de ${alvo} kg`}>
        {m.doadoG > 0 && <span className="s1" title={`Doado: ${kg(m.doadoG)}`} style={{ width: `${(m.doadoG / meta) * 100}%` }} />}
        {m.pedagogicoG > 0 && <span className="s2" title={`Cozinha: ${kg(m.pedagogicoG)}`} style={{ width: `${(m.pedagogicoG / meta) * 100}%` }} />}
      </div>
      <ul className="legenda"><li><i className="s1" /> Doado: {kg(m.doadoG)}</li><li><i className="s2" /> Cozinha: {kg(m.pedagogicoG)}</li></ul>
    </div>
  );
}

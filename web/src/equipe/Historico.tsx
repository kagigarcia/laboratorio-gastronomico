import { ChevronLeft, ChevronRight, Download, ShieldCheck, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { enderecoEquipe, equipe, useEquipe } from '../api.ts';
import { dia, hoje, hora, numero, plural } from '../formato.ts';
import type { Auditoria, Conferencia, Usuario } from '../tipos.ts';
import { avisar, Esperar, Vazio, Voltar } from '../ui.tsx';
import { useCoordenacao } from './Moldura.tsx';

const LIMPO = { busca: '', quem: '', de: '', ate: '' };

/** Tudo o que foi feito no sistema. Só leitura: ninguém altera nem apaga. */
export function Historico() {
  const coord = useCoordenacao();
  return coord ? <Conteudo /> : <Vazio titulo="Só a coordenação vê o histórico" />;
}

function Conteudo() {
  const [f, setF] = useState(LIMPO);
  const [pagina, setPagina] = useState(1);
  const filtro = new URLSearchParams(Object.entries(f).filter(([, v]) => v));
  const q = useEquipe<{ itens: Auditoria[]; total: number; pagina: number; paginas: number }>(`/auditoria?${new URLSearchParams([...filtro, ['pagina', String(pagina)]])}`);
  const pessoas = useEquipe<Usuario[]>('/usuarios');
  const mudar = (nome: keyof typeof LIMPO, valor: string) => { setF((x) => ({ ...x, [nome]: valor })); setPagina(1); };
  return <div className="pilha larga"><Voltar para="/equipe/ajustes">Ajustes</Voltar>
    <header className="linha entre"><div><h1>Histórico de ações</h1><p className="abre">Quem fez, quando e o que mudou. Ninguém altera nem apaga, nem a coordenação.</p></div><a className="botao claro" href={enderecoEquipe(`/auditoria/planilha?${filtro}`)} download><Download aria-hidden="true" /> Baixar planilha</a></header>
    <Conferir />
    <form className="filtros" role="search" onSubmit={(e) => e.preventDefault()}>
      <label>Procurar<input type="search" value={f.busca} placeholder="LT-003, peso, entrada" onChange={(e) => mudar('busca', e.target.value)} /></label>
      <label>Quem<select value={f.quem} onChange={(e) => mudar('quem', e.target.value)}><option value="">Todos</option><option value="0">Pelo site, sem acesso</option>{pessoas.data?.map((p) => <option key={p.id} value={p.id}>{p.nome}</option>)}</select></label>
      <label>De<input type="date" max={hoje()} value={f.de} onChange={(e) => mudar('de', e.target.value)} /></label>
      <label>Até<input type="date" max={hoje()} value={f.ate} onChange={(e) => mudar('ate', e.target.value)} /></label>
      {[...filtro].length > 0 && <button type="button" className="elo" onClick={() => { setF(LIMPO); setPagina(1); }}>Limpar</button>}</form>
    <Esperar q={q}>{(r) => r.total === 0 ? <Vazio titulo="Nada encontrado" /> : <section className="pilha"><p className="suave" role="status">{plural(r.total, 'registro', 'registros')}</p>
      <ul className="lista historico">{r.itens.map((a) => <li key={a.numero}><div><strong>{a.quem ?? (a.acao.startsWith('gerou senha') ? 'No servidor' : a.acao.startsWith('entrada') || a.acao.startsWith('configuração') ? 'Sem identificação' : 'Pelo site')}: {a.acao}{a.alvo && `, ${a.alvo}`}</strong>{a.detalhe && <span>{a.detalhe}</span>}</div>
        <p>{dia(a.quando)}, {hora(a.quando)}<small>nº {a.numero}{a.caderno && `, caderno ${a.caderno === 'teste' ? 'de teste' : 'oficial'}`}, {a.selo ?? 'sem selo'}</small></p></li>)}</ul>
      {r.paginas > 1 && <nav className="linha" aria-label="Páginas do histórico"><button className="botao claro menor" disabled={r.pagina <= 1} onClick={() => setPagina(r.pagina - 1)}><ChevronLeft aria-hidden="true" /> Mais novas</button><span>{r.pagina} de {r.paginas}</span><button className="botao claro menor" disabled={r.pagina >= r.paginas} onClick={() => setPagina(r.pagina + 1)}>Mais antigas <ChevronRight aria-hidden="true" /></button></nav>}</section>}</Esperar></div>;
}

function Conferir() {
  const [r, setR] = useState<Conferencia | null>(null);
  const [vez, setVez] = useState(false);
  const conferir = async () => { setVez(true); try { setR(await equipe<Conferencia>('GET', '/auditoria/conferencia')); } catch (e) { avisar((e as Error).message); } finally { setVez(false); } };
  return <section className="cartao pilha"><div className="linha entre"><div><h2>O histórico está inteiro?</h2><p className="dica">Cada registro leva um selo ligado ao anterior. Se alguém mexer direto no banco, a conta deixa de fechar.</p></div><button className="botao" disabled={vez} onClick={() => void conferir()}><ShieldCheck aria-hidden="true" /> {vez ? 'Conferindo' : 'Conferir agora'}</button></div>
    {r && (r.integro ? <p className="faixa verde" role="status"><strong>Está inteiro.</strong> {numero(r.registros)} registros conferidos{r.semSelo > 0 && `, ${r.semSelo} deles de antes de existir o selo`}. Último: nº {r.ultimo?.numero}, selo {r.ultimo?.selo}.</p>
      : <p className="faixa tomate" role="alert"><TriangleAlert aria-hidden="true" /> <strong>Algo foi alterado ou apagado fora do sistema</strong>, a partir do registro nº {r.problema}. Guarde uma cópia do banco como está e compare com a última cópia de segurança.</p>)}</section>;
}

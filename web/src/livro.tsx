import { useEffect, type ReactNode } from 'react';
import { desenhoDe, Horti, type NomeDesenho } from './desenhos.tsx';
import { CATEGORIA, gramas, itens, plural, tempo } from './formato.ts';
import { CodigoQr } from './qrcode.tsx';
import type { Categoria, FichaLivro, LivroReceitas, Projeto, ReceitaPublica } from './tipos.ts';

/** Cartilha da Anvisa sobre boas práticas (RDC nº 216/2004). */
export const HIGIENE: [string, string][] = [
  ['Escolha', 'Retire folhas, partes e unidades estragadas.'],
  ['Lave', 'Passe em água corrente. Folhas, uma a uma; frutas e legumes, um a um.'],
  ['Deixe de molho', '10 minutos em água clorada a 200 ppm. Use produto próprio para alimentos e siga o rótulo.'],
  ['Enxágue', 'Passe de novo em água corrente. Só então corte, descasque ou sirva.'],
];

const FONTES = [
  'BRASIL. Agência Nacional de Vigilância Sanitária. Resolução RDC nº 216, de 15 de setembro de 2004. Regulamento técnico de boas práticas para serviços de alimentação.',
  'BRASIL. Agência Nacional de Vigilância Sanitária. Cartilha sobre boas práticas para serviços de alimentação.',
  'BRASIL. Lei nº 15.224, de 2025. Combate à perda e ao desperdício de alimentos.',
];
const DESENHO: Record<Categoria, NomeDesenho> = { entradas: 'folhas', principais: 'banana', acompanhamentos: 'cenoura', paes: 'abobora', molhos: 'tomate', doces: 'mamao', bebidas: 'abacaxi' };

const Abertura = ({ n, titulo, texto, tipo, tom }: { n: number; titulo: string; texto?: string; tipo: NomeDesenho; tom: string }) =>
  <section className={`abertura ${tom}`} id={`parte-${n}`}><p>Parte {n}</p><h2>{titulo}</h2>{texto && <p>{texto}</p>}<Horti tipo={tipo} /></section>;

function Prato({ n, titulo, figura, dados, ingredientes, passos, children }: { n: number; titulo: string; figura: ReactNode; dados: (string | number | false | null)[]; ingredientes: string[]; passos: string[]; children: ReactNode }) {
  return (
    <article className="prato" id={`receita-${n}`}>
      <header><div><p className="num-receita">Receita {n}</p><h3>{titulo}</h3><p className="suave">{dados.filter(Boolean).join(' · ')}</p></div>{figura}</header>
      <div className="corpo"><aside><h4>Ingredientes</h4><ul>{ingredientes.map((x, i) => <li key={i}>{x}</li>)}</ul></aside>
        <div><h4>Modo de preparo</h4><ol>{passos.map((x, i) => <li key={i}>{x}</li>)}</ol></div></div>
      <dl>{children}</dl>
    </article>
  );
}
const Nota = ({ t, children }: { t: string; children: ReactNode }) => children ? <div><dt>{t}</dt><dd>{children}</dd></div> : null;

/** O livro inteiro. Na tela é uma leitura contínua; impresso, cada parte abre uma página A5. */
export function Livro({ l, projeto, foto }: { l: LivroReceitas; projeto: Projeto; foto: (id: number) => string }) {
  // O tamanho A5 precisa valer desde a primeira folha; por isso a regra entra na página enquanto o livro está aberto.
  useEffect(() => {
    const folha = [...document.styleSheets].find((s) => s.href?.startsWith(location.origin) || s.ownerNode instanceof HTMLStyleElement);
    if (!folha) return;
    const regra = folha.cssRules[folha.insertRule('@page { size: 148mm 210mm; margin: 14mm 0 17mm; }', folha.cssRules.length)];
    return () => { const i = [...folha.cssRules].indexOf(regra); if (i >= 0) folha.deleteRule(i); };
  }, []);
  const figura = (id: number | null, nome: string) => id ? <img src={foto(id)} alt="" /> : <Horti tipo={desenhoDe(nome)} />;
  const grupos = (Object.keys(CATEGORIA) as Categoria[]).map((c) => ({ c, receitas: l.receitas.filter((r) => r.categoria === c) })).filter((g) => g.receitas.length > 0);
  // Numeração única, na ordem em que as receitas aparecem.
  const numero = new Map<ReceitaPublica | FichaLivro, number>([...grupos.flatMap((g) => g.receitas), ...l.fichas].map((x, i) => [x, i + 1]));
  const partes = ['Antes de começar', ...grupos.map((g) => CATEGORIA[g.c]), ...(l.fichas.length ? ['Do laboratório'] : []), ...(l.licoes.length ? ['O que não deu certo'] : []), ...(l.dicas.length ? ['Dicas para não perder nada'] : []), 'Guardar com segurança'];
  const parte = (nome: string) => partes.indexOf(nome) + 1;
  const TONS = ['verde', 'tomate', 'banana', 'beterraba'];
  const tom = (n: number) => TONS[(n - 1) % TONS.length];
  const site = location.origin;
  return (
    <div className="livro">
      <section className="capa-livro"><p>{projeto.instituicao}</p><h1>{l.titulo}</h1><p>{plural(numero.size, 'receita', 'receitas')}{l.dicas.length > 0 && ` e ${plural(l.dicas.length, 'dica', 'dicas')}`} para aproveitar por inteiro</p>
        <div aria-hidden="true"><Horti tipo="berinjela" /><Horti tipo="cenoura" /><Horti tipo="tomate" /><Horti tipo="folhas" /><Horti tipo="banana" /></div></section>
      <section className="pagina-livro creditos"><p><strong>{l.titulo}</strong></p><p>{projeto.nome}</p><p>{projeto.instituicao}<br />{projeto.programa}</p><p><strong>Equipe</strong><br />{projeto.equipe.map((e) => <span key={e}>{e}<br /></span>)}</p>
        <p>Livro gratuito e educativo. Venda proibida.</p>{l.licenca && <p><strong>Licença <a href={l.licenca.link}>{l.licenca.nome}</a></strong><br />{l.licenca.texto}</p>}<p>Edição de {l.ano}</p>{l.simulado && <p className="faixa amarelo">Edição de teste, com receitas de exemplo.</p>}</section>
      <section className="pagina-livro"><h2>Para começar a conversa</h2>{itens(l.apresentacao).map((p, i) => <p key={i} className={i === 0 ? 'primeira' : ''}>{p}</p>)}</section>
      <nav className="pagina-livro sumario" aria-label="Sumário"><h2>O que tem aqui</h2>
        {partes.map((p, i) => { const g = grupos.find((x) => CATEGORIA[x.c] === p); const l2 = g ? g.receitas.map((r) => [numero.get(r), r.titulo] as const) : p === 'Do laboratório' ? l.fichas.map((x) => [numero.get(x), x.nome] as const) : []; return <div key={p}><h3><a href={`#parte-${i + 1}`}>{p}</a></h3>{l2.length > 0 && <ul>{l2.map(([n, t]) => <li key={n}><a href={`#receita-${n}`}><span>{t}</span><b>{n}</b></a></li>)}</ul>}</div>; })}
        <p className="suave">O número é o da receita, escrito no alto de cada uma.</p></nav>

      <Abertura n={1} titulo="Antes de começar" texto="Feio não é estragado. Veja o que olhar e como limpar." tipo="cenoura" tom={tom(1)} />
      <section className="pagina-livro"><h2>Pode aproveitar?</h2><p>Se uma resposta for “não”, o alimento não vai para o prato.</p><ol className="perguntas">{projeto.criterios.map((c) => <li key={c.id}><h3>{c.pergunta}</h3><p>{c.nome}</p></li>)}</ol></section>
      <section className="pagina-livro"><h2>Como higienizar</h2><p>Vale para tudo o que vai ser comido cru ou com casca.</p><ol className="perguntas">{HIGIENE.map(([t, x]) => <li key={t}><h3>{t}</h3><p>{x}</p></li>)}</ol></section>

      {grupos.map(({ c, receitas }) => <div key={c}><Abertura n={parte(CATEGORIA[c])} titulo={CATEGORIA[c]} tipo={DESENHO[c]} tom={tom(parte(CATEGORIA[c]))} />
        {receitas.map((r) => <Prato key={r.id} n={numero.get(r)!} titulo={r.titulo} figura={figura(r.fotoId, `${r.titulo} ${r.alimento ?? ''}`)} dados={[r.porcoes && plural(r.porcoes, 'porção', 'porções'), r.minutos && tempo(r.minutos), r.autor && `Receita de ${r.autor}`]} ingredientes={itens(r.ingredientes)} passos={itens(r.preparo)}>
          <Nota t="Aproveita">{r.aproveita}</Nota><Nota t="Alergênicos">{r.alergenicos}</Nota><Nota t="Como guardar">{r.guardar}</Nota></Prato>)}</div>)}

      {l.fichas.length > 0 && <><Abertura n={parte('Do laboratório')} titulo="Do laboratório" texto="Receitas ensaiadas e medidas na cozinha do curso." tipo="berinjela" tom={tom(parte('Do laboratório'))} />
        {l.fichas.map((x) => <Prato key={x.id} n={numero.get(x)!} titulo={x.nome} figura={figura(x.fotoId, x.nome)} dados={[projeto.familias[x.familia].nome, x.porcoes && plural(x.porcoes, 'porção', 'porções'), x.pesoFinalG && `rende ${gramas(x.pesoFinalG)}`]} ingredientes={x.ingredientes.map((i) => `${gramas(i.liquidoG)} de ${i.nome.toLowerCase()}, já limpo`)} passos={itens(x.modoPreparo)}>
          {x.uso === 'educativo' && <Nota t="Atenção">Receita educativa, ainda sem validação técnica para servir ao público.</Nota>}
          <Nota t="Pontos de controle">{x.pontosControle}</Nota><Nota t="Alergênicos">{x.alergenicos}</Nota><Nota t="Como guardar">{x.armazenamento}</Nota><Nota t="Limitações">{x.limitacoes}</Nota></Prato>)}</>}

      {l.licoes.length > 0 && <><Abertura n={parte('O que não deu certo')} titulo="O que não deu certo" texto="Errar no laboratório também ensina. Estes preparos ficaram pelo caminho, e aqui está o motivo." tipo="chuchu" tom={tom(parte('O que não deu certo'))} />
        <section className="pagina-livro licoes">{l.licoes.map((x) => <article key={x.id}><h3>{x.nome}</h3><p className="suave">{projeto.familias[x.familia].nome}</p>{itens(x.licao).map((p, i) => <p key={i}>{p}</p>)}{x.ajustes && <p><strong>Na próxima vez:</strong> {x.ajustes}</p>}</article>)}</section></>}

      {l.dicas.length > 0 && <><Abertura n={parte('Dicas para não perder nada')} titulo="Dicas para não perder nada" tipo="folhas" tom={tom(parte('Dicas para não perder nada'))} />
        <section className="pagina-livro dicas">{l.dicas.map((d) => <article key={d.id}><Horti tipo={desenhoDe(`${d.titulo} ${d.alimento ?? ''}`)} /><div><h3>{d.titulo}</h3>{itens(d.preparo).map((p, i) => <p key={i}>{p}</p>)}{d.autor && <p className="suave">Dica de {d.autor}</p>}</div></article>)}</section></>}

      <Abertura n={partes.length} titulo="Guardar com segurança" texto="Cada preparo tem um cuidado. Na dúvida, não sirva." tipo="abobora" tom={tom(partes.length)} />
      <section className="pagina-livro familias">{Object.values(projeto.familias).map((x) => <article key={x.nome}><h3>{x.nome}</h3><p><strong>Cuidado:</strong> {x.controle}</p><p><strong>Não sirva se houver:</strong> {x.naoServir}</p></article>)}</section>
      <section className="pagina-livro"><h2>De onde veio a informação</h2><ul className="topicos">{[...FONTES, ...itens(l.referencias)].map((x, i) => <li key={i}>{x}</li>)}</ul></section>
      {l.agradecimentos && <section className="pagina-livro"><h2>Obrigado</h2>{itens(l.agradecimentos).map((p, i) => <p key={i}>{p}</p>)}</section>}
      <section className="contracapa"><h2>Cenoura torta também alimenta.</h2><p>Aponte a câmera e veja este livro, as oficinas e como doar.</p><CodigoQr url={`${site}/livro`} titulo="Livro de receitas" /><p className="endereco">{site}/livro</p></section>
    </div>
  );
}

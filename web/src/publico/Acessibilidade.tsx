import { Accessibility } from 'lucide-react';
import { Link } from 'react-router';
import { useSite } from '../api.ts';

/** O que já dá para usar e o que ainda falta, sem prometer além do que foi conferido. */
export function Acessibilidade() {
  const { data: s } = useSite();
  return (
    <article className="estreita pilha texto">
      <h1><Accessibility aria-hidden="true" /> Acessibilidade</h1>
      <p className="abre">Todo mundo deve conseguir usar este site. É também o que pede a Lei Brasileira de Inclusão (Lei nº 13.146/2015, art. 63).</p>
      <h2>O que já funciona</h2>
      <ul className="topicos">
        <li>O botão com a letra A, no topo, aumenta o texto de todas as páginas.</li>
        <li>Dá para usar só com o teclado, com um atalho para pular o menu.</li>
        <li>Cada campo tem nome, e o erro aparece escrito ao lado dele.</li>
        <li>A cor nunca é a única forma de dar um recado.</li>
        <li>Quem não usa celular ou internet pode preencher as fichas em papel com a equipe.</li>
      </ul>
      <h2>O que ainda falta</h2>
      <ul className="topicos">
        <li>Teste com pessoas que usam leitor de tela e outros recursos.</li>
        <li>Conteúdo em Libras.</li>
        <li>Uma avaliação completa, feita por especialista.</li>
      </ul>
      <h2>Encontrou uma barreira?</h2>
      <p>{s?.privacidade.contato ? <>Conte para nós: <strong>{s.privacidade.contato}</strong>.</> : 'O contato do projeto será publicado aqui antes do início da operação real.'} Diga em qual página foi e o que você tentou fazer. Enquanto isso, a equipe pode preencher com você.</p>
      <Link className="botao claro" to="/">Voltar ao início</Link>
    </article>
  );
}

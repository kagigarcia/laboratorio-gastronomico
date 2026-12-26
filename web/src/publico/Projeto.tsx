import { useQuery } from '@tanstack/react-query';
import { ArrowRight, ExternalLink, MapPin, Phone } from 'lucide-react';
import { Link } from 'react-router';
import { pedir, useSite } from '../api.ts';
import { Horti, type NomeDesenho } from '../desenhos.tsx';
import { periodo } from '../formato.ts';
import type { PapelIntegrante, QuemFaz } from '../tipos.ts';
import { Esperar } from '../ui.tsx';

export const useQuemFaz = () => useQuery({ queryKey: ['quem-faz'], queryFn: () => pedir<QuemFaz>('GET', '/api/quem-faz'), staleTime: 60_000 });

export const PAPEL: Record<PapelIntegrante, [um: string, grupo: string]> = {
  coordenacao: ['Coordenação', 'Coordenação'], docente: ['Docente', 'Docentes responsáveis'], estagiario: ['Estagiário ou bolsista', 'Estagiários e bolsistas'],
  estudante: ['Estudante', 'Estudantes'], apoio: ['Apoio', 'Quem apoia'],
};
const DESENHO: Record<PapelIntegrante, NomeDesenho> = { coordenacao: 'abobora', docente: 'berinjela', estagiario: 'cenoura', estudante: 'tomate', apoio: 'folhas' };

const FRENTES: [NomeDesenho, string, string][] = [
  ['berinjela', 'Laboratório', 'Estudantes testam receitas com o que o mercado recusa. As melhores viram produtos com ficha técnica.'],
  ['cenoura', 'Rede Solidária', 'Quem tem alimento bom oferece pelo site. A equipe pesa, confere e comprova o destino. Ninguém paga nada.'],
  ['banana', 'Oficinas e cultura', 'Oficinas gratuitas, um livro de receitas aberto e um roteiro educativo sobre a comida capixaba.'],
];

/** Textos conferidos nos sites oficiais em 25/12/2026. Sem nome de autoridade: eles mudam, as instituições ficam. */
const INSTITUICOES: { sigla: string; nome: string; texto: string; site: string }[] = [
  { sigla: 'CEET Vasco Coutinho', nome: 'Centro Estadual de Educação Técnica Vasco Coutinho', texto: 'A escola onde o projeto acontece. Fica em Vila Velha, abriu em 2005 e oferece cursos técnicos gratuitos, entre eles o de Gastronomia.', site: 'https://vascocoutinho.ceet.secti.es.gov.br/' },
  { sigla: 'SECTI', nome: 'Secretaria da Ciência, Tecnologia, Inovação e Educação Profissional', texto: 'A secretaria estadual que cuida de ciência, tecnologia, inovação e educação profissional. Os CEETs fazem parte dela.', site: 'https://secti.es.gov.br/' },
  { sigla: 'Fapes', nome: 'Fundação de Amparo à Pesquisa e Inovação do Espírito Santo', texto: 'Apoia pesquisa, inovação e extensão no Estado. Participa do programa e recebe os relatórios do projeto.', site: 'https://fapes.es.gov.br/' },
  { sigla: 'Governo do Espírito Santo', nome: 'Governo do Estado do Espírito Santo', texto: 'A escola, a secretaria e a fundação são do Estado. Por isso o projeto é público, gratuito e presta contas.', site: 'https://www.es.gov.br/' },
];

export function Marcas({ ids }: { ids: number[] }) {
  if (ids.length === 0) return null;
  return <div className="marcas" role="img" aria-label="Marcas das instituições: CEET Vasco Coutinho, SECTI, Fapes e Governo do Estado do Espírito Santo">{ids.map((id) => <img key={id} src={`/api/quem-faz/fotos/${id}`} alt="" loading="lazy" />)}</div>;
}

export function QuemFazPagina() {
  const { data: s } = useSite();
  const q = useQuemFaz();
  return (
    <div className="pagina pilha larga">
      <header><h1>Quem faz</h1><p className="abre">Um projeto de escola técnica pública: docentes e estudantes de Gastronomia dando destino seguro ao que o mercado recusa.</p></header>

      <section className="pilha"><h2>O projeto</h2>
        <p>{s?.projeto.nome}. {s && `Vai de ${periodo(s.projeto.meses)}`}, com a meta de aproveitar {s?.projeto.alvos.massa} quilos de frutas e hortaliças e receber {s?.projeto.alvos.pessoas} pessoas nas oficinas.</p>
        <ul className="frentes">{FRENTES.map(([d, t, x]) => <li key={t}><Horti tipo={d} /><div><h3>{t}</h3><p>{x}</p></div></li>)}</ul>
        <p className="suave">Contribui para os Objetivos de Desenvolvimento Sustentável 8 (trabalho decente) e 12 (consumo e produção responsáveis).</p>
      </section>

      <section className="pilha"><h2>As pessoas</h2>
        <Esperar q={q}>{(x) => <>{(Object.keys(PAPEL) as PapelIntegrante[]).map((p) => ({ p, l: x.integrantes.filter((i) => i.papel === p) })).filter((g) => g.l.length > 0).map(({ p, l }) => (
          <div key={p} className="pilha curta"><h3>{PAPEL[p][1]}</h3>
            <ul className="pessoas">{l.map((i) => <li key={i.nome} className="cartao">{i.fotoId ? <img src={`/api/quem-faz/fotos/${i.fotoId}`} alt="" loading="lazy" /> : <span className="retrato"><Horti tipo={DESENHO[p]} /></span>}
              <div><strong>{i.nome}</strong>{i.funcao && <span>{i.funcao}</span>}{i.sobre && <p>{i.sobre}</p>}{i.link && <a href={i.link} target="_blank" rel="noreferrer">Currículo<span className="so-leitor"> de {i.nome}</span></a>}</div></li>)}</ul></div>))}</>}</Esperar>
      </section>

      <section className="pilha"><h2>As instituições</h2>
        <p>O projeto faz parte do Programa Centro Técnico Criativo (CTC) 2026/2027, no Eixo 2, Desenvolvimento com Sustentabilidade.</p>
        <div className="instituicoes">{INSTITUICOES.map((i) => <article key={i.sigla}><h3>{i.sigla}</h3><p className="suave">{i.nome}</p><p>{i.texto}</p><a href={i.site} target="_blank" rel="noreferrer" className="com-icone">Site oficial<span className="so-leitor">: {i.sigla}</span> <ExternalLink aria-hidden="true" /></a></article>)}</div>
        {q.data && <Marcas ids={q.data.marcas} />}
      </section>

      <section className="cartao pilha"><h2>Onde fica</h2>
        <p className="com-icone"><MapPin aria-hidden="true" /> Avenida Luciano das Neves, sem número, Centro, Vila Velha, ES. CEP 29100-200</p>
        <p className="com-icone"><Phone aria-hidden="true" /> <span>Escola: <a href="tel:+552732299309">(27) 3229-9309</a></span></p>
        <p>Novidades da escola no Instagram: <a href="https://www.instagram.com/ceetvasco/" target="_blank" rel="noreferrer">@ceetvasco</a></p>
      </section>
      <Link to="/doar" className="convite"><Horti tipo="cenoura" /><span><strong>Quer participar?</strong><small>Ofereça um alimento ou veja as oficinas gratuitas em Aprender.</small></span><ArrowRight aria-hidden="true" /></Link>
    </div>
  );
}

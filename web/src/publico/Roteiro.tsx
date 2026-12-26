import { useQuery } from '@tanstack/react-query';
import { MapPin, Printer } from 'lucide-react';
import { Link } from 'react-router';
import { pedir, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { contem } from '../formato.ts';
import { BotaoQr } from '../qrcode.tsx';
import type { ParadaPublica, Site } from '../tipos.ts';
import { Esperar, Selo, Vazio } from '../ui.tsx';

/** Roteiro gastronômico-cultural: uma estrada, uma parada para cada ingrediente. */
export function RoteiroPagina() {
  const q = useQuery({ queryKey: ['roteiro'], queryFn: () => pedir<ParadaPublica[]>('GET', '/api/roteiro'), staleTime: 60_000 });
  const { data: s } = useSite();
  return (
    <div className="pagina pilha larga">
      <header className="linha entre"><div><h1>Roteiro capixaba</h1><p className="abre">Uma viagem pelos ingredientes da nossa terra: de onde vêm, como entram na panela e o que o laboratório faz com eles.</p></div>
        {!!q.data?.length && <div className="linha nao-imprimir"><BotaoQr url={`${location.origin}/roteiro`} titulo="Roteiro capixaba">QR Code</BotaoQr><button className="botao claro menor" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir</button></div>}</header>
      <Esperar q={q}>{(l) => l.length === 0
        ? <Vazio titulo="O roteiro ainda está sendo escrito" figura={<Horti tipo="banana" className="g" />}><p>As paradas aparecem aqui quando a equipe terminar de conferir as fontes.</p><Link className="botao" to="/aprender">Ver receitas</Link></Vazio>
        : <Estrada paradas={l} s={s} foto={(id) => `/api/roteiro/fotos/${id}`} />}</Esperar>
      <p className="faixa">Este roteiro é material de estudo. Não vendemos passeio nem marcamos visita às propriedades.</p>
    </div>
  );
}

export function Estrada({ paradas, s, foto }: { paradas: ParadaPublica[]; s?: Site; foto: (id: number) => string }) {
  return (
    <ol className="estrada">{paradas.map((p, i) => {
      const receitas = s?.receitas.filter((r) => r.tipo === 'receita' && contem(`${r.titulo} ${r.alimento ?? ''}`, p.ingrediente)) ?? [];
      const fichas = s?.fichas.filter((f) => contem(f.nome, p.ingrediente)) ?? [];
      return (
        <li key={p.id}>
          <span className="placa" aria-hidden="true"><b>{i + 1}</b></span>
          <figure>{p.fotoId ? <><img src={foto(p.fotoId)} alt={`${p.ingrediente}, ${p.regiao}`} loading="lazy" /><figcaption>Foto: {p.creditoFoto}</figcaption></> : <Horti tipo={desenhoDe(p.ingrediente)} />}</figure>
          <article>
            <h2><span className="so-leitor">Parada {i + 1}: </span>{p.ingrediente}</h2>
            <p className="com-icone lugar"><MapPin aria-hidden="true" /> {p.regiao}</p>
            <h3>De onde vem</h3><p>{p.ondeProduz}</p>
            <h3>Na panela</h3><p>{p.naCozinha}</p>
            <h3>No laboratório {s && <Selo tom="verde">{s.projeto.familias[p.familia].nome}</Selo>}</h3><p>{p.tecnica}</p>
            <h3>A história</h3><p>{p.cultura}</p>
            {receitas.length + fichas.length > 0 && <div className="fichas-elo nao-imprimir"><span>Receitas daqui:</span>{receitas.map((r) => <Link key={`r${r.id}`} to={`/aprender?receita=${r.id}`}>{r.titulo}</Link>)}{fichas.map((f) => <Link key={f.id} to={`/aprender?ficha=${f.id}`}>{f.nome}</Link>)}</div>}
            <details open className="fontes"><summary>Fontes</summary><ul>{p.fontes.map((f) => <li key={f.nome}>{f.link ? <a href={f.link} target="_blank" rel="noreferrer">{f.nome}</a> : f.nome}</li>)}</ul></details>
          </article>
        </li>
      );
    })}</ol>
  );
}

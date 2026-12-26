import { ArrowDown, ArrowUp, Plus } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { consultas, equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import type { Criado, Familia, Parada } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Esperar, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';

/** Paradas do roteiro capixaba. O texto vale para o site inteiro, sem separar caderno de teste e oficial. */
export function RoteiroEquipe() {
  const q = useEquipe<Parada[]>('/roteiro');
  const modelo = useAcao(() => equipe('POST', '/roteiro/modelo'));
  const ordenar = useAcao((ids: number[]) => equipe('PUT', '/roteiro/ordem', { ids }));
  const mover = (l: Parada[], de: number, para: number) => { const ids = l.map((p) => p.id); ids.splice(para, 0, ...ids.splice(de, 1)); ordenar.mutate(ids); };
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Roteiro capixaba</h1><p className="abre">Cada parada é um ingrediente: de onde vem, como entra na cozinha e a história em volta dele.</p></div>
      <div className="linha"><Link className="botao claro" to="/roteiro">Ver no site</Link><Link className="botao" to="/equipe/roteiro/nova"><Plus aria-hidden="true" /> Nova parada</Link></div></header>
      {(ordenar.error ?? modelo.error) && <p className="faixa tomate" role="alert">{(ordenar.error ?? modelo.error)!.message}</p>}
      <Esperar q={q}>{(l) => l.length === 0
        ? <Vazio titulo="Nenhuma parada ainda" figura={<Horti tipo="banana" className="g" />}><p>Há cinco paradas escritas para você começar: banana, inhame, tomate, chuchu e mamão. Elas já trazem as fontes e entram como rascunho, para a equipe revisar.</p>
          <button className="botao" disabled={modelo.isPending} onClick={() => modelo.mutate(undefined, { onSuccess: () => avisar('Paradas criadas. Agora revise cada uma.') })}>Usar as cinco paradas</button></Vazio>
        : <ul className="lista">{l.map((p, i) => <li key={p.id}><Horti tipo={desenhoDe(p.conteudo.ingrediente)} /><div><Link to={`/equipe/roteiro/${p.id}`}><strong>{i + 1}. {p.conteudo.ingrediente}</strong></Link><span>{p.pendencia ?? p.conteudo.regiao}</span></div>
          <Selo tom={p.publicada ? 'verde' : p.pendencia ? 'amarelo' : 'cinza'}>{p.publicada ? 'No site' : p.pendencia ? 'Falta conferir' : 'Rascunho'}</Selo>
          <span className="mover"><button className="fechar" disabled={i === 0 || ordenar.isPending} onClick={() => mover(l, i, i - 1)} aria-label={`Subir ${p.conteudo.ingrediente}`}><ArrowUp /></button><button className="fechar" disabled={i === l.length - 1 || ordenar.isPending} onClick={() => mover(l, i, i + 1)} aria-label={`Descer ${p.conteudo.ingrediente}`}><ArrowDown /></button></span>
          <Link className="botao claro menor" to={`/equipe/roteiro/${p.id}`} aria-label={`Editar ${p.conteudo.ingrediente}`}>Editar</Link></li>)}</ul>}</Esperar></div>
  );
}

export function ParadaPagina() {
  const { id } = useParams();
  const q = useEquipe<Parada[]>('/roteiro');
  return <Esperar q={q}>{(l) => {
    const p = id === 'nova' ? null : l.find((x) => String(x.id) === id);
    return p === undefined ? <Vazio titulo="Parada não encontrada"><Link className="botao" to="/equipe/roteiro">Ver roteiro</Link></Vazio> : <Editar key={id} p={p} />;
  }}</Esperar>;
}

function Editar({ p }: { p: Parada | null }) {
  const c = p?.conteudo;
  const ir = useNavigate();
  const coord = useCoordenacao();
  const { data: s } = useSite();
  const [excluir, setExcluir] = useState(false);
  const f = useForm({
    ingrediente: c?.ingrediente ?? '', regiao: c?.regiao ?? '', ondeProduz: c?.ondeProduz ?? '', naCozinha: c?.naCozinha ?? '', familia: (c?.familia ?? '') as Familia | '', tecnica: c?.tecnica ?? '',
    cultura: c?.cultura ?? '', fontes: p?.fontes ?? '', creditoFoto: p?.creditoFoto ?? '', pendencia: p?.pendencia ?? '', publicar: p?.publicada ?? false,
  });
  const salvar = useAcao(() => equipe<Criado>(p ? 'PUT' : 'POST', `/roteiro${p ? `/${p.id}` : ''}`, { ...f.v, familia: f.v.familia || null }));
  return (
    <div className="pilha larga"><Voltar para="/equipe/roteiro">Roteiro</Voltar>
      <header><h1>{c?.ingrediente ?? 'Nova parada'}</h1><p className="abre">Escreva como quem conta para uma visita. Frases curtas funcionam melhor.</p></header>
      {p?.pendencia && <p className="faixa amarelo"><strong>Falta conferir:</strong> {p.pendencia}</p>}
      <form className="pilha larga formulario" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync(); avisar(f.v.publicar ? 'Parada publicada no site.' : 'Rascunho salvo.'); await ir(p ? '/equipe/roteiro' : `/equipe/roteiro/${x.id}`, { replace: !p }); })}>
        <section className="cartao pilha"><div className="dois"><Texto f={f} nome="ingrediente" rotulo="Ingrediente" maxLength={60} /><Texto f={f} nome="regiao" rotulo="Lugar" placeholder="Santa Maria de Jetibá, na serra" /></div>
          <Texto f={f} nome="ondeProduz" rotulo="De onde vem" area linhas={3} dica="Onde se planta no Estado e quanto se colhe, com o ano do dado." /><Texto f={f} nome="naCozinha" rotulo="Na panela" area linhas={2} dica="Como ele aparece na cozinha daqui." /></section>
        <section className="cartao pilha"><Seletor f={f} nome="familia" rotulo="Técnica do projeto" vazio="Escolha" opcoes={Object.entries(s?.projeto.familias ?? {}).map(([k, x]) => [k, x.nome])} /><Texto f={f} nome="tecnica" rotulo="No laboratório" area linhas={3} dica="O que a cozinha do curso faz com o que o mercado recusa." /></section>
        <section className="cartao pilha"><Texto f={f} nome="cultura" rotulo="A história" area linhas={4} dica="Festa, ofício, prato ou lembrança ligada ao ingrediente. Saber de família ou de comunidade só entra com autorização escrita e crédito." />
          <Texto f={f} nome="fontes" rotulo="Fontes" area linhas={4} dica="Uma por linha, assim: Prefeitura de Vitória | https://endereço" opcional={!f.v.publicar} /></section>
        <section className="cartao pilha">{p ? <Anexos soImagem tipo="parada" alvo={p.id} titulo="Foto" dica="Só com autorização de quem fotografou e de quem aparece. Vale a última enviada." /> : <p className="dica">Depois de salvar, você pode pôr uma foto.</p>}
          <Texto f={f} nome="creditoFoto" rotulo="Crédito da foto" opcional dica="Quem fez a foto. Sem o crédito, ela não aparece no site." />
          <Texto f={f} nome="pendencia" rotulo="O que falta conferir" area linhas={2} opcional dica="Anotação só da equipe. Enquanto houver algo aqui, a parada não vai para o site." />
          <Marcar f={f} nome="publicar">Mostrar no site</Marcar></section>
        <div className="salvar"><Enviar f={f} classe="grande">{f.v.publicar ? 'Salvar e publicar' : 'Salvar rascunho'}</Enviar>{p && coord && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir parada</button>}</div>
      </form>
      {excluir && p && <Confirmar perigo titulo={`Excluir a parada “${p.conteudo.ingrediente}”?`} texto={<p>O texto e as fotos serão apagados e não poderão ser recuperados.</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await equipe('DELETE', `/roteiro/${p.id}`); avisar('Parada excluída.'); await consultas.invalidateQueries({ refetchType: 'none' }); await ir('/equipe/roteiro'); }} />}
    </div>
  );
}

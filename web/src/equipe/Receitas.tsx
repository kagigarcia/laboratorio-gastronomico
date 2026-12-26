import { Plus, Printer } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { consultas, enderecoEquipe, equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { versaoDoAviso } from '../aviso.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CATEGORIA, dia, lerG, paraCampo, plural } from '../formato.ts';
import { Livro } from '../livro.tsx';
import { BotaoQr } from '../qrcode.tsx';
import type { Categoria, Criado, Licenca, LivroReceitas, Receita } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';

const SITUACAO: Record<Receita['situacao'], [string, Tom]> = { enviada: ['Revisar', 'amarelo'], rascunho: ['Rascunho', 'cinza'], publicada: ['Publicada', 'verde'] };

export function Receitas() {
  const q = useEquipe<Receita[]>('/receitas');
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Receitas e dicas</h1><p className="abre">O que for publicado aparece em Aprender e entra no livro. Quem visita o site também pode enviar.</p></div><div className="linha"><Link className="botao claro" to="/equipe/fichas/receita"><Printer aria-hidden="true" /> Ficha em papel</Link><Link className="botao" to="/equipe/receitas/nova"><Plus aria-hidden="true" /> Nova</Link></div></header>
      <Esperar q={q}>{(l) => l.length === 0 ? <Vazio titulo="Nenhuma receita ainda" figura={<Horti tipo="abobora" className="g" />}><p>Comece por uma receita da turma ou da família.</p></Vazio>
        : <ul className="lista">{l.map((r) => <li key={r.id}><Horti tipo={desenhoDe(`${r.conteudo.titulo} ${r.conteudo.alimento ?? ''}`)} /><div><Link to={`/equipe/receitas/${r.id}`}><strong>{r.conteudo.titulo}</strong></Link><span>{[r.conteudo.tipo === 'dica' ? 'Dica' : r.conteudo.categoria ? CATEGORIA[r.conteudo.categoria] : 'Receita', r.conteudo.autor, r.peloSite && 'enviada pelo site'].filter(Boolean).join(' · ')}</span></div>
          <Selo tom={SITUACAO[r.situacao][1]}>{SITUACAO[r.situacao][0]}</Selo><Link className="botao claro menor" to={`/equipe/receitas/${r.id}`} aria-label={`Abrir ${r.conteudo.titulo}`}>{r.situacao === 'enviada' ? 'Revisar' : 'Editar'}</Link></li>)}</ul>}</Esperar></div>
  );
}

export function ReceitaPagina() {
  const { id } = useParams();
  const q = useEquipe<Receita[]>('/receitas');
  return <Esperar q={q}>{(l) => {
    const r = id === 'nova' ? null : l.find((x) => String(x.id) === id);
    return r === undefined ? <Vazio titulo="Receita não encontrada neste caderno"><Link className="botao" to="/equipe/receitas">Ver receitas</Link></Vazio> : <Editar key={id} r={r} />;
  }}</Esperar>;
}

function Editar({ r }: { r: Receita | null }) {
  const c = r?.conteudo;
  const ir = useNavigate();
  const coord = useCoordenacao();
  const [excluir, setExcluir] = useState(false);
  const f = useForm({
    tipo: c?.tipo ?? 'receita', titulo: c?.titulo ?? '', categoria: (c?.categoria ?? '') as Categoria | '', alimento: c?.alimento ?? '', porcoes: paraCampo(c?.porcoes), minutos: paraCampo(c?.minutos), ingredientes: c?.ingredientes ?? '',
    preparo: c?.preparo ?? '', aproveita: c?.aproveita ?? '', alergenicos: c?.alergenicos ?? '', guardar: c?.guardar ?? '', autor: c?.autor ?? '', autorizado: false, publicar: r?.situacao === 'publicada',
  });
  const jaAutorizou = r?.autorizadoEm && f.v.autor.trim() === c?.autor ? r.autorizadoEm : null;
  const receita = f.v.tipo === 'receita';
  const salvar = useAcao((x: object) => equipe<Criado>(r ? 'PUT' : 'POST', `/receitas${r ? `/${r.id}` : ''}`, x));
  return (
    <div className="pilha larga"><Voltar para="/equipe/receitas">Receitas e dicas</Voltar>
      <header><h1>{c?.titulo ?? 'Nova receita ou dica'}</h1>{r?.situacao === 'enviada' && <p className="abre">Enviada pelo site. Confira a segurança, complete o que faltar e publique.</p>}</header>
      <form className="pilha larga formulario" onSubmit={f.enviar(async () => { const x = await salvar.mutateAsync({ ...f.v, categoria: f.v.categoria || null, porcoes: lerG(f.v.porcoes, 'porcoes', 'Porções'), minutos: lerG(f.v.minutos, 'minutos', 'Tempo') }); avisar(f.v.publicar ? 'Publicada no site e no livro.' : 'Rascunho salvo.'); await ir(r ? '/equipe/receitas' : `/equipe/receitas/${x.id}`, { replace: !r }); })}>
        <section className="cartao pilha"><Escolha f={f} nome="tipo" rotulo="O que é?" classe="dois-cartoes" opcoes={[{ valor: 'receita', titulo: 'Receita', texto: 'Com ingredientes e preparo.' }, { valor: 'dica', titulo: 'Dica', texto: 'Um truque rápido de cozinha.' }]} />
          <Texto f={f} nome="titulo" rotulo={receita ? 'Nome da receita' : 'Título da dica'} />
          <div className="dois">{receita && <Seletor f={f} nome="categoria" rotulo="Tipo de prato" vazio="Escolha" opcoes={Object.entries(CATEGORIA)} />}<Texto f={f} nome="alimento" rotulo="Alimento principal" opcional placeholder="Banana" /></div>
          {receita && <div className="dois"><Texto f={f} nome="porcoes" rotulo="Porções" inputMode="numeric" opcional /><Texto f={f} nome="minutos" rotulo="Tempo de preparo" unidade="min" opcional /></div>}</section>
        <section className="cartao pilha">{receita && <Texto f={f} nome="ingredientes" rotulo="Ingredientes" area linhas={7} dica="Um por linha, com a quantidade." />}
          <Texto f={f} nome="preparo" rotulo={receita ? 'Modo de preparo' : 'A dica'} area linhas={receita ? 8 : 4} dica={receita ? 'Um passo por linha. A numeração sai sozinha.' : undefined} />
          <Texto f={f} nome="aproveita" rotulo="O que ela aproveita" opcional placeholder="Cascas, talos, fruta muito madura" /></section>
        <section className="cartao pilha">{receita && <div className="dois"><Texto f={f} nome="alergenicos" rotulo="Alergênicos" opcional={!f.v.publicar} dica="Leite, ovo, trigo, castanhas. Se não houver, escreva “nenhum”." /><Texto f={f} nome="guardar" rotulo="Como guardar" opcional /></div>}
          <Texto f={f} nome="autor" rotulo="De quem é" opcional dica={jaAutorizou ? `Autorizou mostrar este nome em ${dia(jaAutorizou)}${r?.versaoAviso && r.criadaEm === jaAutorizou ? `, lendo o aviso de privacidade de ${versaoDoAviso(r.versaoAviso)}` : ''}. Se mudar o nome, precisa autorizar de novo.` : 'O nome aparece no site e no livro. Menor de 18 anos, só apelido.'} />
          {f.v.autor.trim() && !jaAutorizou && <Marcar f={f} nome="autorizado">A pessoa autorizou por escrito mostrar este nome no site e no livro.</Marcar>}
          {receita && <p className="faixa amarelo">Conserva, fermentado, farinha e desidratado não entram por aqui: registre o ensaio com as medições e publique o protótipo. Ele também vai para o livro.</p>}
          {r ? <Anexos tipo="receita" alvo={r.id} titulo="Foto" dica="Só foto do prato: a primeira aparece no site e no livro. Nunca anexe a ficha assinada." /> : <p className="dica">Depois de salvar, você pode anexar a foto.</p>}
          <Marcar f={f} nome="publicar">Publicar no site e no livro</Marcar></section>
        <div className="salvar"><Enviar f={f} classe="grande">{f.v.publicar ? 'Salvar e publicar' : 'Salvar rascunho'}</Enviar>{r && (coord || r.situacao === 'enviada') && <button type="button" className="elo perigoso" onClick={() => setExcluir(true)}>Excluir</button>}</div>
      </form>
      {excluir && r && <Confirmar perigo titulo={`Excluir “${r.conteudo.titulo}”?`} texto={<p>O texto e as fotos serão apagados e não poderão ser recuperados.</p>} botao="Excluir" aoFechar={() => setExcluir(false)} acao={async () => { await equipe('DELETE', `/receitas/${r.id}`); avisar('Excluída.'); await consultas.invalidateQueries({ refetchType: 'none' }); await ir('/equipe/receitas'); }} />}
    </div>
  );
}

// ---------- Livro ----------

export function LivroEquipe() {
  const q = useEquipe<LivroReceitas>('/livro');
  const { data: s } = useSite();
  const coord = useCoordenacao();
  const [editar, setEditar] = useState(false);
  return <Esperar q={q}>{(l) => s && <div className="pilha larga">
    <header className="linha entre nao-imprimir"><div><p className="titulo-pagina">Livro de receitas</p><p className="abre">Montado sozinho com tudo o que está publicado: {plural(l.receitas.length, 'receita', 'receitas')}, {plural(l.fichas.length, 'protótipo', 'protótipos')} e {plural(l.dicas.length, 'dica', 'dicas')}.</p><Selo tom={l.liberado ? 'verde' : 'cinza'}>{l.liberado ? 'Aberto no site' : 'Só a equipe vê'}</Selo></div>
      <div className="linha">{coord && <button className="botao claro" onClick={() => setEditar(true)}>Capa e textos</button>}<BotaoQr url={`${location.origin}/livro`} titulo="Livro de receitas">QR Code</BotaoQr><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Salvar em PDF</button></div></header>
    <p className="dica nao-imprimir">Na janela de impressão, escolha “Salvar como PDF”. As páginas saem em A5, prontas para a gráfica ou para o celular.</p>
    <Livro l={l} projeto={s.projeto} foto={(id) => enderecoEquipe(`/anexos/${id}`)} />
    {editar && <EditarLivro l={l} aoFechar={() => setEditar(false)} />}</div>}</Esperar>;
}

function EditarLivro({ l, aoFechar }: { l: LivroReceitas; aoFechar: () => void }) {
  const f = useForm({ titulo: l.titulo, apresentacao: l.apresentacao, agradecimentos: l.agradecimentos ?? '', referencias: l.referencias ?? '', licenca: (l.licenca?.id ?? '') as Licenca | '', liberado: l.liberado });
  const salvar = useAcao(() => equipe('PUT', '/livro', { ...f.v, licenca: f.v.licenca || null }));
  return <Janela titulo="Capa e textos do livro" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Livro salvo.'); aoFechar(); })}>
    <Texto f={f} nome="titulo" rotulo="Título" maxLength={90} /><Texto f={f} nome="apresentacao" rotulo="Apresentação" area linhas={6} /><Texto f={f} nome="agradecimentos" rotulo="Agradecimentos" area linhas={3} opcional />
    <Texto f={f} nome="referencias" rotulo="Outras fontes consultadas" area linhas={3} opcional dica="Uma por linha. As normas da Anvisa já são citadas." /><Seletor f={f} nome="licenca" rotulo="Quem pode copiar o livro" vazio="Ninguém, sem autorização da equipe" dica="Combine com a escola e com a SECTI antes de escolher uma licença aberta. Ela não pode ser retirada de quem já copiou." opcoes={[['byNc', 'Todos, sem vender (CC BY-NC)'], ['byNcSa', 'Todos, sem vender e com a mesma licença (CC BY-NC-SA)'], ['byNcNd', 'Todos, sem vender e sem mudar (CC BY-NC-ND)']]} />
    <Marcar f={f} nome="liberado">Abrir o livro para todos no site</Marcar><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

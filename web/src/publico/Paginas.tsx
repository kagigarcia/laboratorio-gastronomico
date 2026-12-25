import { useQuery } from '@tanstack/react-query';
import { ArrowRight, CalendarDays, MapPin, Printer } from 'lucide-react';
import { useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router';
import { consultas, pedir, trocarCaderno, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CATEGORIA, extenso, gramas, itens, kg, plural, tempo } from '../formato.ts';
import { HIGIENE, Livro } from '../livro.tsx';
import { BotaoQr } from '../qrcode.tsx';
import type { Acompanhamento, FichaPublica, LivroReceitas, OficinaPublica, ReceitaPublica, Sessao, Site } from '../tipos.ts';
import { avisar, Caminho, Enviar, Escolha, Esperar, Janela, Linhas, Marcar, Selo, Texto, useForm, Vazio } from '../ui.tsx';

export function Acompanhar() {
  const { codigo = '' } = useParams();
  const q = useQuery({ queryKey: ['rastro', codigo], queryFn: () => pedir<Acompanhamento>('GET', `/api/acompanhar/${encodeURIComponent(codigo)}`) });
  if (q.error) return <div className="estreita"><Vazio titulo="Doação não encontrada"><p>{q.error.message}</p><Link className="botao" to="/">Voltar ao início</Link></Vazio></div>;
  return (
    <div className="estreita pilha larga">
      <Esperar q={q}>{(a) => <>
        <header className="rastro"><Horti tipo={desenhoDe(a.alimento)} className="g" /><div><h1>{a.alimento}, {kg(a.quantidadeG)}</h1><p className="abre">{a.resumo}</p><p className="suave">{a.protocolo}{a.simulado && ' · registro de teste'}</p></div></header>
        <Caminho etapas={a.etapas} />
        {a.caixa.length > 0 && <section className="pilha"><h2>O que veio na caixa</h2>{a.caixa.map((p) => <details key={p.alimento} className="cartao produto"><summary><Horti tipo={desenhoDe(p.alimento)} /><span>{p.alimento}, {kg(p.recebidoG)}<small>{p.resumo}</small></span></summary><Caminho etapas={p.etapas} /></details>)}</section>}
      </>}</Esperar>
    </div>
  );
}

export function Aprender() {
  const site = useSite();
  const [inscrever, setInscrever] = useState<OficinaPublica | null>(null);
  const [ficha, setFicha] = useState<FichaPublica | null>(null);
  const [receita, setReceita] = useState<ReceitaPublica | null>(null);
  const [enviar, setEnviar] = useState(false);
  return (
    <div className="pagina pilha larga">
      <header><h1>Aprender</h1><p className="abre">Oficinas gratuitas, receitas testadas na cozinha do curso e o que olhar antes de aproveitar um alimento.</p></header>
      <Esperar q={site}>{(s) => <>
        <section className="pilha"><h2>Oficinas</h2>
          {s.oficinas.length === 0 && <p>Nenhuma oficina marcada por enquanto.</p>}
          <div className="grade">{s.oficinas.map((o) => <article key={o.id} className="cartao pilha"><h3>{o.titulo}</h3>{o.descricao && <p>{o.descricao}</p>}
            <p className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</p>{o.local && <p className="com-icone"><MapPin aria-hidden="true" /> {o.local}</p>}
            {!o.aberta ? <Selo>Inscrições em breve</Selo> : o.vagasLivres === 0 ? <Selo tom="tomate">Vagas esgotadas</Selo>
              : <div className="linha">{o.vagasLivres !== null && <Selo tom="verde">{plural(o.vagasLivres, 'vaga', 'vagas')}</Selo>}<button className="botao" onClick={() => setInscrever(o)}>Quero participar</button></div>}</article>)}</div></section>
        <section className="pilha"><div className="linha entre"><h2>Receitas</h2><button className="botao claro menor" onClick={() => setEnviar(true)}>Enviar receita ou dica</button></div>
          {s.livroLiberado && <Link to="/livro" className="convite"><Horti tipo="abobora" /><span><strong>Livro de receitas</strong><small>Todas as receitas e dicas reunidas, para ler ou salvar em PDF.</small></span><ArrowRight aria-hidden="true" /></Link>}
          {s.fichas.length + s.receitas.length === 0 && <p>As primeiras receitas aparecem aqui depois dos ensaios.</p>}
          <div className="grade">{s.receitas.filter((x) => x.tipo === 'receita').map((x) => <button key={`r${x.id}`} className="cartao receita" onClick={() => setReceita(x)}>{x.fotoId ? <img src={`/api/livro/fotos/${x.fotoId}`} alt="" loading="lazy" /> : <Horti tipo={desenhoDe(`${x.titulo} ${x.alimento ?? ''}`)} />}<strong>{x.titulo}</strong><span>{[x.categoria && CATEGORIA[x.categoria], x.minutos && tempo(x.minutos)].filter(Boolean).join(', ')}</span></button>)}{s.fichas.map((x) => <button key={x.id} className="cartao receita" onClick={() => setFicha(x)}><Horti tipo={desenhoDe(x.nome)} /><strong>{x.nome}</strong><span>{s.projeto.familias[x.familia].nome}, do laboratório</span></button>)}</div></section>
        {s.receitas.some((x) => x.tipo === 'dica') && <section className="pilha"><h2>Dicas de cozinha</h2><div className="grade">{s.receitas.filter((x) => x.tipo === 'dica').map((x) => <article key={x.id} className="cartao pilha curta"><h3>{x.titulo}</h3><Linhas>{x.preparo}</Linhas>{x.autor && <p className="suave">De {x.autor}</p>}</article>)}</div></section>}
        <section className="pilha"><h2>Pode aproveitar?</h2><p>São as mesmas cinco perguntas que a equipe faz na triagem. Se uma resposta for não, o alimento não vai para o prato.</p>
          <ol className="perguntas">{s.projeto.criterios.map((c) => <li key={c.id}><h3>{c.pergunta}</h3><p>{c.nome}</p></li>)}</ol></section>
        <section className="pilha"><h2>Como higienizar</h2><p>Frutas, legumes e verduras que vão ser comidos crus ou com casca, em quatro passos.</p>
          <ol className="perguntas">{HIGIENE.map(([t, x]) => <li key={t}><h3>{t}</h3><p>{x}</p></li>)}</ol><p className="suave">Fonte: cartilha da Anvisa sobre boas práticas, RDC nº 216/2004.</p></section>
        <section className="pilha"><h2>Guardar com segurança</h2><div className="grade">{Object.entries(s.projeto.familias).map(([k, x]) => <details key={k} className="cartao"><summary>{x.nome}</summary><p><strong>Risco:</strong> {x.risco}</p><p><strong>Cuidado:</strong> {x.controle}</p><p><strong>Não sirva se houver:</strong> {x.naoServir}</p></details>)}</div></section>
        {s.materiais.length > 0 && <section className="pilha"><h2>Materiais</h2><ul className="lista">{s.materiais.map((m) => <li key={m.link}><div><a href={m.link} target="_blank" rel="noreferrer"><strong>{m.titulo}</strong></a></div><BotaoQr url={m.link} titulo={m.titulo}>QR Code</BotaoQr></li>)}</ul></section>}
        {inscrever && <Inscricao o={inscrever} aoFechar={() => setInscrever(null)} />}
        {enviar && <EnviarReceita aoFechar={() => setEnviar(false)} />}
        {receita && <Janela titulo={receita.titulo} aoFechar={() => setReceita(null)}><div className="pilha">
          <p className="suave">{[receita.porcoes && plural(receita.porcoes, 'porção', 'porções'), receita.minutos && tempo(receita.minutos), receita.autor && `receita de ${receita.autor}`].filter(Boolean).join(' · ')}</p>
          {receita.fotoId && <img className="foto" src={`/api/livro/fotos/${receita.fotoId}`} alt="" />}
          <h3>Ingredientes</h3><ul className="topicos">{itens(receita.ingredientes).map((x, i) => <li key={i}>{x}</li>)}</ul><h3>Modo de preparo</h3><ol className="passo-a-passo">{itens(receita.preparo).map((x, i) => <li key={i}>{x}</li>)}</ol>
          {([['Aproveita', receita.aproveita], ['Alergênicos', receita.alergenicos], ['Como guardar', receita.guardar]] as const).map(([t, x]) => x && <div key={t}><h3>{t}</h3><p>{x}</p></div>)}
        </div></Janela>}
        {ficha && <Janela titulo={ficha.nome} aoFechar={() => setFicha(null)}><div className="pilha">
          <p className="suave">{ficha.codigo} · {s.projeto.familias[ficha.familia].nome}{ficha.pesoFinalG && ` · rende ${gramas(ficha.pesoFinalG)}`}</p>
          {ficha.uso === 'educativo' && <p className="faixa amarelo">Receita educativa. Ainda sem validação técnica para servir ao público.</p>}
          <h3>Modo de preparo</h3><Linhas>{ficha.modoPreparo}</Linhas><h3>Pontos de controle</h3><Linhas>{ficha.pontosControle}</Linhas><h3>Alergênicos</h3><Linhas>{ficha.alergenicos}</Linhas>{ficha.limitacoes && <><h3>Limitações</h3><Linhas>{ficha.limitacoes}</Linhas></>}
        </div></Janela>}
      </>}</Esperar>
    </div>
  );
}

function EnviarReceita({ aoFechar }: { aoFechar: () => void }) {
  const f = useForm({ tipo: 'receita' as 'receita' | 'dica', titulo: '', alimento: '', ingredientes: '', preparo: '', autor: '', consentimento: false });
  const receita = f.v.tipo === 'receita';
  return (
    <Janela titulo="Enviar receita ou dica" aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => { await pedir('POST', '/api/receitas', f.v); avisar('Recebemos! A equipe vai revisar antes de publicar.'); aoFechar(); })}>
        <Escolha f={f} nome="tipo" rotulo="O que você quer contar?" classe="dois-cartoes" opcoes={[{ valor: 'receita', titulo: 'Uma receita' }, { valor: 'dica', titulo: 'Uma dica' }]} />
        <Texto f={f} nome="titulo" rotulo={receita ? 'Nome da receita' : 'Título da dica'} /><Texto f={f} nome="alimento" rotulo="Qual alimento ela aproveita?" opcional />
        {receita && <Texto f={f} nome="ingredientes" rotulo="Ingredientes" area linhas={5} dica="Um por linha." />}<Texto f={f} nome="preparo" rotulo={receita ? 'Como se faz' : 'A dica'} area linhas={5} />
        <Texto f={f} nome="autor" rotulo="Como quer aparecer no livro?" dica="Seu nome ou apelido. Se deixar em branco, sai sem nome." opcional />
        <Marcar f={f} nome="consentimento">Autorizo a equipe a revisar e publicar este texto, com o nome que informei, no site e no livro gratuito.</Marcar>
        <Enviar f={f}>Enviar</Enviar>
      </form>
    </Janela>
  );
}

export function LivroPublico() {
  const q = useQuery({ queryKey: ['livro'], queryFn: () => pedir<LivroReceitas>('GET', '/api/livro'), retry: false });
  const { data: s } = useSite();
  if (q.error) return <div className="estreita"><Vazio titulo="O livro ainda não está pronto" figura={<Horti tipo="abobora" className="g" />}><p>{q.error.message}</p><Link className="botao" to="/aprender">Ver receitas</Link></Vazio></div>;
  return <div className="pagina pilha larga"><Esperar q={q}>{(l) => s && <>
    <div className="linha entre nao-imprimir"><Link className="voltar" to="/aprender">Aprender</Link><div className="linha"><BotaoQr url={`${location.origin}/livro`} titulo="Livro de receitas">QR Code</BotaoQr><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Salvar em PDF</button></div></div>
    <Livro l={l} projeto={s.projeto} foto={(id) => `/api/livro/fotos/${id}`} /></>}</Esperar></div>;
}

function Inscricao({ o, aoFechar }: { o: OficinaPublica; aoFechar: () => void }) {
  const f = useForm({ nome: '', contato: '', menor: false, responsavel: '', consentimento: false });
  return (
    <Janela titulo={o.titulo} aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => { await pedir('POST', `/api/oficinas/${o.id}/inscricoes`, f.v); await consultas.invalidateQueries({ queryKey: ['site'] }); avisar('Inscrição feita. Até lá!'); aoFechar(); })}>
        <p>{extenso(o.data)}</p>
        <Texto f={f} nome="nome" rotulo="Nome completo" autoComplete="name" /><Texto f={f} nome="contato" rotulo="Telefone com DDD ou e-mail" />
        <Marcar f={f} nome="menor">Tenho menos de 18 anos</Marcar>{f.v.menor && <Texto f={f} nome="responsavel" rotulo="Nome do responsável que autoriza" />}
        <Marcar f={f} nome="consentimento">Li o <Link to="/privacidade" target="_blank">aviso de privacidade</Link> e autorizo o uso dos meus dados para esta oficina.</Marcar>
        <Enviar f={f}>Confirmar inscrição</Enviar>
      </form>
    </Janela>
  );
}

async function depoisDeEntrar(u: Sessao) {
  trocarCaderno(null);
  consultas.setQueryData<Site>(['site'], (s) => s && { ...s, usuario: u, precisaConfigurar: false });
  consultas.removeQueries({ queryKey: ['equipe'] });
  consultas.removeQueries({ queryKey: ['receptor'] });
}

export function Entrar() {
  const f = useForm({ email: '', senha: '' });
  const ir = useNavigate();
  const { data: s } = useSite();
  const de = (useLocation().state as { de?: string } | null)?.de;
  if (s?.usuario) return <Navigate to={s.usuario.perfil === 'receptor' ? '/receber' : de ?? '/equipe'} replace />;
  if (s?.precisaConfigurar) return <Navigate to="/configurar" replace />;
  return (
    <div className="porta"><Horti tipo="pimentao" className="g" />
      <form className="cartao pilha" onSubmit={f.enviar(async () => { const u = await pedir<Sessao>('POST', '/api/sessao', f.v); await depoisDeEntrar(u); await ir(u.perfil === 'receptor' ? '/receber' : de ?? '/equipe', { replace: true }); })}>
        <h1>Entrar</h1><p>Para a equipe do projeto e instituições que recebem alimentos. Quem doa não precisa de senha.</p>
        <Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="username" /><Texto f={f} nome="senha" rotulo="Senha" type="password" autoComplete="current-password" dica="Esqueceu? Peça à coordenação um novo acesso." />
        <Enviar f={f}>Entrar</Enviar>
      </form></div>
  );
}

export function Configurar() {
  const f = useForm({ codigo: '', nome: '', email: '', senha: '' });
  const ir = useNavigate();
  const { data: s } = useSite();
  if (s && !s.precisaConfigurar) return <Navigate to={s.usuario ? '/equipe' : '/entrar'} replace />;
  return (
    <div className="porta"><Horti tipo="abobora" className="g" />
      <form className="cartao pilha" onSubmit={f.enviar(async () => { await depoisDeEntrar(await pedir<Sessao>('POST', '/api/configuracao', f.v)); await ir('/equipe', { replace: true }); })}>
        <h1>Primeiro acesso</h1><p>Crie o acesso da coordenação. O código aparece na janela onde o sistema foi aberto.</p>
        <Texto f={f} nome="codigo" rotulo="Código" autoComplete="off" /><Texto f={f} nome="nome" rotulo="Seu nome" autoComplete="name" /><Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="username" />
        <Texto f={f} nome="senha" rotulo="Senha" type="password" autoComplete="new-password" dica="Pelo menos 10 caracteres." /><Enviar f={f}>Criar acesso</Enviar>
      </form></div>
  );
}

export function Privacidade() {
  const { data: s } = useSite();
  return (
    <article className="estreita pilha texto">
      <h1>Aviso de privacidade</h1>
      <p className="abre">Pedimos só o necessário para combinar a retirada do alimento ou organizar a oficina.</p>
      <h2>O que pedimos</h2><p>De quem doa: nome, contato e local de retirada. De quem participa de oficina: nome e contato e, para menores de 18 anos, o nome do responsável que autoriza. Quem envia uma receita escolhe se quer informar o nome, que aparece no site e no livro. O questionário das oficinas não pede nome nem contato.</p>
      <h2>Quem vê</h2><p>Só a equipe do projeto. Depois do recebimento, nome e contato ficam restritos à coordenação e a equipe trabalha com códigos. Dos números do projeto, o site mostra apenas totais.</p>
      <h2>Por quanto tempo</h2><p>Se a oferta for recusada, o contato é apagado na hora. Os contatos de oficinas podem ser apagados pela coordenação quando elas terminam. Quando você pede para apagar, nome, contato e termos anexados são excluídos do sistema; ficam só os pesos e a contagem de participantes, sem identificar você. As cópias de segurança antigas, guardadas em local restrito, ainda podem ter esses dados até serem descartadas.</p>
      <h2>Seus direitos</h2><p>Você pode pedir para ver, corrigir ou apagar seus dados e retirar a autorização quando quiser (Lei nº 13.709/2018, LGPD).</p>
      <p>{s?.contato ? <>Fale com: <strong>{s.contato}</strong></> : 'O contato do responsável será publicado aqui antes do início da operação real.'}</p>
      <button className="botao claro" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir</button>
    </article>
  );
}

export const NaoEncontrada = () => <div className="assistente pronto"><Horti tipo="batata" className="g" /><h1>Esta página não existe</h1><p>O endereço pode ter mudado.</p><Link className="botao" to="/">Voltar ao início</Link></div>;

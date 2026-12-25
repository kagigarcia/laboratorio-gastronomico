import { useQuery } from '@tanstack/react-query';
import { CalendarDays, MapPin, Printer } from 'lucide-react';
import { useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router';
import { consultas, pedir, trocarCaderno, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { extenso, gramas, kg, plural } from '../formato.ts';
import type { Acompanhamento, FichaPublica, OficinaPublica, Sessao, Site } from '../tipos.ts';
import { avisar, Caminho, Enviar, Esperar, Janela, Linhas, Marcar, Selo, Texto, useForm, Vazio } from '../ui.tsx';

export function Acompanhar() {
  const { codigo = '' } = useParams();
  const q = useQuery({ queryKey: ['rastro', codigo], queryFn: () => pedir<Acompanhamento>('GET', `/api/acompanhar/${encodeURIComponent(codigo)}`) });
  if (q.error) return <div className="estreita"><Vazio titulo="Doação não encontrada"><p>{q.error.message}</p><Link className="botao" to="/">Voltar ao início</Link></Vazio></div>;
  return (
    <div className="estreita pilha larga">
      <Esperar q={q}>{(a) => <>
        <header className="rastro"><Horti tipo={desenhoDe(a.alimento)} className="g" /><div><h1>{a.alimento}, {kg(a.quantidadeG)}</h1><p className="abre">{a.resumo}</p><p className="suave">{a.protocolo}{a.simulado && ' · registro de teste'}</p></div></header>
        <Caminho etapas={a.etapas} />
      </>}</Esperar>
    </div>
  );
}

export function Aprender() {
  const site = useSite();
  const [inscrever, setInscrever] = useState<OficinaPublica | null>(null);
  const [ficha, setFicha] = useState<FichaPublica | null>(null);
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
        <section className="pilha"><h2>Receitas do laboratório</h2>
          {s.fichas.length === 0 && <p>As primeiras receitas aparecem aqui depois dos ensaios.</p>}
          <div className="grade">{s.fichas.map((x) => <button key={x.id} className="cartao receita" onClick={() => setFicha(x)}><Horti tipo={desenhoDe(x.nome)} /><strong>{x.nome}</strong><span>{s.projeto.familias[x.familia].nome}{x.porcoes && `, ${plural(x.porcoes, 'porção', 'porções')}`}</span></button>)}</div></section>
        <section className="pilha"><h2>Pode aproveitar?</h2><p>São as mesmas cinco perguntas que a equipe faz na triagem. Se uma resposta for não, o alimento não vai para o prato.</p>
          <ol className="perguntas">{s.projeto.criterios.map((c) => <li key={c.id}><h3>{c.pergunta}</h3><p>{c.nome}</p></li>)}</ol></section>
        <section className="pilha"><h2>Guardar com segurança</h2><div className="grade">{Object.entries(s.projeto.familias).map(([k, x]) => <details key={k} className="cartao"><summary>{x.nome}</summary><p><strong>Risco:</strong> {x.risco}</p><p><strong>Cuidado:</strong> {x.controle}</p><p><strong>Não sirva se houver:</strong> {x.naoServir}</p></details>)}</div></section>
        {s.materiais.length > 0 && <section className="pilha"><h2>Materiais</h2><ul>{s.materiais.map((m) => <li key={m.link}><a href={m.link} target="_blank" rel="noreferrer">{m.titulo}</a></li>)}</ul></section>}
        {inscrever && <Inscricao o={inscrever} aoFechar={() => setInscrever(null)} />}
        {ficha && <Janela titulo={ficha.nome} aoFechar={() => setFicha(null)}><div className="pilha">
          <p className="suave">{ficha.codigo} · {s.projeto.familias[ficha.familia].nome}{ficha.pesoFinalG && ` · rende ${gramas(ficha.pesoFinalG)}`}</p>
          {ficha.uso === 'educativo' && <p className="faixa amarelo">Receita educativa. Ainda sem validação técnica para servir ao público.</p>}
          <h3>Modo de preparo</h3><Linhas>{ficha.modoPreparo}</Linhas><h3>Pontos de controle</h3><Linhas>{ficha.pontosControle}</Linhas><h3>Alergênicos</h3><Linhas>{ficha.alergenicos}</Linhas>{ficha.limitacoes && <><h3>Limitações</h3><Linhas>{ficha.limitacoes}</Linhas></>}
        </div></Janela>}
      </>}</Esperar>
    </div>
  );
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
      <h2>O que pedimos</h2><p>De quem doa: nome, contato e local de retirada. De quem participa de oficina: nome e contato e, para menores de 18 anos, o nome do responsável que autoriza.</p>
      <h2>Quem vê</h2><p>Só a equipe do projeto. Depois do recebimento, nome e contato ficam restritos à coordenação e a equipe trabalha com códigos. O site mostra apenas totais.</p>
      <h2>Por quanto tempo</h2><p>Se a oferta for recusada, o contato é apagado na hora. Os contatos de oficinas podem ser apagados pela coordenação quando elas terminam. Os pesos registrados ficam guardados, sem identificar você.</p>
      <h2>Seus direitos</h2><p>Você pode pedir para ver, corrigir ou apagar seus dados e retirar a autorização quando quiser (Lei nº 13.709/2018, LGPD).</p>
      <p>{s?.contato ? <>Fale com: <strong>{s.contato}</strong></> : 'O contato do responsável será publicado aqui antes do início da operação real.'}</p>
      <button className="botao claro" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir</button>
    </article>
  );
}

export const NaoEncontrada = () => <div className="assistente pronto"><Horti tipo="batata" className="g" /><h1>Esta página não existe</h1><p>O endereço pode ter mudado.</p><Link className="botao" to="/">Voltar ao início</Link></div>;

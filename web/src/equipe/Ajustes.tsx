import { Check, Circle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { buscarSite, equipe, ErroApi, sair, trocarCaderno, useAcao, useEquipe, useSite } from '../api.ts';
import { faltaNoAviso, PRECISA_PRAZO, PUBLICOS, versaoDoAviso } from '../aviso.ts';
import { lerG, periodo, plural, quando } from '../formato.ts';
import { Instalar } from '../instalar.tsx';
import { ContaOficial } from '../oficial.tsx';
import { TrocarSenha } from '../senha.tsx';
import type { AcessoCriado, AvisoAnterior, OndeAparece, Painel, Parceiros, Pendencia, Perfil, Privacidade, Site, Usuario } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Seletor, Selo, Texto, useForm, Vazio } from '../ui.tsx';
import { emAberto } from './Pendencias.tsx';

const PERFIL: Record<Perfil, string> = { coordenacao: 'Coordenação', equipe: 'Equipe', receptor: 'Instituição' };

export function Ajustes() {
  const { data: s } = useSite();
  const ir = useNavigate();
  return <div className="pilha larga"><header className="linha entre"><h1>Ajustes</h1><div className="linha"><Instalar /><button className="botao claro" onClick={() => void sair().then(() => ir('/'))}>Sair do sistema</button></div></header>
    {s?.usuario?.perfil === 'coordenacao' && <><Operacao s={s} /><AvisoPrivacidade p={s.privacidade} /><PedidosDeDados /><Inicio s={s} /><Acessos eu={s.usuario.id} /><QuemFaz /></>}<ContaOficial />{s?.usuario && <TrocarSenha u={s.usuario} />}{s?.usuario?.perfil === 'coordenacao' && <Historico />}</div>;
}

function Operacao({ s }: { s: Site }) {
  const q = useEquipe<Painel>('/painel');
  const pendencias = useEquipe<Pendencia[]>('/pendencias');
  const [abrir, setAbrir] = useState(false);
  const mudar = useAcao((modo: string) => equipe('PUT', '/modo', { modo }));
  const real = s.modo === 'real';
  const faltam = faltaNoAviso(s.privacidade);
  return <section className="cartao pilha"><div className="linha entre"><h2>Doações reais</h2><Selo tom={real ? 'cheio' : 'amarelo'}>{real ? 'Em operação' : 'Fase de teste'}</Selo></div>
    <Esperar q={q}>{(p) => <Esperar q={pendencias}>{(l) => {
      const itens = [{ titulo: 'Contato no aviso de privacidade', ok: !!s.privacidade.contato, para: '#aviso' }, ...p.entregas.filter((e) => e.libera).map((e) => ({ titulo: e.titulo, ok: e.situacao === 'concluida', para: `/equipe/cronograma?abrir=${e.id}` })),
        { titulo: 'Lista de pendências montada', ok: l.length > 0, para: '/equipe/pendencias' }, ...l.filter((x) => x.trava).map((x) => ({ titulo: x.titulo, ok: !emAberto(x), para: `/equipe/pendencias?abrir=${x.id}` }))];
      const pronto = itens.every((i) => i.ok);
      return <>{!real && <><p>Antes de buscar o primeiro alimento de verdade, falta cumprir:</p><ul className="conferir">{itens.map((i) => <li key={i.para} className={i.ok ? 'ok' : ''}>{i.ok ? <Check aria-label="Feito" /> : <Circle aria-label="Falta" />} {i.ok ? i.titulo : i.para.startsWith('#') ? <a href={i.para}>{i.titulo}</a> : <Link to={i.para}>{i.titulo}</Link>}</li>)}</ul>
        <p className="dica">Você escolhe o que mais entra nesta lista em <Link to="/equipe/pendencias">Projeto &gt; Pendências</Link>.</p></>}
        <div><button className={`botao ${real ? 'claro' : ''}`} disabled={!real && !pronto} onClick={() => setAbrir(true)}>{real ? 'Voltar para a fase de teste' : 'Começar a receber doações reais'}</button></div></>; }}</Esperar>}</Esperar>
    {abrir && <Confirmar titulo={real ? 'Voltar para a fase de teste?' : 'Começar as doações reais?'} texto={real ? <p>As ofertas feitas no site voltam a cair no caderno de teste. O que já foi registrado no oficial continua lá.</p>
      : <><p>A partir de agora, as ofertas feitas no site são de verdade e caem no caderno oficial.</p>{faltam.length > 0 && <p className="faixa amarelo"><strong>O aviso de privacidade ainda está incompleto.</strong> Falta: {faltam.join('; ')}.</p>}</>} botao={real ? 'Voltar para teste' : 'Começar'} aoFechar={() => setAbrir(false)} acao={async () => { await mudar.mutateAsync(real ? 'demonstracao' : 'real'); }} />}</section>;
}

type CamposDoAviso = Record<string, string>;
const camposDoAviso = (p: Privacidade): CamposDoAviso => ({
  contato: p.contato ?? '', responsavel: p.responsavel ?? '', encarregado: p.encarregado ?? '', baseLegal: p.baseLegal ?? '', prazoDias: p.prazoDias ? String(p.prazoDias) : '', idadeMinima: p.idadeMinima ? String(p.idadeMinima) : '',
  ...Object.fromEntries(PUBLICOS.flatMap(([k]) => [[`base-${k}`, p.usos[k]?.baseLegal ?? ''], [`guarda-${k}`, p.usos[k]?.guarda ?? '']])),
});
const so = (v: CamposDoAviso, serve: (campo: string, valor: string) => boolean): CamposDoAviso => Object.fromEntries(Object.entries(v).filter(([k, x]) => serve(k, x)));
const pedidoDoAviso = (v: CamposDoAviso) => ({
  contato: v.contato, responsavel: v.responsavel, encarregado: v.encarregado, baseLegal: v.baseLegal, prazoDias: lerG(v.prazoDias, 'prazoDias', 'Prazo'), idadeMinima: lerG(v.idadeMinima, 'idadeMinima', 'Idade mínima'),
  usos: Object.fromEntries(PUBLICOS.map(([k]) => [k, { baseLegal: v[`base-${k}`], guarda: v[`guarda-${k}`] }])),
});

/** O que só a escola pode decidir. O texto fixo do aviso está em publico/Privacidade.tsx. */
function AvisoPrivacidade({ p }: { p: Privacidade }) {
  const f = useForm<CamposDoAviso>(() => camposDoAviso(p));
  /** O que a tela mostrou ao abrir. Vai junto ao salvar, para só mudar o que esta pessoa mexeu. */
  const lido = useRef(f.v), naTela = useRef(f.v), indo = useRef<CamposDoAviso | null>(null);
  naTela.current = f.v;
  // Outra pessoa salvou: atualiza o que aqui ninguém mexeu. O que foi digitado fica, e o servidor confere na hora de salvar.
  useEffect(() => {
    const novos = so(camposDoAviso(p), (k, x) => f.v[k] === lido.current[k] && x !== f.v[k] && (!indo.current || indo.current[k] === lido.current[k]));
    lido.current = { ...lido.current, ...novos };
    f.definir((v) => ({ ...v, ...novos }));
  }, [p]);
  const [anteriores, setAnteriores] = useState(false);
  const salvar = useAcao((c: object) => equipe('PUT', '/contato', c));
  const faltam = faltaNoAviso(p);
  const enviar = async () => {
    const enviado = f.v;
    try { await salvar.mutateAsync({ ...pedidoDoAviso(enviado), antes: pedidoDoAviso(lido.current) }); } catch (e) {
      if (!(e instanceof ErroApi && e.status === 409 && e.campo)) throw e;
      // Dois mudaram o mesmo campo: mostra o que a outra pessoa escreveu. Se salvar de novo, vale o desta.
      const outro = camposDoAviso((await buscarSite()).privacidade)[e.campo] ?? '';
      lido.current = { ...lido.current, [e.campo]: outro };
      throw new ErroApi(`${outro ? `Outra pessoa escreveu aqui: “${outro.replace(/\.$/, '')}”` : 'Outra pessoa apagou este campo'}. Nada foi salvo ainda. Para ficar com o seu texto, salve de novo.`, e.campo, 409);
    }
    const site = await buscarSite().catch(() => null);
    lido.current = site ? camposDoAviso(site.privacidade) : enviado;
    // O que foi digitado enquanto salvava continua na tela, e ainda precisa ser salvo.
    const depois = Object.keys(enviado).some((k) => naTela.current[k] !== enviado[k]);
    f.definir((v) => ({ ...v, ...so(lido.current, (k) => v[k] === enviado[k]) }));
    avisar(depois ? 'Aviso salvo. O que você escreveu depois ainda não foi: salve de novo.' : 'Aviso de privacidade salvo.');
  };
  return <><form id="aviso" className="cartao pilha" onSubmit={f.enviar(async () => { indo.current = f.v; try { await enviar(); } finally { indo.current = null; } })}>
    <div className="linha entre"><h2>Aviso de privacidade</h2><div className="linha"><button type="button" className="elo" onClick={() => setAnteriores(true)}>Versões anteriores</button><Link className="elo" to="/privacidade" target="_blank">Ver no site</Link></div></div>
    <p className="dica">Quem decide estes pontos é a escola, com o encarregado de dados da SECTI. O que ficar em branco aparece no aviso como pendente.</p>
    {faltam.length > 0 && <p className="faixa amarelo"><strong>Falta preencher:</strong> {faltam.join('; ')}.</p>}
    <Texto f={f} nome="contato" rotulo="Contato do projeto" dica="Telefone com DDD, e-mail ou setor. Aparece no aviso e para instituições interessadas. Sem ele, os formulários do site ficam fechados." />
    <Texto f={f} nome="responsavel" rotulo="Quem responde pelos dados" opcional dica="Prefira o cargo ou o setor. O nome da pessoa muda." />
    <Texto f={f} nome="encarregado" rotulo="Encarregado de dados" opcional dica="Setor e como falar com ele. Em branco, o aviso mostra só a página da SECTI." />
    <Texto f={f} nome="baseLegal" rotulo="Por que a lei permite usar os dados" opcional area linhas={3} maxLength={600} dica="Resposta geral, com o texto combinado com a SECTI. Se mudar conforme o público, escreva em cada um, abaixo." />
    <Texto f={f} nome="prazoDias" rotulo="Quantos dias guardar os contatos das oficinas" unidade="dias" opcional dica="De 5 a 1825. A tela Hoje lembra uma semana antes." />
    <Texto f={f} nome="idadeMinima" rotulo="Idade mínima nas oficinas" unidade="anos" opcional dica="De 5 a 18. Quem é menor confirma a idade ao se inscrever. Com 18, só entra adulto." />
    <h3>Para cada público</h3>
    <div className="publicos">{PUBLICOS.map(([k, titulo]) => { const falta = PRECISA_PRAZO.includes(k) && !f.v[`guarda-${k}`]?.trim(); const tem = f.v[`base-${k}`]?.trim() || f.v[`guarda-${k}`]?.trim();
      return <details key={k}><summary>{titulo} <Selo tom={falta ? 'amarelo' : tem ? 'verde' : 'cinza'}>{falta ? 'Falta o prazo' : tem ? 'Preenchido' : 'Opcional'}</Selo></summary><div className="pilha">
        {k !== 'menor' && <Texto f={f} nome={`guarda-${k}`} rotulo="Até quando guardar depois do fim do projeto" opcional={!PRECISA_PRAZO.includes(k)} area linhas={2} maxLength={600} dica="Escreva uma frase completa. Ela aparece no aviso." />}
        <Texto f={f} nome={`base-${k}`} rotulo="Por que a lei permite" opcional area linhas={2} maxLength={600} dica="Em branco, vale a resposta geral." /></div></details>; })}</div>
    <div><Enviar f={f}>Salvar aviso</Enviar></div></form>
    {anteriores && <VersoesAnteriores aoFechar={() => setAnteriores(false)} />}</>;
}

/** Cada autorização guarda a versão do aviso que a pessoa leu. Aqui está o que a escola tinha escrito em cada uma. */
function VersoesAnteriores({ aoFechar }: { aoFechar: () => void }) {
  const q = useEquipe<AvisoAnterior[]>('/aviso/anteriores');
  const [excluir, setExcluir] = useState<string | null>(null);
  const apagar = useAcao((versao: string) => equipe('DELETE', `/aviso/anteriores/${versao}`));
  if (excluir) return <Confirmar perigo titulo={`Excluir a versão de ${versaoDoAviso(excluir)}?`} texto={<p>Use só se o texto tiver o nome ou o contato de alguém. Sem ele, a escola não consegue mostrar o que dizia o aviso que estas pessoas leram.</p>} botao="Excluir versão" aoFechar={() => setExcluir(null)} acao={async () => { await apagar.mutateAsync(excluir); avisar('Versão excluída.'); }} />;
  return <Janela titulo="Versões anteriores do aviso" aoFechar={aoFechar}><div className="pilha">
    <p>A inscrição, a oferta e a receita feitas no site mostram qual versão a pessoa leu. Aqui está o que a escola tinha escrito em cada uma. Contato, quem responde e encarregado não ficam guardados, porque podem ter o nome de alguém.</p>
    <Esperar q={q}>{(l) => (l.length === 0 ? <Vazio titulo="Nenhuma ainda"><p>Quando o aviso mudar, o texto antigo aparece aqui.</p></Vazio> : <div className="publicos">{l.map(({ versao, trocadoEm, conteudo: c }) => {
      const itens: [string, string | number | null | undefined][] = [['Por que a lei permite', c.baseLegal], ['Dias para guardar os contatos das oficinas', c.prazoDias], ['Idade mínima nas oficinas', c.idadeMinima],
        ...PUBLICOS.flatMap(([k, t]): [string, string | null | undefined][] => [[`${t}: até quando guardar`, c.usos[k]?.guarda], [`${t}: por que a lei permite`, c.usos[k]?.baseLegal]]), ...c.decisoes.map((d): [string, string] => [d.titulo, d.decisao])];
      const cheios = itens.filter(([, v]) => v);
      return <details key={versao}><summary>Versão de {versaoDoAviso(versao)}</summary><div className="pilha"><p className="suave">Valeu até {quando(trocadoEm)}.</p>
        {cheios.length === 0 ? <p>A escola ainda não tinha escrito nada.</p> : <dl className="usos">{cheios.map(([t, v], i) => <div key={i}><dt>{t}</dt><dd className="linhas">{v}</dd></div>)}</dl>}
        <button type="button" className="elo perigoso" onClick={() => setExcluir(versao)}>Excluir esta versão</button></div></details>; })}</div>)}</Esperar></div></Janela>;
}

/** Muda o primeiro mês e, com ele, os prazos de todas as entregas. */
function Inicio({ s }: { s: Site }) {
  const m = s.projeto.meses[0];
  const f = useForm({ mes: `${m.ano}-${String(m.numero).padStart(2, '0')}` });
  const salvar = useAcao(() => equipe('PUT', '/inicio', f.v));
  return <form className="cartao pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Início salvo. Os prazos mudaram junto.'); })}><h2>Início do projeto</h2><Texto f={f} nome="mes" rotulo="Primeiro mês" type="month" min="2026-12" max="2027-12" dica={`Hoje o cronograma vai de ${periodo(s.projeto.meses)}. Use o mês que estiver no termo de outorga.`} /><div><Enviar f={f}>Salvar início</Enviar></div></form>;
}

function Acessos({ eu }: { eu: number }) {
  const q = useEquipe<Usuario[]>('/usuarios');
  const [novo, setNovo] = useState(false);
  const [aberto, setAberto] = useState<Usuario | null>(null);
  return <section id="acessos" className="cartao pilha"><div className="linha entre"><h2>Quem tem acesso</h2><button className="botao claro menor" onClick={() => setNovo(true)}>Criar acesso</button></div>
    <p className="dica">Cada pessoa usa o próprio acesso. No histórico, quem saiu do projeto aparece pelo número.</p>
    <Esperar q={q}>{(l) => <ul className="lista simples">{l.map((u) => <li key={u.id}><div><strong>{u.nome}</strong><span>{u.apagado ? 'Dados apagados' : `${u.email} · acesso ${u.id}`}</span></div>{u.ativo && u.senhaProvisoria && <Selo tom="amarelo">Senha provisória</Selo>}<Selo tom={u.ativo ? 'verde' : 'cinza'}>{u.ativo ? `${PERFIL[u.perfil]}${u.receptorCodigo ? ` ${u.receptorCodigo}` : ''}` : 'Desligado'}</Selo>{!u.apagado && <button className="botao claro menor" onClick={() => setAberto(u)} aria-label={`Editar o acesso de ${u.nome}`}>Editar</button>}</li>)}</ul>}</Esperar>
    {novo && <NovoAcesso aoFechar={() => setNovo(false)} />}{aberto && <EditarAcesso u={aberto} proprio={aberto.id === eu} aoFechar={() => setAberto(null)} />}</section>;
}

/** A senha aparece uma vez só: o sistema guarda apenas a versão embaralhada. */
const SenhaCriada = ({ nome, senha, aoFechar }: { nome: string; senha: string; aoFechar: () => void }) => <Janela titulo="Senha provisória" aoFechar={aoFechar}><div className="pilha">
  <p>Entregue a <strong>{nome}</strong> em mãos ou por telefone. A senha só serve para entrar e escolher outra.</p><div className="bilhete senha"><strong>{senha}</strong></div>
  <p className="dica">Esta senha não aparece de novo. Se perder, gere outra em Editar.</p><button className="botao" onClick={aoFechar}>Já anotei</button></div></Janela>;

function EditarAcesso({ u, proprio, aoFechar }: { u: Usuario; proprio: boolean; aoFechar: () => void }) {
  const f = useForm({ nome: u.nome, email: u.email });
  const salvar = useAcao(() => equipe('PUT', `/usuarios/${u.id}`, f.v));
  const ativar = useAcao(() => equipe('PUT', `/usuarios/${u.id}/ativo`, { ativo: !u.ativo }));
  const renovar = useAcao(() => equipe<AcessoCriado>('POST', `/usuarios/${u.id}/senha`));
  const apagar = useAcao(() => equipe('DELETE', `/usuarios/${u.id}/dados`));
  const [passo, setPasso] = useState<'senha' | 'ativar' | 'apagar' | null>(null);
  const [senha, setSenha] = useState('');
  const voltar = () => setPasso(null);
  if (senha) return <SenhaCriada nome={u.nome} senha={senha} aoFechar={aoFechar} />;
  if (passo === 'senha') return <Confirmar titulo="Gerar uma senha nova?" texto={<p>A senha atual de <strong>{u.nome}</strong> para de valer e as sessões abertas são encerradas.</p>} botao="Gerar senha" aoFechar={voltar} acao={async () => setSenha((await renovar.mutateAsync()).senhaProvisoria ?? '')} />;
  if (passo === 'ativar') return <Confirmar titulo={u.ativo ? 'Desligar este acesso?' : 'Religar este acesso?'} texto={<p>{u.ativo ? <><strong>{u.nome}</strong> sai na hora e não consegue mais entrar. O que já registrou continua.</> : <><strong>{u.nome}</strong> volta a entrar com a mesma senha.</>}</p>} botao={u.ativo ? 'Desligar' : 'Religar'} aoFechar={aoFechar} acao={async () => { await ativar.mutateAsync(); avisar(u.ativo ? 'Acesso desligado.' : 'Acesso religado.'); }} />;
  if (passo === 'apagar') return <Confirmar perigo titulo="Apagar os dados desta pessoa?" texto={<p>Nome e e-mail de <strong>{u.nome}</strong> serão apagados e não poderão ser recuperados. O histórico passa a mostrar só “acesso {u.id}”. O nome pode continuar em fichas, atividades e relatórios: procure em Dados de uma pessoa.</p>} botao="Apagar dados" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return <Janela titulo={u.nome} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Acesso salvo.'); aoFechar(); })}>
    <p className="suave">{PERFIL[u.perfil]}, acesso {u.id}</p><Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="off" /><Enviar f={f}>Salvar</Enviar>
    {proprio ? <p className="dica">Este é o seu acesso. Para mudar a senha, use Trocar minha senha.</p>
      : <div className="linha">{u.ativo && <button type="button" className="elo" onClick={() => setPasso('senha')}>Gerar senha nova</button>}<button type="button" className="elo" onClick={() => setPasso('ativar')}>{u.ativo ? 'Desligar acesso' : 'Religar acesso'}</button>{!u.ativo && <button type="button" className="elo perigoso" onClick={() => setPasso('apagar')}>Apagar dados</button>}</div>}</form></Janela>;
}

function NovoAcesso({ aoFechar }: { aoFechar: () => void }) {
  const p = useEquipe<Parceiros>('/parceiros');
  const f = useForm({ perfil: 'equipe' as Perfil, nome: '', email: '', receptorId: '' });
  const criar = useAcao((c: object) => equipe<AcessoCriado>('POST', '/usuarios', c));
  const [senha, setSenha] = useState('');
  if (senha) return <SenhaCriada nome={f.v.nome} senha={senha} aoFechar={aoFechar} />;
  return <Janela titulo="Criar acesso" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { const r = await criar.mutateAsync({ ...f.v, receptorId: f.v.receptorId ? Number(f.v.receptorId) : null }); avisar('Acesso criado.'); setSenha(r.senhaProvisoria ?? ''); })}>
    <Escolha f={f} nome="perfil" rotulo="Para quem?" classe="tres" opcoes={[{ valor: 'equipe', titulo: 'Equipe', texto: 'Registra. Vê o contato de ofertas em aberto e de inscritos.' }, { valor: 'coordenacao', titulo: 'Coordenação', texto: 'Vê e decide tudo.' }, { valor: 'receptor', titulo: 'Instituição', texto: 'Só reserva e confirma.' }]} />
    {f.v.perfil === 'receptor' && <Seletor f={f} nome="receptorId" rotulo="Instituição" vazio="Escolha" opcoes={(p.data?.receptores ?? []).filter((r) => r.ativo).map((r) => [String(r.id), `${r.codigo}, ${r.nome}`])} />}
    <Texto f={f} nome="nome" rotulo="Nome" autoComplete="off" /><Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="off" /><p className="dica">O sistema sorteia uma senha provisória e mostra na próxima tela. No primeiro acesso, a pessoa escolhe a dela.</p><Enviar f={f}>Criar acesso</Enviar></form></Janela>;
}

/** Quando alguém pede para ver, corrigir ou apagar os próprios dados. */
function PedidosDeDados() {
  const f = useForm({ texto: '' });
  const [achados, setAchados] = useState<OndeAparece[] | null>(null);
  return <section className="cartao pilha"><h2>Dados de uma pessoa</h2>
    <p className="dica">Alguém pediu para ver, corrigir ou apagar os próprios dados? Primeiro registre o pedido no E-Ouv ou no E-Flow e confira quem é. Depois procure aqui onde a pessoa aparece.</p>
    <form className="pilha" onSubmit={f.enviar(async () => setAchados(await equipe<OndeAparece[]>('POST', '/pessoas/busca', f.v)))}><Texto f={f} nome="texto" rotulo="Nome, telefone ou e-mail" autoComplete="off" /><div><Enviar f={f} classe="claro">Procurar</Enviar></div></form>
    {achados && <div className="pilha curta" role="status"><p><strong>{achados.length === 0 ? 'Nada encontrado.' : plural(achados.length, 'registro encontrado', 'registros encontrados')}</strong></p>
      {achados.length > 0 && <ul className="lista simples">{achados.map((a, n) => <li key={n}><div><strong>{a.onde}</strong><span>{a.registro}: {a.texto}</span></div>{a.caderno && <Selo>{a.caderno === 'teste' ? 'Caderno de teste' : 'Caderno oficial'}</Selo>}{a.link.startsWith('#') ? <a className="elo" href={a.link}>Abrir</a> : a.link && <Link className="elo" to={a.link} onClick={() => { if (a.caderno) trocarCaderno(a.caderno); }}>Abrir</Link>}</li>)}</ul>}
      <p className="dica">A busca não lê textos livres, fotos, PDFs nem fichas em papel. Confira essas partes também.</p></div>}</section>;
}

const QuemFaz = () => <section className="cartao linha entre"><div><h2>Quem faz o projeto</h2><p className="dica">Responsáveis, estagiários e marcas que aparecem no site.</p></div><Link className="botao claro" to="/equipe/quem-faz">Editar equipe</Link></section>;

const Historico = () => <section className="cartao linha entre"><div><h2>Histórico de ações</h2><p className="dica">Quem entrou, o que cada pessoa fez e o que mudou.</p></div><Link className="botao claro" to="/equipe/historico">Ver histórico</Link></section>;

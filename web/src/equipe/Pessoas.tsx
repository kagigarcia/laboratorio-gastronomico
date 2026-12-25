import { CalendarDays, MapPin, Plus, Printer } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { equipe, useAcao, useEquipe } from '../api.ts';
import { BotaoQr, CodigoQr } from '../qrcode.tsx';
import { dia, extenso, hoje, instante, lerG, lerNumero, numero, paraCampo, paraDataHora, plural } from '../formato.ts';
import type { Avaliacao, Estudante, Formacao, Inscricao, MomentoAvaliacao, Oficina, SituacaoOficina } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Esperar, Janela, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';
import { useCoordenacao } from './Moldura.tsx';

const SITUACAO: Record<SituacaoOficina, [string, Tom]> = { planejada: ['Planejada', 'cinza'], aberta: ['Inscrições abertas', 'amarelo'], realizada: ['Realizada', 'cheio'], cancelada: ['Cancelada', 'tomate'] };

export function Oficinas() {
  const q = useEquipe<Formacao>('/formacao');
  const [nova, setNova] = useState(false);
  return (
    <div className="pilha larga"><header className="linha entre"><div><h1>Oficinas</h1><p className="abre">Duas oficinas gratuitas e trinta pessoas diferentes até o fim do projeto.</p></div><button className="botao" onClick={() => setNova(true)}><Plus aria-hidden="true" /> Nova oficina</button></header>
      <Esperar q={q}>{(r) => (r.oficinas.length === 0 ? <Vazio titulo="Nenhuma oficina marcada" /> : <div className="grade">{r.oficinas.map((o) => <Link key={o.id} to={`/equipe/formacao/${o.id}`} className="cartao pilha curta"><Selo tom={SITUACAO[o.situacao][1]}>{SITUACAO[o.situacao][0]}</Selo><h2>{o.titulo}</h2><span className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</span>
        <span>{o.situacao === 'realizada' ? plural(o.inscricoes.filter((i) => i.presente).length, 'pessoa presente', 'pessoas presentes') : o.vagas ? `${o.inscricoes.length} de ${o.vagas} vagas preenchidas` : plural(o.inscricoes.length, 'pessoa inscrita', 'pessoas inscritas')}</span></Link>)}</div>)}</Esperar>
      {nova && <EditarOficina o={null} aoFechar={() => setNova(false)} />}</div>
  );
}

function EditarOficina({ o, aoFechar }: { o: Oficina | null; aoFechar: () => void }) {
  const f = useForm({ titulo: o?.titulo ?? '', descricao: o?.descricao ?? '', data: paraDataHora(o?.data ?? null), local: o?.local ?? 'CEET Vasco Coutinho', vagas: paraCampo(o?.vagas), situacao: o?.situacao ?? 'aberta' as SituacaoOficina });
  const salvar = useAcao((c: object) => equipe(o ? 'PUT' : 'POST', `/oficinas${o ? `/${o.id}` : ''}`, c));
  return (
    <Janela titulo={o ? 'Editar oficina' : 'Nova oficina'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, data: f.v.data ? instante(f.v.data.slice(0, 10), f.v.data.slice(11, 16)) : null, vagas: lerG(f.v.vagas, 'vagas', 'Vagas') }); avisar('Oficina salva.'); aoFechar(); })}>
      <Texto f={f} nome="titulo" rotulo="Título" /><Texto f={f} nome="descricao" rotulo="O que as pessoas vão aprender" area linhas={3} opcional /><div className="dois"><Texto f={f} nome="data" rotulo="Dia e hora" type="datetime-local" /><Texto f={f} nome="vagas" rotulo="Vagas" inputMode="numeric" opcional /></div><Texto f={f} nome="local" rotulo="Local" opcional />
      <Seletor f={f} nome="situacao" rotulo="Situação" dica="A oficina vira “realizada” quando a chamada é salva." opcoes={(['planejada', 'aberta', ...(o?.situacao === 'realizada' ? ['realizada'] : []), 'cancelada'] as SituacaoOficina[]).map((k) => [k, SITUACAO[k][0]])} /><Enviar f={f}>Salvar oficina</Enviar></form></Janela>
  );
}

export function OficinaPagina() {
  const { id } = useParams();
  const q = useEquipe<Formacao>('/formacao');
  return <Esperar q={q}>{(r) => { const o = r.oficinas.find((x) => String(x.id) === id); return o ? <Detalhe key={o.id} o={o} /> : <Vazio titulo="Oficina não encontrada neste caderno"><Link className="botao" to="/equipe/formacao">Ver oficinas</Link></Vazio>; }}</Esperar>;
}

function Detalhe({ o }: { o: Oficina }) {
  const coord = useCoordenacao();
  const [janela, setJanela] = useState<'editar' | 'incluir' | 'apagar' | null>(null);
  const [pessoa, setPessoa] = useState<Inscricao | null>(null);
  const apagarPessoa = useAcao((i: number) => equipe('DELETE', `/inscricoes/${i}/dados`));
  const [marcados, setMarcados] = useState(() => new Set(o.inscricoes.filter((i) => i.presente).map((i) => i.id)));
  const chamada = useAcao(() => equipe('PUT', `/oficinas/${o.id}/presenca`, { presentes: [...marcados] }));
  const apagar = useAcao(() => equipe('DELETE', `/oficinas/${o.id}/contatos`));
  const abriu = !!o.data && paraDataHora(o.data).slice(0, 10) <= hoje() && o.situacao !== 'cancelada';
  const alternar = (id: number) => setMarcados((m) => { const n = new Set(m); if (!n.delete(id)) n.add(id); return n; });
  return (
    <div className="pilha larga"><Voltar para="/equipe/formacao">Oficinas</Voltar>
      <header className="linha entre"><div><Selo tom={SITUACAO[o.situacao][1]}>{SITUACAO[o.situacao][0]}</Selo><h1>{o.titulo}</h1><p className="com-icone"><CalendarDays aria-hidden="true" /> {extenso(o.data)}</p>{o.local && <p className="com-icone"><MapPin aria-hidden="true" /> {o.local}</p>}</div><button className="botao claro" onClick={() => setJanela('editar')}>Editar</button></header>
      <section className="pilha"><div className="linha entre"><h2>{abriu ? 'Chamada' : 'Inscritos'}</h2>{o.situacao !== 'cancelada' && <button className="botao claro menor" onClick={() => setJanela('incluir')}><Plus aria-hidden="true" /> Incluir pessoa</button>}</div>
        <p className="dica">{abriu ? 'Toque em quem veio. A mesma pessoa em duas oficinas conta uma vez.' : 'A chamada abre no dia da oficina.'}</p>
        {o.inscricoes.length === 0 ? <Vazio titulo="Ninguém inscrito ainda" /> : <ul className="chamada">{o.inscricoes.map((i) => <li key={i.id}><label><input type="checkbox" disabled={!abriu} checked={marcados.has(i.id)} onChange={() => alternar(i.id)} /><span><strong>{i.nome}</strong><small>{[i.contato, i.menor && `menor de idade, autorizado por ${i.responsavel}`].filter(Boolean).join(' · ')}</small></span></label>{coord && !i.apagado && <button type="button" className="elo" onClick={() => setPessoa(i)} aria-label={`Apagar os dados de ${i.nome}`}>Apagar dados</button>}</li>)}</ul>}
        {chamada.error && <p className="faixa tomate" role="alert">{chamada.error.message}</p>}
        {abriu && o.inscricoes.length > 0 && <div className="linha"><button className="botao" disabled={chamada.isPending} onClick={() => chamada.mutate(undefined, { onSuccess: () => avisar('Chamada salva.') })}>Salvar chamada ({marcados.size})</button><button className="elo" onClick={() => setMarcados(new Set(o.inscricoes.map((i) => i.id)))}>Marcar todos</button></div>}
        {coord && ['realizada', 'cancelada'].includes(o.situacao) && o.inscricoes.some((i) => i.contato) && <div><button className="elo perigoso" onClick={() => setJanela('apagar')}>Apagar os contatos</button></div>}</section>
      {o.situacao !== 'cancelada' && <Avaliacoes o={o} />}
      <Anexos tipo="oficina" alvo={o.id} titulo="Lista assinada e fotos" dica="Só fotos de quem autorizou o uso da imagem." />
      {janela === 'editar' && <EditarOficina o={o} aoFechar={() => setJanela(null)} />}
      {janela === 'incluir' && <Incluir o={o} aoFechar={() => setJanela(null)} />}
      {pessoa && <Confirmar perigo titulo={`Apagar os dados de ${pessoa.nome}?`} texto={<><p>Nome, contato e responsável saem de <strong>todas as oficinas</strong> deste caderno e não poderão ser recuperados. Onde a pessoa esteve presente, fica só a presença, sem nome, para a conta de participantes continuar certa.</p><p>Se outra pessoa tiver este mesmo nome completo, os dados dela também serão apagados. Listas assinadas e fotos anexadas não mudam: confira e exclua se for o caso.</p></>} botao="Apagar dados" aoFechar={() => setPessoa(null)} acao={async () => { await apagarPessoa.mutateAsync(pessoa.id); avisar('Dados apagados.'); }} />}
      {janela === 'apagar' && <Confirmar perigo titulo="Apagar os contatos?" texto={<p>Telefones e e-mails desta oficina serão apagados e não poderão ser recuperados. A lista de presença continua.</p>} botao="Apagar contatos" aoFechar={() => setJanela(null)} acao={() => apagar.mutateAsync()} />}
    </div>
  );
}

const enderecoAvaliacao = (codigo: string) => `${location.origin}/avaliar/${codigo}`;

function Avaliacoes({ o }: { o: Oficina }) {
  const q = useEquipe<Avaliacao>(`/oficinas/${o.id}/avaliacao`);
  const coord = useCoordenacao();
  const [apagar, setApagar] = useState(false);
  const limpar = useAcao(() => equipe('DELETE', `/oficinas/${o.id}/avaliacao`));
  return (
    <section className="pilha"><h2>Avaliação da turma</h2><p className="dica">Seis perguntas rápidas, iguais no começo e no fim da oficina. Ninguém escreve o nome: o resultado compara a turma, não cada pessoa.</p>
      <Esperar q={q}>{(a) => <>
        <div className="linha"><BotaoQr url={enderecoAvaliacao(a.codigo)} titulo="Avaliação da oficina">Mostrar QR Code</BotaoQr><Link className="botao claro menor" to={`/avaliar/${a.codigo}`}>Responder neste aparelho</Link><Link className="botao claro menor" to={`/equipe/formacao/${o.id}/avaliacao`}><Printer aria-hidden="true" /> Cartaz e papel</Link></div>
        {a.antes.respostas + a.depois.respostas === 0 ? <p>Ainda não há respostas. O questionário abre no dia da oficina.</p> : <>
          <div className="grade">{([['Antes', a.antes], ['Depois', a.depois]] as [string, MomentoAvaliacao][]).map(([t, m]) => <div key={t} className="cartao pilha curta"><h3>{t}</h3>{m.respostas === 0 ? <p>Sem respostas.</p> : <><p className="numero-grande">{numero(m.media)} <small>de {a.total} acertos, em média</small></p><p className="suave">{plural(m.respostas, 'resposta', 'respostas')}. {preparo(m)}</p></>}</div>)}</div>
          <div className="rolar"><table><thead><tr><th>Quem acertou cada pergunta</th><th className="num">Antes</th><th className="num">Depois</th></tr></thead><tbody>{a.perguntas.map((p) => <tr key={p.pergunta}><td>{p.pergunta}</td><td className="num junto">{p.antes} de {a.antes.respostas}</td><td className="num junto">{p.depois} de {a.depois.respostas}</td></tr>)}</tbody></table></div>
          {a.comentarios.length > 0 && <div><h3>O que melhorar</h3><ul className="topicos">{a.comentarios.map((c, i) => <li key={i}>{c}</li>)}</ul></div>}
          {coord && <div><button className="elo perigoso" onClick={() => setApagar(true)}>Apagar todas as respostas</button></div>}
        </>}
        {apagar && <Confirmar perigo titulo="Apagar as respostas?" texto={<p>Use só se alguém respondeu por engano. Todas as {a.antes.respostas + a.depois.respostas} respostas desta oficina serão apagadas e não poderão ser recuperadas.</p>} botao="Apagar respostas" aoFechar={() => setApagar(false)} acao={() => limpar.mutateAsync()} />}
      </>}</Esperar></section>
  );
}
export const preparo = (m: MomentoAvaliacao) => `Sentem-se preparados: ${m.preparados} sim, ${m.emParte} em parte e ${m.aindaNao} ainda não.`;

/** Cartaz com o QR Code e questionário em papel, para quem não usa celular. */
export function FolhaAvaliacao() {
  const { id } = useParams();
  const a = useEquipe<Avaliacao>(`/oficinas/${id}/avaliacao`);
  const formacao = useEquipe<Formacao>('/formacao');
  const o = formacao.data?.oficinas.find((x) => String(x.id) === id);
  return <Esperar q={a}>{(x) => <div className="pilha larga">
    <div className="linha entre nao-imprimir"><Voltar para={`/equipe/formacao/${id}`}>Oficina</Voltar><button className="botao" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir</button></div>
    <article className="folha cartaz"><p className="suave">{o?.titulo}</p><h1>Conte o que você aprendeu</h1><p>Aponte a câmera do celular. São seis perguntas, sem escrever o nome.</p><CodigoQr url={enderecoAvaliacao(x.codigo)} titulo="Avaliação da oficina" /><p className="endereco">{enderecoAvaliacao(x.codigo)}</p></article>
    <article className="folha pilha papel"><header><p className="suave">{o?.titulo}</p><h1>Avaliação da oficina</h1><p>Não escreva seu nome. Marque uma resposta em cada pergunta. Se não souber, tudo bem: marque “Não sei”.</p><p><span className="quadrado" /> Antes da oficina <span className="quadrado" /> Depois da oficina</p></header>
      <ol>{x.questionario.map((p) => <li key={p.id}><strong>{p.texto}</strong><ul>{p.opcoes.map((t) => <li key={t}><span className="quadrado" /> {t}</li>)}</ul></li>)}
        <li><strong>Você se sente preparado para aproveitar melhor os alimentos em casa?</strong><ul><li><span className="quadrado" /> Sim</li><li><span className="quadrado" /> Em parte</li><li><span className="quadrado" /> Ainda não</li></ul></li></ol>
      <p>O que podemos melhorar?</p><p className="pauta" /><p className="pauta" /><p className="suave nao-imprimir">Depois, passe as respostas em “Responder neste aparelho”.</p></article></div>}</Esperar>;
}

function Incluir({ o, aoFechar }: { o: Oficina; aoFechar: () => void }) {
  const f = useForm({ nome: '', contato: '', menor: false, responsavel: '', consentimento: false });
  const salvar = useAcao((c: object) => equipe('POST', `/oficinas/${o.id}/inscricoes`, c));
  return <Janela titulo="Incluir pessoa" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(f.v); avisar(`${f.v.nome} na lista.`); aoFechar(); })}><Texto f={f} nome="nome" rotulo="Nome completo" /><Texto f={f} nome="contato" rotulo="Telefone ou e-mail" opcional /><Marcar f={f} nome="menor">Menor de 18 anos</Marcar>{f.v.menor && <Texto f={f} nome="responsavel" rotulo="Responsável que autoriza" />}<Marcar f={f} nome="consentimento">A pessoa leu o aviso de privacidade e concordou.</Marcar><Enviar f={f}>Incluir</Enviar></form></Janela>;
}

export function Estudantes() {
  const q = useEquipe<Formacao>('/formacao');
  const coord = useCoordenacao();
  const [est, setEst] = useState<Estudante | 'novo' | null>(null);
  const [atividade, setAtividade] = useState(false);
  const [apagar, setApagar] = useState<number | null>(null);
  const excluir = useAcao((id: number) => equipe('DELETE', `/atividades/${id}`));
  const ativos = (r: Formacao) => r.estudantes.filter((e) => !e.apagado);
  return (
    <div className="pilha larga"><header><h1>Estudantes</h1><p className="abre">Quem participa das atividades supervisionadas. A meta é de seis.</p></header>
      <Esperar q={q}>{(r) => <>
        <section className="pilha"><div className="linha entre"><h2>Turma</h2>{coord && <button className="botao claro menor" onClick={() => setEst('novo')}><Plus aria-hidden="true" /> Cadastrar</button>}</div>
          {r.estudantes.length === 0 ? <Vazio titulo="Nenhum estudante cadastrado">{!coord && <p>O cadastro é feito pela coordenação.</p>}</Vazio> : <ul className="lista">{r.estudantes.map((e) => <li key={e.id}><span className="figura">{e.nome[0]}</span><div><strong>{e.nome}</strong><span>{[e.turma, e.bolsista && 'bolsista', plural(e.atividades, 'atividade', 'atividades'), e.notaAntes !== null && `avaliação ${paraCampo(e.notaAntes)} → ${paraCampo(e.notaDepois) || '?'}`].filter(Boolean).join(' · ')}</span></div>{!e.autorizacao && !e.apagado && <Selo tom="amarelo">Falta autorização</Selo>}{coord && !e.apagado && <button className="botao claro menor" onClick={() => setEst(e)} aria-label={`Editar ${e.nome}`}>Editar</button>}</li>)}</ul>}</section>
        <section className="pilha"><div className="linha entre"><h2>Atividades</h2>{ativos(r).length > 0 && <button className="botao menor" onClick={() => setAtividade(true)}><Plus aria-hidden="true" /> Registrar atividade</button>}</div>
          {r.atividades.length === 0 ? <Vazio titulo="Nenhuma atividade registrada" /> : <ul className="lista">{r.atividades.map((a) => <li key={a.id}><span className="figura">{dia(a.data).slice(0, 2)}</span><div><strong>{a.descricao}</strong><span>{dia(a.data)}, com {a.supervisao}. {a.estudantes.join(', ')}</span></div>{coord && <button className="elo perigoso" onClick={() => setApagar(a.id)}>Excluir</button>}</li>)}</ul>}</section>
        {atividade && <NovaAtividade r={r} aoFechar={() => setAtividade(false)} />}
      </>}</Esperar>
      {est && <EditarEstudante e={est === 'novo' ? null : est} aoFechar={() => setEst(null)} />}
      {apagar !== null && <Confirmar perigo titulo="Excluir esta atividade?" texto={<p>O registro será apagado e não poderá ser recuperado.</p>} botao="Excluir atividade" aoFechar={() => setApagar(null)} acao={() => excluir.mutateAsync(apagar)} />}</div>
  );
}

function EditarEstudante({ e, aoFechar }: { e: Estudante | null; aoFechar: () => void }) {
  const f = useForm({ nome: e?.nome ?? '', turma: e?.turma ?? '', bolsista: e?.bolsista ?? false, autorizacao: e?.autorizacao ?? '', notaAntes: paraCampo(e?.notaAntes), notaDepois: paraCampo(e?.notaDepois) });
  const salvar = useAcao((c: object) => equipe(e ? 'PUT' : 'POST', `/estudantes${e ? `/${e.id}` : ''}`, c));
  const apagar = useAcao(() => equipe('DELETE', `/estudantes/${e!.id}/dados`));
  const [apagando, setApagando] = useState(false);
  if (apagando) return <Confirmar perigo titulo={`Apagar os dados de ${e!.nome}?`} texto={<p>Nome, turma e autorização serão apagados e não poderão ser recuperados. As atividades e as notas continuam nas somas, sem dizer de quem são.</p>} botao="Apagar dados" aoFechar={aoFechar} acao={async () => { await apagar.mutateAsync(); avisar('Dados apagados.'); }} />;
  return <Janela titulo={e ? e.nome : 'Cadastrar estudante'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, notaAntes: lerNumero(f.v.notaAntes, 'notaAntes', 'Avaliação antes'), notaDepois: lerNumero(f.v.notaDepois, 'notaDepois', 'Avaliação depois') }); avisar('Estudante salvo.'); aoFechar(); })}>
    <Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="turma" rotulo="Turma" opcional /><Texto f={f} nome="autorizacao" rotulo="Autorização institucional" dica="Onde o documento está guardado. Sem ela, a pessoa não entra em atividades." /><Marcar f={f} nome="bolsista">É bolsista do projeto</Marcar>
    <div className="dois"><Texto f={f} nome="notaAntes" rotulo="Avaliação antes" inputMode="decimal" dica="De 0 a 10." opcional /><Texto f={f} nome="notaDepois" rotulo="Avaliação depois" inputMode="decimal" opcional /></div><Enviar f={f}>Salvar</Enviar>{e && <button type="button" className="elo perigoso" onClick={() => setApagando(true)}>Apagar dados pessoais</button>}</form></Janela>;
}

function NovaAtividade({ r, aoFechar }: { r: Formacao; aoFechar: () => void }) {
  const f = useForm({ data: hoje(), descricao: '', supervisao: '', estudantes: [] as number[] });
  const salvar = useAcao((c: object) => equipe('POST', '/atividades', c));
  return <Janela titulo="Registrar atividade" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, data: f.v.data || null }); avisar('Atividade registrada.'); aoFechar(); })}>
    <Texto f={f} nome="descricao" rotulo="O que foi feito" /><div className="dois"><Texto f={f} nome="data" rotulo="Dia" type="date" max={hoje()} /><Texto f={f} nome="supervisao" rotulo="Quem supervisionou" /></div>
    <fieldset className="pilha curta" data-campo="estudantes" tabIndex={-1}><legend>Quem participou</legend>{r.estudantes.filter((e) => !e.apagado).map((e) => <label key={e.id} className="marcar"><input type="checkbox" checked={f.v.estudantes.includes(e.id)} onChange={(x) => f.mudar('estudantes', x.target.checked ? [...f.v.estudantes, e.id] : f.v.estudantes.filter((i) => i !== e.id))} /><span>{e.nome}</span></label>)}{f.erro?.campo === 'estudantes' && <p className="erro">{f.erro.texto}</p>}</fieldset>
    <Enviar f={f}>Registrar</Enviar></form></Janela>;
}

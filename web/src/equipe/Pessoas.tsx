import { CalendarDays, MapPin, Plus } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { equipe, useAcao, useEquipe } from '../api.ts';
import { dia, extenso, hoje, instante, lerG, lerNumero, paraCampo, paraDataHora, plural } from '../formato.ts';
import type { Estudante, Formacao, Oficina, SituacaoOficina } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Esperar, Janela, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar, type Tom } from '../ui.tsx';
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
        {o.inscricoes.length === 0 ? <Vazio titulo="Ninguém inscrito ainda" /> : <ul className="chamada">{o.inscricoes.map((i) => <li key={i.id}><label><input type="checkbox" disabled={!abriu} checked={marcados.has(i.id)} onChange={() => alternar(i.id)} /><span><strong>{i.nome}</strong><small>{[i.contato, i.menor && `menor de idade, autorizado por ${i.responsavel}`].filter(Boolean).join(' · ')}</small></span></label></li>)}</ul>}
        {chamada.error && <p className="faixa tomate" role="alert">{chamada.error.message}</p>}
        {abriu && o.inscricoes.length > 0 && <div className="linha"><button className="botao" disabled={chamada.isPending} onClick={() => chamada.mutate(undefined, { onSuccess: () => avisar('Chamada salva.') })}>Salvar chamada ({marcados.size})</button><button className="elo" onClick={() => setMarcados(new Set(o.inscricoes.map((i) => i.id)))}>Marcar todos</button></div>}
        {coord && ['realizada', 'cancelada'].includes(o.situacao) && o.inscricoes.some((i) => i.contato) && <div><button className="elo perigoso" onClick={() => setJanela('apagar')}>Apagar os contatos</button></div>}</section>
      {janela === 'editar' && <EditarOficina o={o} aoFechar={() => setJanela(null)} />}
      {janela === 'incluir' && <Incluir o={o} aoFechar={() => setJanela(null)} />}
      {janela === 'apagar' && <Confirmar perigo titulo="Apagar os contatos?" texto={<p>Telefones e e-mails desta oficina serão apagados e não poderão ser recuperados. A lista de presença continua.</p>} botao="Apagar contatos" aoFechar={() => setJanela(null)} acao={() => apagar.mutateAsync()} />}
    </div>
  );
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
  return (
    <div className="pilha larga"><header><h1>Estudantes</h1><p className="abre">Quem participa das atividades supervisionadas. A meta é de seis.</p></header>
      <Esperar q={q}>{(r) => <>
        <section className="pilha"><div className="linha entre"><h2>Turma</h2>{coord && <button className="botao claro menor" onClick={() => setEst('novo')}><Plus aria-hidden="true" /> Cadastrar</button>}</div>
          {r.estudantes.length === 0 ? <Vazio titulo="Nenhum estudante cadastrado">{!coord && <p>O cadastro é feito pela coordenação.</p>}</Vazio> : <ul className="lista">{r.estudantes.map((e) => <li key={e.id}><span className="figura">{e.nome[0]}</span><div><strong>{e.nome}</strong><span>{[e.turma, e.bolsista && 'bolsista', plural(e.atividades, 'atividade', 'atividades'), e.notaAntes !== null && `avaliação ${paraCampo(e.notaAntes)} → ${paraCampo(e.notaDepois) || '?'}`].filter(Boolean).join(' · ')}</span></div>{!e.autorizacao && <Selo tom="amarelo">Falta autorização</Selo>}{coord && <button className="botao claro menor" onClick={() => setEst(e)} aria-label={`Editar ${e.nome}`}>Editar</button>}</li>)}</ul>}</section>
        <section className="pilha"><div className="linha entre"><h2>Atividades</h2>{r.estudantes.length > 0 && <button className="botao menor" onClick={() => setAtividade(true)}><Plus aria-hidden="true" /> Registrar atividade</button>}</div>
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
  return <Janela titulo={e ? e.nome : 'Cadastrar estudante'} aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, notaAntes: lerNumero(f.v.notaAntes, 'notaAntes', 'Avaliação antes'), notaDepois: lerNumero(f.v.notaDepois, 'notaDepois', 'Avaliação depois') }); avisar('Estudante salvo.'); aoFechar(); })}>
    <Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="turma" rotulo="Turma" opcional /><Texto f={f} nome="autorizacao" rotulo="Autorização institucional" dica="Onde o documento está guardado. Sem ela, a pessoa não entra em atividades." /><Marcar f={f} nome="bolsista">É bolsista do projeto</Marcar>
    <div className="dois"><Texto f={f} nome="notaAntes" rotulo="Avaliação antes" inputMode="decimal" dica="De 0 a 10." opcional /><Texto f={f} nome="notaDepois" rotulo="Avaliação depois" inputMode="decimal" opcional /></div><Enviar f={f}>Salvar</Enviar></form></Janela>;
}

function NovaAtividade({ r, aoFechar }: { r: Formacao; aoFechar: () => void }) {
  const f = useForm({ data: hoje(), descricao: '', supervisao: '', estudantes: [] as number[] });
  const salvar = useAcao((c: object) => equipe('POST', '/atividades', c));
  return <Janela titulo="Registrar atividade" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync({ ...f.v, data: f.v.data || null }); avisar('Atividade registrada.'); aoFechar(); })}>
    <Texto f={f} nome="descricao" rotulo="O que foi feito" /><div className="dois"><Texto f={f} nome="data" rotulo="Dia" type="date" max={hoje()} /><Texto f={f} nome="supervisao" rotulo="Quem supervisionou" /></div>
    <fieldset className="pilha curta" data-campo="estudantes" tabIndex={-1}><legend>Quem participou</legend>{r.estudantes.map((e) => <label key={e.id} className="marcar"><input type="checkbox" checked={f.v.estudantes.includes(e.id)} onChange={(x) => f.mudar('estudantes', x.target.checked ? [...f.v.estudantes, e.id] : f.v.estudantes.filter((i) => i !== e.id))} /><span>{e.nome}</span></label>)}{f.erro?.campo === 'estudantes' && <p className="erro">{f.erro.texto}</p>}</fieldset>
    <Enviar f={f}>Registrar</Enviar></form></Janela>;
}

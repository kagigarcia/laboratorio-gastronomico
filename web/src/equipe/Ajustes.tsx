import { Check, Circle } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { equipe, pedir, useAcao, useEquipe, useSite } from '../api.ts';
import { dia, hora } from '../formato.ts';
import { sair } from '../publico/Receber.tsx';
import type { Auditoria, Painel, Parceiros, Perfil, Site, Usuario } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Escolha, Esperar, Janela, Seletor, Selo, Texto, useForm } from '../ui.tsx';

const PERFIL: Record<Perfil, string> = { coordenacao: 'Coordenação', equipe: 'Equipe', receptor: 'Instituição' };

export function Ajustes() {
  const { data: s } = useSite();
  const ir = useNavigate();
  return <div className="pilha larga"><header className="linha entre"><h1>Ajustes</h1><button className="botao claro" onClick={() => void sair().then(() => ir('/'))}>Sair do sistema</button></header>
    {s?.usuario?.perfil === 'coordenacao' && <><Operacao s={s} /><Contato atual={s.contato} /><Acessos eu={s.usuario.id} /></>}<Senha />{s?.usuario?.perfil === 'coordenacao' && <Historico />}</div>;
}

function Operacao({ s }: { s: Site }) {
  const q = useEquipe<Painel>('/painel');
  const [abrir, setAbrir] = useState(false);
  const mudar = useAcao((modo: string) => equipe('PUT', '/modo', { modo }));
  const real = s.modo === 'real';
  return <section className="cartao pilha"><div className="linha entre"><h2>Doações reais</h2><Selo tom={real ? 'cheio' : 'amarelo'}>{real ? 'Em operação' : 'Fase de teste'}</Selo></div>
    <Esperar q={q}>{(p) => { const itens = [{ id: 'contato', titulo: 'Contato no aviso de privacidade', ok: !!s.contato }, ...p.entregas.filter((e) => e.libera).map((e) => ({ id: e.id, titulo: e.titulo, ok: e.situacao === 'concluida' }))]; const pronto = itens.every((i) => i.ok);
      return <>{!real && <><p>Antes de buscar o primeiro alimento de verdade, falta cumprir:</p><ul className="conferir">{itens.map((i) => <li key={i.id} className={i.ok ? 'ok' : ''}>{i.ok ? <Check aria-label="Feito" /> : <Circle aria-label="Falta" />} {i.id === 'contato' || i.ok ? i.titulo : <Link to={`/equipe/cronograma?abrir=${i.id}`}>{i.titulo}</Link>}</li>)}</ul></>}
        <div><button className={`botao ${real ? 'claro' : ''}`} disabled={!real && !pronto} onClick={() => setAbrir(true)}>{real ? 'Voltar para a fase de teste' : 'Começar a receber doações reais'}</button></div></>; }}</Esperar>
    {abrir && <Confirmar titulo={real ? 'Voltar para a fase de teste?' : 'Começar as doações reais?'} texto={<p>{real ? 'As ofertas feitas no site voltam a cair no caderno de teste. O que já foi registrado no oficial continua lá.' : 'A partir de agora, as ofertas feitas no site são de verdade e caem no caderno oficial.'}</p>} botao={real ? 'Voltar para teste' : 'Começar'} aoFechar={() => setAbrir(false)} acao={async () => { await mudar.mutateAsync(real ? 'demonstracao' : 'real'); }} />}</section>;
}

function Contato({ atual }: { atual: string | null }) {
  const f = useForm({ contato: atual ?? '' });
  const salvar = useAcao(() => equipe('PUT', '/contato', f.v));
  return <form className="cartao pilha" onSubmit={f.enviar(async () => { await salvar.mutateAsync(); avisar('Contato salvo.'); })}><h2>Contato do projeto</h2><Texto f={f} nome="contato" rotulo="Telefone, e-mail ou setor" dica="Aparece no aviso de privacidade e para instituições interessadas." /><div><Enviar f={f}>Salvar contato</Enviar></div></form>;
}

function Acessos({ eu }: { eu: number }) {
  const q = useEquipe<Usuario[]>('/usuarios');
  const [novo, setNovo] = useState(false);
  const ativar = useAcao((u: Usuario) => equipe('PUT', `/usuarios/${u.id}/ativo`, { ativo: !u.ativo }));
  return <section className="cartao pilha"><div className="linha entre"><h2>Quem tem acesso</h2><button className="botao claro menor" onClick={() => setNovo(true)}>Criar acesso</button></div>
    <Esperar q={q}>{(l) => <ul className="lista simples">{l.map((u) => <li key={u.id}><div><strong>{u.nome}</strong><span>{u.email}</span></div><Selo tom={u.ativo ? 'verde' : 'cinza'}>{u.ativo ? `${PERFIL[u.perfil]}${u.receptorCodigo ? ` ${u.receptorCodigo}` : ''}` : 'Desligado'}</Selo>{u.id !== eu && <button className="elo" disabled={ativar.isPending} onClick={() => ativar.mutate(u)} aria-label={`${u.ativo ? 'Desligar' : 'Religar'} acesso de ${u.nome}`}>{u.ativo ? 'Desligar' : 'Religar'}</button>}</li>)}</ul>}</Esperar>{novo && <NovoAcesso aoFechar={() => setNovo(false)} />}</section>;
}

function NovoAcesso({ aoFechar }: { aoFechar: () => void }) {
  const p = useEquipe<Parceiros>('/parceiros');
  const f = useForm({ perfil: 'equipe' as Perfil, nome: '', email: '', senha: '', receptorId: '' });
  const criar = useAcao((c: object) => equipe('POST', '/usuarios', c));
  return <Janela titulo="Criar acesso" aoFechar={aoFechar}><form className="pilha" onSubmit={f.enviar(async () => { await criar.mutateAsync({ ...f.v, receptorId: f.v.receptorId ? Number(f.v.receptorId) : null }); avisar('Acesso criado.'); aoFechar(); })}>
    <Escolha f={f} nome="perfil" rotulo="Para quem?" classe="tres" opcoes={[{ valor: 'equipe', titulo: 'Equipe', texto: 'Registra, sem ver contatos.' }, { valor: 'coordenacao', titulo: 'Coordenação', texto: 'Vê e decide tudo.' }, { valor: 'receptor', titulo: 'Instituição', texto: 'Só reserva e confirma.' }]} />
    {f.v.perfil === 'receptor' && <Seletor f={f} nome="receptorId" rotulo="Instituição" vazio="Escolha" opcoes={(p.data?.receptores ?? []).map((r) => [String(r.id), `${r.codigo}, ${r.nome}`])} />}
    <Texto f={f} nome="nome" rotulo="Nome" /><Texto f={f} nome="email" rotulo="E-mail" type="email" autoComplete="off" /><Texto f={f} nome="senha" rotulo="Senha inicial" type="password" autoComplete="new-password" dica="Pelo menos 10 caracteres. A pessoa pode trocar depois, em Ajustes." /><Enviar f={f}>Criar acesso</Enviar></form></Janela>;
}

function Senha() {
  const f = useForm({ atual: '', nova: '' });
  return <form className="cartao pilha" onSubmit={f.enviar(async () => { await pedir('PUT', '/api/sessao/senha', f.v); f.definir(() => ({ atual: '', nova: '' })); avisar('Senha trocada.'); })}><h2>Trocar minha senha</h2><div className="dois"><Texto f={f} nome="atual" rotulo="Senha atual" type="password" autoComplete="current-password" /><Texto f={f} nome="nova" rotulo="Senha nova" type="password" autoComplete="new-password" dica="Pelo menos 10 caracteres." /></div><div><Enviar f={f}>Trocar senha</Enviar></div></form>;
}

function Historico() {
  const q = useEquipe<Auditoria[]>('/auditoria');
  return <details className="cartao"><summary>Histórico de ações</summary><Esperar q={q}>{(l) => <div className="rolar"><table><thead><tr><th>Quando</th><th>Quem</th><th>O quê</th></tr></thead><tbody>{l.map((a, i) => <tr key={i}><td>{dia(a.quando)}, {hora(a.quando)}</td><td>{a.quem ?? 'Sistema'}</td><td>{a.acao}{a.alvo && `: ${a.alvo}`}</td></tr>)}</tbody></table></div>}</Esperar></details>;
}

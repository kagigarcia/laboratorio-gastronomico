import { useQuery } from '@tanstack/react-query';
import { Clock, MapPin } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';
import { consultas, pedir, sair, useAcao, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { dia, kg, kgParaCampo, lerKg, quando } from '../formato.ts';
import type { AreaReceptor, LoteReceptor, Sessao } from '../tipos.ts';
import { ContaOficial } from '../oficial.tsx';
import { EscolherSenha, TrocarSenha } from '../senha.tsx';
import { avisar, Balanca, Confirmar, Enviar, Esperar, Janela, Selo, Texto, useForm, Vazio } from '../ui.tsx';

export function Receber() {
  const site = useSite();
  const u = site.data?.usuario;
  if (u?.perfil === 'receptor' && u.senhaProvisoria) return <EscolherSenha u={u} />;
  return <div className="pagina pilha larga"><Esperar q={site}>{(s) => (s.usuario?.perfil === 'receptor' ? <Area u={s.usuario} /> : <Convite contato={s.privacidade.contato} />)}</Esperar></div>;
}

function Convite({ contato }: { contato: string | null }) {
  return <>
    <header><h1>Sua instituição pode receber</h1><p className="abre">Alimentos frescos, já pesados e aprovados na triagem, para retirar sem custo.</p></header>
    <section className="pilha"><h2>O que a lei pede</h2><p>Para receber doações, a instituição precisa ter um responsável técnico com registro profissional (Lei nº 15.224/2025, art. 14) e assinar um termo de anuência com o projeto.</p></section>
    <section className="pilha"><h2>Como participar</h2><ol className="perguntas"><li><h3>Fale com a coordenação</h3><p>{contato ?? 'O contato será publicado aqui antes do início da operação real.'}</p></li><li><h3>Assine o termo</h3><p>Informe o responsável técnico e quanto consegue retirar por vez.</p></li><li><h3>Reserve pelo celular</h3><p>Você recebe um acesso, escolhe o lote e confirma o peso na retirada.</p></li></ol></section>
    <Link className="botao" to="/entrar">Já tenho acesso</Link>
  </>;
}

function Area({ u }: { u: Sessao }) {
  const q = useQuery({ queryKey: ['receptor'], queryFn: () => pedir<AreaReceptor>('GET', '/api/receptor'), refetchInterval: 30_000 });
  const [confirmar, setConfirmar] = useState<LoteReceptor | null>(null);
  const [desistir, setDesistir] = useState<LoteReceptor | null>(null);
  const reservar = useAcao((l: LoteReceptor) => pedir('POST', `/api/receptor/lotes/${l.id}/reserva`));
  return <Esperar q={q}>{(r) => <>
    <header className="linha entre"><div><h1>{r.nome}</h1><p className="abre">{r.totalRecebidoG > 0 ? `Vocês já receberam ${kg(r.totalRecebidoG)}.` : 'Bem-vindos à Rede Solidária.'}</p></div><button className="elo" onClick={() => void sair()}>Sair</button></header>
    {!r.apto && <p className="faixa amarelo">Falta completar o cadastro (termo de anuência e responsável técnico) para liberar as reservas. Fale com a coordenação.</p>}
    {reservar.error && <p className="faixa tomate" role="alert">{reservar.error.message}</p>}
    {r.reservados.length > 0 && <section className="pilha"><h2>Para retirar</h2><div className="grade">{r.reservados.map((l) => <Lote key={l.id} l={l} destaque><div className="linha"><button className="botao" onClick={() => setConfirmar(l)}>Já retirei</button><button className="elo" onClick={() => setDesistir(l)}>Desistir</button></div></Lote>)}</div></section>}
    <section className="pilha"><h2>Disponíveis agora</h2>{r.disponiveis.length === 0 ? <Vazio titulo="Nada disponível no momento" figura={<Horti tipo="caixote" />}><p>A lista se atualiza sozinha quando um lote passa na triagem.</p></Vazio>
      : <div className="grade">{r.disponiveis.map((l) => <Lote key={l.id} l={l}><button className="botao" disabled={reservar.isPending} onClick={() => reservar.mutate(l, { onSuccess: () => avisar(`${l.alimento} reservado para vocês.`) })}>Reservar</button></Lote>)}</div>}</section>
    <ContaOficial />
    {r.recebidos.length > 0 && <section className="pilha"><h2>Já recebidos</h2><ul className="lista">{r.recebidos.map((l) => <li key={l.id}><Horti tipo={desenhoDe(l.alimento)} /><div><strong>{l.alimento}, {kg(l.entregueG)}</strong><span>{l.codigo}, em {dia(l.confirmadoEm)}</span></div><Selo tom="verde">Confirmado</Selo></li>)}</ul></section>}
    <TrocarSenha u={u} />
    {confirmar && <ConfirmarPeso l={confirmar} aoFechar={() => setConfirmar(null)} />}
    {desistir && <Confirmar titulo="Desistir desta reserva?" texto={<p>{desistir.alimento} volta para a lista e outra instituição pode reservar.</p>} botao="Desistir da reserva" aoFechar={() => setDesistir(null)} acao={async () => { await pedir('DELETE', `/api/receptor/lotes/${desistir.id}/reserva`); await consultas.invalidateQueries({ queryKey: ['receptor'] }); }} />}
  </>}</Esperar>;
}

const Lote = ({ l, children, destaque }: { l: LoteReceptor; children: React.ReactNode; destaque?: boolean }) => (
  <article className={`cartao lote-r ${destaque ? 'destaque' : ''}`}><Horti tipo={desenhoDe(l.alimento)} /><div className="pilha curta"><h3>{l.alimento}, {kg(l.aprovadoG)}</h3>
    <p className="com-icone"><Clock aria-hidden="true" /> {l.vencido ? 'Prazo vencido: ' : 'Até '}{quando(l.retirarAte)}</p><p className="com-icone"><MapPin aria-hidden="true" /> {l.pontoRetirada}</p><p className="suave">{l.codigo}, aprovado na triagem</p>{children}</div></article>
);

function ConfirmarPeso({ l, aoFechar }: { l: LoteReceptor; aoFechar: () => void }) {
  const f = useForm({ recebidoG: kgParaCampo(l.aprovadoG), divergencia: '' });
  const diferente = f.v.recebidoG.trim() !== kgParaCampo(l.aprovadoG);
  return (
    <Janela titulo={`Quanto chegou de ${l.alimento.toLowerCase()}?`} aoFechar={aoFechar}>
      <form className="pilha" onSubmit={f.enviar(async () => {
        await pedir('POST', `/api/receptor/lotes/${l.id}/confirmacao`, { recebidoG: lerKg(f.v.recebidoG, 'recebidoG', 'Peso recebido'), divergencia: diferente ? f.v.divergencia : null });
        await consultas.invalidateQueries({ queryKey: ['receptor'] }); avisar('Recebimento confirmado. Obrigado!'); aoFechar();
      })}>
        <Balanca f={f} nome="recebidoG" rotulo="Peso na balança de vocês" dica={`A triagem aprovou ${kg(l.aprovadoG)}.`} />
        {diferente && <Texto f={f} nome="divergencia" rotulo="Por que o peso é diferente?" />}
        <p className="suave">Esta confirmação é o comprovante da doação e só pode ser feita uma vez.</p>
        <Enviar f={f}>Confirmar recebimento</Enviar>
      </form>
    </Janela>
  );
}

import { Check, CookingPot, HandHeart, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, Navigate, useNavigate, useParams } from 'react-router';
import { equipe, useAcao, useEquipe, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { kg, lerKg, paraCampo } from '../formato.ts';
import type { Criterio, Destino, Lote } from '../tipos.ts';
import { avisar, Enviar, ErroGeral, Escolha, Esperar, Prazo, Seletor, Texto, useForm, Voltar } from '../ui.tsx';

/** Triagem guiada: separar, responder cinco perguntas, escolher o destino. */
export function Triagem() {
  const { id } = useParams();
  const q = useEquipe<Lote>(`/lotes/${id}`);
  const { data: s } = useSite();
  const [terminou, setTerminou] = useState(false);
  return <Esperar q={q}>{(l) => (l.situacao !== 'emTriagem' && !terminou ? <Navigate to={`/equipe/lotes/${l.id}`} replace /> : s ? <Guia key={l.id} l={l} criterios={s.projeto.criterios} ponto={s.projeto.instituicao} aoTerminar={() => setTerminou(true)} /> : null)}</Esperar>;
}

function Guia({ l, criterios, ponto, aoTerminar }: { l: Lote; criterios: Criterio[]; ponto: string; aoTerminar: () => void }) {
  const ir = useNavigate();
  const [passo, setPasso] = useState<'separar' | 'perguntas' | 'destino' | 'tudo-fora'>('separar');
  const [respostas, setRespostas] = useState<string[]>([]);
  // O “Não” escreve um motivo por cima. Se foi engano, “Voltar” devolve o que a pessoa tinha escrito.
  const [motivoAntes, setMotivoAntes] = useState('');
  const f = useForm({ recusado: '0', motivoRecusa: '', destinoRecusa: 'Compostagem', destino: '' as Destino | '', pontoRetirada: ponto, retirarAte: '' });
  const salvar = useAcao((c: object) => equipe<Lote>('POST', `/lotes/${l.id}/triagem`, c));
  const recusadoG = (() => { try { return lerKg(f.v.recusado, 'recusado', 'Peso separado') ?? 0; } catch { return 0; } })();
  const aprovadoG = l.recebidoG - recusadoG;
  const pergunta = criterios[respostas.length];
  // Com chaves: nos navegadores novos, scrollTo devolve uma promessa, e o React a trataria como função de limpeza.
  useEffect(() => { window.scrollTo(0, 0); }, [passo]);

  const separar = () => {
    let g: number;
    try { g = lerKg(f.v.recusado, 'recusado', 'Peso separado') ?? 0; } catch (e) { f.falhar({ campo: 'recusado', texto: (e as Error).message }); return; }
    if (g > l.recebidoG) return f.falhar({ campo: 'recusado', texto: `O lote tem ${kg(l.recebidoG)}.` });
    if (g > 0 && !f.v.motivoRecusa.trim()) return f.falhar({ campo: 'motivoRecusa', texto: 'Diga o que havia de errado.' });
    f.falhar(null);
    setPasso(g === l.recebidoG ? 'tudo-fora' : 'perguntas');
  };
  const gravar = (tudoFora: boolean) => f.enviar(async () => {
    if (!tudoFora && f.v.destino === 'doacao' && !f.v.retirarAte) return f.falhar({ campo: 'retirarAte', texto: 'Escolha até quando dá para retirar.' });
    aoTerminar();
    await salvar.mutateAsync({
      criterios: respostas, aprovadoG: tudoFora ? 0 : aprovadoG, recusadoG: tudoFora ? l.recebidoG : recusadoG, motivoRecusa: f.v.motivoRecusa || null, destinoRecusa: f.v.destinoRecusa || null,
      destino: tudoFora ? null : f.v.destino || null, pontoRetirada: f.v.pontoRetirada, retirarAte: f.v.retirarAte || null,
    });
    avisar(tudoFora ? `${l.codigo} recusado.` : `${kg(aprovadoG)} aprovados.`);
    await ir(`/equipe/lotes/${l.id}`, { replace: true });
  });
  const oQueFoi = <Seletor f={f} nome="destinoRecusa" rotulo="Para onde vai o que foi separado?" opcoes={['Compostagem', 'Alimentação animal', 'Descarte'].map((x) => [x, x])} />;

  return (
    <div className="triagem">
      <Voltar para={`/equipe/lotes/${l.id}`}>{l.codigo}</Voltar>
      <div className="linha"><Horti tipo={desenhoDe(l.alimento)} /><p><strong>{l.alimento}</strong><br />{kg(l.recebidoG)} na balança</p></div>
      {passo === 'separar' && (
        <form className="pilha larga" onSubmit={(e) => { e.preventDefault(); separar(); }}>
          <h1>Primeiro, separe o que está ruim</h1>
          <p className="abre">Tire o que tem mofo, está podre ou com cheiro estranho, e pese.</p>
          <div className="separador">
            <input type="range" min={0} max={l.recebidoG} step={100} value={recusadoG} aria-label="Peso separado" aria-valuetext={`${kg(recusadoG)} separados`} onChange={(e) => f.mudar('recusado', paraCampo(Number(e.target.value) / 1000))} style={{ '--p': `${(recusadoG / l.recebidoG) * 100}%` } as React.CSSProperties} />
            <div className="dois"><Texto f={f} nome="recusado" rotulo="Separado" unidade="kg" /><div className="campo"><span className="rotulo">Aproveitável</span><output>{kg(Math.max(0, aprovadoG))}</output></div></div>
          </div>
          {recusadoG > 0 && <><Texto f={f} nome="motivoRecusa" rotulo="O que havia de errado?" /><div className="fichas">{['partes com mofo', 'podridão', 'amassados', 'rachaduras'].map((m) => <button type="button" key={m} onClick={() => f.mudar('motivoRecusa', m)}>{m}</button>)}</div>{oQueFoi}</>}
          <button className="botao grande">{recusadoG === 0 ? 'Está tudo bom, continuar' : 'Continuar'}</button>
        </form>
      )}
      {passo === 'perguntas' && pergunta && (
        <section className="pergunta" key={pergunta.id} aria-live="polite">
          <p className="suave">Pergunta {respostas.length + 1} de {criterios.length}, sobre os {kg(aprovadoG)} aproveitáveis</p>
          <h1>{pergunta.pergunta}</h1>
          <div className="sim-nao">
            <button className="sim" onClick={() => { const r = [...respostas, pergunta.id]; setRespostas(r); if (r.length === criterios.length) setPasso('destino'); }}><Check aria-hidden="true" /> Sim</button>
            <button className="nao" onClick={() => { setMotivoAntes(f.v.motivoRecusa); f.mudar('motivoRecusa', `${pergunta.nome}: não atendido`); setPasso('tudo-fora'); }}><X aria-hidden="true" /> Não</button>
          </div>
          <ol className="pontos" aria-hidden="true">{criterios.map((c, i) => <li key={c.id} className={i < respostas.length ? 'feito' : i === respostas.length ? 'e' : ''} />)}</ol>
          <button className="elo" onClick={() => (respostas.length ? setRespostas(respostas.slice(0, -1)) : setPasso('separar'))}>Voltar</button>
        </section>
      )}
      {passo === 'destino' && (
        <form className="pilha larga" onSubmit={gravar(false)}>
          <h1>Para onde vão os {kg(aprovadoG)}?</h1>
          <Escolha f={f} nome="destino" rotulo={<span className="so-leitor">Destino</span>} classe="dois-grandes" opcoes={[
            { valor: 'doacao', titulo: 'Doar', texto: 'Uma instituição reserva, retira e confirma o peso.', figura: <HandHeart aria-hidden="true" /> },
            { valor: 'pedagogico', titulo: 'Usar na cozinha', texto: 'Vira aula e ensaio do laboratório. Não volta para doação.', figura: <CookingPot aria-hidden="true" /> }]} />
          {f.v.destino === 'doacao' && <><Texto f={f} nome="pontoRetirada" rotulo="Onde retirar" /><Prazo f={f} nome="retirarAte" rotulo="Até quando?" /></>}
          <div className="acoes fim"><button type="button" className="botao claro grande" onClick={() => { setRespostas([]); setPasso('perguntas'); }}>Voltar</button>{f.v.destino ? <Enviar f={f} classe="grande">Concluir triagem</Enviar> : <ErroGeral f={f} />}</div>
        </form>
      )}
      {passo === 'tudo-fora' && (
        <form className="pilha larga" onSubmit={gravar(true)}>
          <h1>Este lote não pode ser aproveitado</h1>
          <p className="abre">{respostas.length < criterios.length && recusadoG < l.recebidoG ? 'Uma das cinco condições de segurança não foi atendida.' : 'Todo o peso foi separado como impróprio.'} Os {kg(l.recebidoG)} ficam registrados como recusados.</p>
          <Texto f={f} nome="motivoRecusa" rotulo="Motivo" />{oQueFoi}
          <div className="acoes fim"><button type="button" className="botao claro grande" onClick={() => { if (recusadoG === l.recebidoG) return setPasso('separar'); f.mudar('motivoRecusa', motivoAntes); setPasso('perguntas'); }}>Voltar</button><Enviar f={f} classe="grande perigo">Recusar o lote</Enviar></div>
        </form>
      )}
      <p className="suave rodape-triagem">Em dúvida, não aproveite. <Link to="/aprender" target="_blank">Ver orientações</Link></p>
    </div>
  );
}

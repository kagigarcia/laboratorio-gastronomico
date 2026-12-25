import { Check, Copy } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Link } from 'react-router';
import { pedir, useSite } from '../api.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CONDICAO, kg, lerKg, quando } from '../formato.ts';
import type { Condicao } from '../tipos.ts';
import { avisar, Balanca, Enviar, ErroGeral, Escolha, Marcar, Prazo, Texto, useForm, type Form } from '../ui.tsx';

const COMUNS = ['Banana', 'Tomate', 'Mamão', 'Cenoura', 'Chuchu', 'Abóbora', 'Batata', 'Alface', 'Pimentão', 'Berinjela'];
const PASSOS = ['O alimento', 'Quanto e até quando', 'Onde buscar', 'Conferir'];
/** Em qual passo fica cada campo, para voltar ao lugar certo quando a API recusa algo. */
const LUGAR: Record<string, number> = { alimento: 0, condicao: 0, quantidade: 1, quantidadeG: 1, retirarAte: 1, local: 2, nome: 2, contato: 2, consentimento: 3 };

interface Dados { alimento: string; condicao: Condicao | ''; quantidade: string; retirarAte: string; local: string; nome: string; contato: string; consentimento: boolean; passo: number; codigo: string; protocolo: string }
const VAZIO: Dados = { alimento: '', condicao: '', quantidade: '', retirarAte: '', local: '', nome: '', contato: '', consentimento: false, passo: 0, codigo: '', protocolo: '' };

export function Doar() {
  const { data: site } = useSite();
  const f = useForm<Dados>(VAZIO);
  const { v } = f;
  const titulo = useRef<HTMLHeadingElement>(null);
  const primeira = useRef(true);
  useEffect(() => { if (primeira.current) { primeira.current = false; return; } titulo.current?.focus(); window.scrollTo({ top: 0 }); }, [v.passo, v.codigo]);
  // Quando a API recusa um campo de outro passo, volta até ele.
  useEffect(() => { const p = LUGAR[f.erro?.campo ?? '']; if (p !== undefined && p !== v.passo) f.definir((x) => ({ ...x, passo: p })); }, [f.erro]);

  const conferir = (): { campo: string; texto: string } | null => {
    if (v.passo === 0) return !v.alimento.trim() ? { campo: 'alimento', texto: 'Escolha um desenho ou escreva o nome.' } : !v.condicao ? { campo: 'condicao', texto: 'Escolha a opção mais parecida.' } : null;
    if (v.passo === 1) {
      let g: number | null;
      try { g = lerKg(v.quantidade, 'quantidade', 'Quantidade'); } catch (e) { return { campo: 'quantidade', texto: (e as Error).message }; }
      return !g ? { campo: 'quantidade', texto: 'Informe o peso. Pode ser aproximado.' } : !v.retirarAte ? { campo: 'retirarAte', texto: 'Escolha até quando dá para retirar.' } : null;
    }
    if (v.passo === 2) return !v.local.trim() ? { campo: 'local', texto: 'Diga onde a equipe deve buscar.' } : !v.nome.trim() ? { campo: 'nome', texto: 'Como podemos chamar você?' } : !v.contato.trim() ? { campo: 'contato', texto: 'Precisamos de um telefone ou e-mail.' } : null;
    return null;
  };
  const seguir = () => { const e = conferir(); f.falhar(e); if (!e) f.mudar('passo', v.passo + 1); };
  const enviar = f.enviar(async () => {
    const r = await pedir<{ protocolo: string; acompanhamento: string }>('POST', '/api/ofertas', {
      alimento: v.alimento, condicao: v.condicao, quantidadeG: lerKg(v.quantidade, 'quantidade', 'Quantidade'), retirarAte: v.retirarAte, local: v.local, nome: v.nome, contato: v.contato, consentimento: v.consentimento,
    });
    f.definir((x) => ({ ...x, codigo: r.acompanhamento, protocolo: r.protocolo }));
  });

  if (v.codigo) return <Pronto v={v} titulo={titulo} recomecar={() => f.definir(() => ({ ...VAZIO, nome: v.nome, contato: v.contato, local: v.local }))} />;
  return (
    <div className="assistente">
      <ol className="passos" aria-label="Etapas">{PASSOS.map((p, i) => <li key={p} className={i < v.passo ? 'feito' : ''} aria-current={i === v.passo ? 'step' : undefined}><span>{p}</span></li>)}</ol>
      {site?.modo === 'demonstracao' && <p className="faixa amarelo">O projeto está em fase de teste. Pode experimentar: ninguém vai buscar o alimento ainda.</p>}
      <form className="pilha larga" onSubmit={v.passo === 3 ? enviar : (e) => { e.preventDefault(); seguir(); }}>
        {v.passo === 0 && <Alimento f={f} titulo={titulo} />}
        {v.passo === 1 && <>
          <h1 ref={titulo} tabIndex={-1}>Quanto você tem de {v.alimento.toLowerCase()}?</h1>
          <Balanca f={f} nome="quantidade" rotulo="Peso aproximado" dica="Uma caixa de feira cheia tem perto de 20 kg. A equipe pesa de novo na chegada." />
          <div className="fichas" aria-label="Pesos comuns">{[5, 10, 20, 40].map((q) => <button type="button" key={q} onClick={() => f.mudar('quantidade', String(q))}>{q} kg</button>)}</div>
          <Prazo f={f} nome="retirarAte" rotulo="Até quando dá para retirar?" />
        </>}
        {v.passo === 2 && <>
          <h1 ref={titulo} tabIndex={-1}>Onde a gente busca?</h1>
          <Texto f={f} nome="local" rotulo="Local de retirada" dica="Feira, rua, bairro, número da barraca." autoComplete="street-address" />
          <Texto f={f} nome="nome" rotulo="Seu nome" autoComplete="name" />
          <Texto f={f} nome="contato" rotulo="Telefone com DDD ou e-mail" dica="Só a equipe vê. Usamos para combinar a retirada." autoComplete="tel" />
        </>}
        {v.passo === 3 && <>
          <h1 ref={titulo} tabIndex={-1}>Está tudo certo?</h1>
          <div className="resumo"><Horti tipo={desenhoDe(v.alimento)} /><dl>
            <div><dt>Alimento</dt><dd>{v.alimento}, {v.condicao && CONDICAO[v.condicao].toLowerCase()}</dd></div><div><dt>Peso</dt><dd>{kg(lerKg(v.quantidade, 'quantidade', 'Quantidade'))}</dd></div>
            <div><dt>Retirar até</dt><dd>{quando(v.retirarAte)}</dd></div><div><dt>Onde</dt><dd>{v.local}</dd></div><div><dt>Contato</dt><dd>{v.nome}, {v.contato}</dd></div></dl></div>
          <Marcar f={f} nome="consentimento">Li o <Link to="/privacidade" target="_blank">aviso de privacidade</Link> e autorizo o uso do meu contato só para combinar a retirada.</Marcar>
        </>}
        {v.passo < 3 && <ErroGeral f={f} />}
        <div className="acoes fim">
          {v.passo > 0 && <button type="button" className="botao claro grande" onClick={() => { f.falhar(null); f.mudar('passo', v.passo - 1); }}>Voltar</button>}
          {v.passo < 3 ? <button className="botao grande">Continuar</button> : <Enviar f={f} classe="grande">Enviar oferta</Enviar>}
        </div>
      </form>
    </div>
  );
}

function Alimento({ f, titulo }: { f: Form<Dados>; titulo: React.RefObject<HTMLHeadingElement | null> }) {
  const { v } = f;
  return <>
    <h1 ref={titulo} tabIndex={-1}>O que você tem para doar?</h1>
    <div className="banca">{COMUNS.map((a) => <button type="button" key={a} aria-pressed={v.alimento === a} onClick={() => f.mudar('alimento', a)}><Horti tipo={desenhoDe(a)} />{a}</button>)}</div>
    <Texto f={f} nome="alimento" rotulo="Ou escreva o nome" autoComplete="off" />
    <Escolha f={f} nome="condicao" rotulo="Como ele está?" classe="tres" opcoes={[
      { valor: 'foraPadrao', titulo: 'Fora do padrão', texto: 'Torto, pequeno ou manchado, mas bom.' }, { valor: 'maduro', titulo: 'Maduro', texto: 'No ponto. Precisa sair logo.' }, { valor: 'excedente', titulo: 'Sobrou', texto: 'Bonito, só não vendeu.' }]} />
    <p className="faixa cinza"><strong>Não podemos aceitar</strong> alimento com mofo, podre, com cheiro estranho ou de origem desconhecida.</p>
  </>;
}

function Pronto({ v, titulo, recomecar }: { v: Dados; titulo: React.RefObject<HTMLHeadingElement | null>; recomecar: () => void }) {
  const link = `${location.origin}/acompanhar/${v.codigo}`;
  const copiar = async () => { try { await navigator.clipboard.writeText(link); avisar('Link copiado.'); } catch { avisar('Não deu para copiar. Anote o código.'); } };
  return (
    <div className="assistente pronto">
      <Horti tipo={desenhoDe(v.alimento)} className="g" />
      <h1 ref={titulo} tabIndex={-1}>Obrigado, {v.nome.split(' ')[0]}!</h1>
      <p>A equipe vai chamar você em <strong>{v.contato}</strong> para combinar a retirada.</p>
      <div className="bilhete"><p>Guarde este código para ver onde seu alimento foi parar</p><strong>{v.codigo}</strong><button className="botao claro menor" onClick={() => void copiar()}><Copy aria-hidden="true" /> Copiar link</button></div>
      <div className="acoes"><Link className="botao" to={`/acompanhar/${v.codigo}`}><Check aria-hidden="true" /> Acompanhar</Link><button className="botao claro" onClick={recomecar}>Doar outro alimento</button></div>
      <p className="suave">Protocolo {v.protocolo}</p>
    </div>
  );
}

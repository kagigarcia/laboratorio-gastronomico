import { Check, Copy, Plus, X } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { Link } from 'react-router';
import { pedir, useSite } from '../api.ts';
import { useAvisoLido } from '../aviso.ts';
import { desenhoDe, Horti } from '../desenhos.tsx';
import { CONDICAO, kg, lerKg, quando } from '../formato.ts';
import type { Condicao } from '../tipos.ts';
import { avisar, Balanca, Enviar, ErroCampo, ErroGeral, Escolha, Marcar, Prazo, Texto, useForm, type Form } from '../ui.tsx';

const COMUNS = ['Banana', 'Tomate', 'Mamão', 'Cenoura', 'Chuchu', 'Abóbora', 'Batata', 'Alface', 'Pimentão', 'Berinjela'];
const PASSOS = ['O alimento', 'Quanto e até quando', 'Onde buscar', 'Conferir'];
/** Em qual passo fica cada campo, para voltar ao lugar certo quando a API recusa algo. */
const LUGAR: Record<string, number> = { alimento: 0, produtos: 0, outro: 0, condicao: 0, quantidade: 1, quantidadeG: 1, retirarAte: 1, local: 2, nome: 2, contato: 2, emPapel: 3, consentimento: 3 };

interface Dados { forma: 'um' | 'caixa'; produtos: string[]; outro: string; alimento: string; condicao: Condicao | ''; quantidade: string; retirarAte: string; local: string; nome: string; contato: string; emPapel: boolean; consentimento: boolean; passo: number; codigo: string; protocolo: string }
const VAZIO: Dados = { forma: 'um', produtos: [], outro: '', alimento: '', condicao: '', quantidade: '', retirarAte: '', local: '', nome: '', contato: '', emPapel: false, consentimento: false, passo: 0, codigo: '', protocolo: '' };

/** O que ainda está no campo de texto também vale, mesmo sem tocar em Incluir. */
const naCaixa = (v: Dados) => { const o = v.outro.trim(); return o && !v.produtos.some((p) => p.toLowerCase() === o.toLowerCase()) ? [...v.produtos, o] : v.produtos; };
const desenho = (v: Dados) => (v.forma === 'caixa' ? 'caixote' : desenhoDe(v.alimento));

export function Doar() {
  const { data: site } = useSite();
  const f = useForm<Dados>(VAZIO);
  const { v } = f;
  const comAviso = useAvisoLido(f);
  const daEquipe = !!site?.usuario && site.usuario.perfil !== 'receptor' && !site.usuario.senhaProvisoria;
  // Cada caixa pede uma autorização diferente: trocou uma, a outra precisa ser marcada de novo.
  useEffect(() => { f.definir((x) => (x.consentimento ? { ...x, consentimento: false } : x)); }, [v.emPapel]);
  const titulo = useRef<HTMLHeadingElement>(null);
  const primeira = useRef(true);
  useEffect(() => {
    if (primeira.current) { primeira.current = false; return; }
    // Voltou por causa de uma recusa: agora que o campo está na tela, mostra a mensagem nele.
    if (f.erro?.campo && LUGAR[f.erro.campo] === v.passo) { f.falhar({ ...f.erro, campo: f.erro.campo === 'quantidadeG' ? 'quantidade' : f.erro.campo }); return; }
    titulo.current?.focus();
    window.scrollTo({ top: 0 });
  }, [v.passo, v.codigo]);
  // Quando a API recusa um campo de outro passo, volta até ele.
  useEffect(() => { const p = LUGAR[f.erro?.campo ?? '']; if (p !== undefined && p !== v.passo) f.definir((x) => ({ ...x, passo: p })); }, [f.erro]);

  const conferir = (): { campo: string; texto: string } | null => {
    if (v.passo === 0) return v.forma === 'caixa' && naCaixa(v).length < 2 ? { campo: 'produtos', texto: 'Escolha pelo menos dois produtos.' } : v.forma === 'um' && !v.alimento.trim() ? { campo: 'alimento', texto: 'Escolha um desenho ou escreva o nome.' } : !v.condicao ? { campo: 'condicao', texto: 'Escolha a opção mais parecida.' } : null;
    if (v.passo === 1) {
      let g: number | null;
      try { g = lerKg(v.quantidade, 'quantidade', 'Quantidade'); } catch (e) { return { campo: 'quantidade', texto: (e as Error).message }; }
      return !g ? { campo: 'quantidade', texto: 'Informe o peso. Pode ser aproximado.' } : !v.retirarAte ? { campo: 'retirarAte', texto: 'Escolha até quando dá para retirar.' } : null;
    }
    if (v.passo === 2) return !v.local.trim() ? { campo: 'local', texto: 'Diga onde a equipe deve buscar.' } : !v.nome.trim() ? { campo: 'nome', texto: 'Como podemos chamar você?' } : !v.contato.trim() ? { campo: 'contato', texto: 'Precisamos de um telefone ou e-mail.' } : null;
    return null;
  };
  const seguir = () => { const e = conferir(); f.falhar(e); if (!e) f.definir((x) => ({ ...x, passo: x.passo + 1, produtos: naCaixa(x), outro: '' })); };
  const enviar = f.enviar(async () => {
    const r = await comAviso((versaoAviso) => pedir<{ protocolo: string; acompanhamento: string }>('POST', '/api/ofertas', {
      ...(v.forma === 'caixa' ? { produtos: v.produtos } : { alimento: v.alimento }), condicao: v.condicao, quantidadeG: lerKg(v.quantidade, 'quantidade', 'Quantidade'), retirarAte: v.retirarAte, local: v.local, nome: v.nome, contato: v.contato, emPapel: v.emPapel, consentimento: v.consentimento, versaoAviso,
    }));
    f.definir((x) => ({ ...x, codigo: r.acompanhamento, protocolo: r.protocolo }));
  });

  if (site && !site.privacidade.recebeEnvios) return <div className="assistente pronto"><Horti tipo="caixote" className="g" /><h1>As doações pelo site abrem em breve</h1><p>Estamos preparando a cozinha e a equipe. Enquanto isso, veja o que dá para aproveitar em casa.</p><Link className="botao" to="/aprender">Ver receitas e dicas</Link></div>;
  if (v.codigo) return <Pronto v={v} titulo={titulo} recomecar={() => f.definir(() => ({ ...VAZIO, emPapel: v.emPapel, nome: v.nome, contato: v.contato, local: v.local }))} outraPessoa={() => f.definir(() => ({ ...VAZIO, emPapel: v.emPapel }))} />;
  return (
    <div className="assistente">
      <ol className="passos" aria-label="Etapas">{PASSOS.map((p, i) => <li key={p} className={i < v.passo ? 'feito' : ''} aria-current={i === v.passo ? 'step' : undefined}><span>{p}</span></li>)}</ol>
      {site?.modo === 'demonstracao' && <p className="faixa amarelo">O projeto está em fase de teste. Pode experimentar com dados inventados: ninguém vai buscar o alimento ainda.</p>}
      <form className="pilha larga" onSubmit={v.passo === 3 ? enviar : (e) => { e.preventDefault(); seguir(); }}>
        {v.passo === 0 && <Alimento f={f} titulo={titulo} />}
        {v.passo === 1 && <>
          <h1 ref={titulo} tabIndex={-1}>{v.forma === 'caixa' ? 'Quanto pesa tudo junto?' : `Quanto você tem de ${v.alimento.toLowerCase()}?`}</h1>
          <Balanca f={f} nome="quantidade" rotulo="Peso aproximado" dica="Uma caixa de feira cheia tem perto de 20 kg. A equipe pesa de novo na chegada." />
          <div className="fichas" aria-label="Pesos comuns">{[5, 10, 20, 40].map((q) => <button type="button" key={q} onClick={() => f.mudar('quantidade', String(q))}>{q} kg</button>)}</div>
          <Prazo f={f} nome="retirarAte" rotulo="Até quando dá para retirar?" />
        </>}
        {v.passo === 2 && <>
          <h1 ref={titulo} tabIndex={-1}>Onde a gente busca?</h1>
          <Texto f={f} nome="local" rotulo="Local de retirada" dica="Feira, rua, bairro, número da barraca." autoComplete="street-address" />
          <Texto f={f} nome="nome" rotulo="Seu nome" autoComplete="name" />
          <Texto f={f} nome="contato" rotulo="Telefone com DDD ou e-mail" dica="Só a equipe do projeto vê. Usamos para combinar a retirada." autoComplete="tel" />
        </>}
        {v.passo === 3 && <>
          <h1 ref={titulo} tabIndex={-1}>Está tudo certo?</h1>
          <div className="resumo"><Horti tipo={desenho(v)} /><dl>
            <div><dt>{v.forma === 'caixa' ? 'Caixa com' : 'Alimento'}</dt><dd>{v.forma === 'caixa' ? v.produtos.join(', ') : v.alimento}</dd></div><div><dt>Como está</dt><dd>{v.condicao && CONDICAO[v.condicao]}</dd></div><div><dt>Peso</dt><dd>{kg(lerKg(v.quantidade, 'quantidade', 'Quantidade'))}</dd></div>
            <div><dt>Retirar até</dt><dd>{quando(v.retirarAte)}</dd></div><div><dt>Onde</dt><dd>{v.local}</dd></div><div><dt>Contato</dt><dd>{v.nome}, {v.contato}</dd></div></dl></div>
          {(daEquipe || v.emPapel) && <Marcar f={f} nome="emPapel">Sou da equipe e estou passando uma ficha em papel.</Marcar>}
          <Marcar f={f} nome="consentimento">{v.emPapel ? 'A ficha está assinada por quem doou, autorizando o uso do nome e do contato.' : <>Li o <Link to="/privacidade" target="_blank">aviso de privacidade</Link> e autorizo o uso do meu nome e contato para combinar a retirada e manter o registro de quem doou, pelo prazo que está no aviso.</>}</Marcar>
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
  const alternar = (a: string) => { f.falhar(null); f.definir((x) => ({ ...x, produtos: x.produtos.includes(a) ? x.produtos.filter((p) => p !== a) : [...x.produtos, a] })); };
  const incluir = () => { f.falhar(null); f.definir((x) => ({ ...x, produtos: naCaixa(x), outro: '' })); };
  return <>
    <h1 ref={titulo} tabIndex={-1}>O que você tem para doar?</h1>
    <Escolha f={f} nome="forma" rotulo="Como vai a doação?" classe="dois-cartoes" opcoes={[{ valor: 'um', titulo: 'Um alimento só', texto: 'Tudo do mesmo tipo.' }, { valor: 'caixa', titulo: 'Caixa com vários', texto: 'Produtos diferentes juntos.' }]} />
    {v.forma === 'um' ? <>
      <div className="banca">{COMUNS.map((a) => <button type="button" key={a} aria-pressed={v.alimento === a} onClick={() => f.mudar('alimento', a)}><Horti tipo={desenhoDe(a)} />{a}</button>)}</div>
      <Texto f={f} nome="alimento" rotulo="Ou escreva o nome" autoComplete="off" />
    </> : <div className="pilha" data-campo="produtos" tabIndex={-1}>
      <p>Toque em tudo o que vai na caixa. Não precisa pesar cada um.</p>
      <div className="banca">{COMUNS.map((a) => <button type="button" key={a} aria-pressed={v.produtos.includes(a)} onClick={() => alternar(a)}><Horti tipo={desenhoDe(a)} />{a}</button>)}</div>
      <div className="com-botao"><Texto f={f} nome="outro" rotulo="Tem outro? Escreva o nome" autoComplete="off" onKeyDown={(e) => { if (e.key === 'Enter' && v.outro.trim()) { e.preventDefault(); incluir(); } }} /><button type="button" className="botao claro" disabled={!v.outro.trim()} onClick={incluir}><Plus aria-hidden="true" /> Incluir</button></div>
      {v.produtos.length > 0 && <div className="fichas" aria-label="Na caixa">{v.produtos.map((p) => <button type="button" key={p} aria-label={`Tirar ${p}`} onClick={() => alternar(p)}>{p} <X aria-hidden="true" /></button>)}</div>}
      <ErroCampo f={f} nome="produtos" />
    </div>}
    <Escolha f={f} nome="condicao" rotulo={v.forma === 'caixa' ? 'Como está a maior parte?' : 'Como ele está?'} classe="tres" opcoes={[
      { valor: 'foraPadrao', titulo: 'Fora do padrão', texto: 'Torto, pequeno ou manchado, mas bom.' }, { valor: 'maduro', titulo: 'Maduro', texto: 'No ponto. Precisa sair logo.' }, { valor: 'excedente', titulo: 'Sobrou', texto: 'Bonito, só não vendeu.' }]} />
    <p className="faixa cinza"><strong>Não podemos aceitar</strong> alimento com mofo, podre, com cheiro estranho ou de origem desconhecida.</p>
  </>;
}

function Pronto({ v, titulo, recomecar, outraPessoa }: { v: Dados; titulo: React.RefObject<HTMLHeadingElement | null>; recomecar: () => void; outraPessoa: () => void }) {
  const link = `${location.origin}/acompanhar/${v.codigo}`;
  const copiar = async () => { try { await navigator.clipboard.writeText(link); avisar('Link copiado.'); } catch { avisar('Não deu para copiar. Anote o código.'); } };
  return (
    <div className="assistente pronto">
      <Horti tipo={desenho(v)} className="g" />
      <h1 ref={titulo} tabIndex={-1}>Obrigado, {v.nome.split(' ')[0]}!</h1>
      <p>A equipe vai chamar você em <strong className="junto">{v.contato}</strong> para combinar a retirada.</p>
      <div className="bilhete"><p>Guarde este código para ver onde sua doação foi parar</p><strong>{v.codigo}</strong><button className="botao claro menor" onClick={() => void copiar()}><Copy aria-hidden="true" /> Copiar link</button></div>
      <div className="acoes"><Link className="botao" to={`/acompanhar/${v.codigo}`}><Check aria-hidden="true" /> Acompanhar</Link><button className="botao claro" onClick={recomecar}>Doar outro alimento</button></div>
      <p><button className="elo" onClick={outraPessoa}>Registrar a doação de outra pessoa</button></p>
      <p className="suave">Protocolo {v.protocolo}</p>
    </div>
  );
}

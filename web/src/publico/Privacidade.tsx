import { Printer } from 'lucide-react';
import { useEffect, type ReactNode } from 'react';
import { useSite } from '../api.ts';
import { faltaNoAviso, leiEmCadaParte, PRECISA_PRAZO, PUBLICOS, versaoDoAviso } from '../aviso.ts';
import type { Publico } from '../tipos.ts';
import { Esperar } from '../ui.tsx';

/** O texto mudou? Mude também a data em Projeto.VersaoAviso, no servidor: ela fica guardada com cada autorização. */
const FALTA = 'A escola ainda vai informar aqui.';

const Fora = ({ para, children }: { para: string; children: ReactNode }) => <a href={para} target="_blank" rel="noreferrer">{children}</a>;

const Grupo = ({ id, titulo, itens }: { id: string; titulo: string; itens: [string, ReactNode][] }) => (
  <section id={id} className="pilha curta"><h2>{titulo}</h2><dl className="usos">{itens.map(([t, x]) => <div key={t}><dt>{t}</dt><dd>{x}</dd></div>)}</dl></section>
);

const INDICE = [...PUBLICOS, ['direitos', 'Seus direitos']] as const;

export function Privacidade() {
  const site = useSite();
  const pronto = !!site.data;
  // Quem veio de um formulário cai direto na parte que interessa.
  useEffect(() => { if (pronto && location.hash) document.getElementById(location.hash.slice(1))?.scrollIntoView(); }, [pronto]);
  return <article className="estreita pilha larga texto"><Esperar q={site}>{({ privacidade: p, loginOficial }) => {
    const prazo = p.prazoDias ? `Os contatos são apagados até ${p.prazoDias} dias depois da oficina.` : 'Os contatos são apagados depois da oficina. A escola ainda vai informar aqui em quantos dias.';
    /** Junta o que a escola escreveu para este público, em Ajustes. Sem o prazo, o aviso diz que ele falta. */
    const comEscola = (k: Publico, itens: [string, ReactNode][]): [string, ReactNode][] => {
      const { guarda, baseLegal } = p.usos[k] ?? {};
      const fim = guarda ?? (PRECISA_PRAZO.includes(k) ? 'O prazo ainda vai ser definido pela escola e pela SECTI.' : null);
      const i = itens.findIndex(([t]) => t === 'Até quando') + 1 || itens.length;
      const item = (t: string, texto?: string | null): [string, ReactNode][] => (texto ? [[t, <span className="linhas">{texto}</span>]] : []);
      return [...itens.slice(0, i), ...item('Depois do fim do projeto', fim), ...itens.slice(i), ...item('Por que a lei permite', baseLegal)];
    };
    return <>
      <header className="pilha curta"><h1>Aviso de privacidade</h1>
        <p className="abre">O que pedimos, para quê, quem vê, até quando guardamos e como você muda de ideia.</p>
        <p className="suave">Versão de {versaoDoAviso(p.versao)}</p></header>
      {faltaNoAviso(p).length > 0 && <p className="faixa amarelo">Este aviso ainda está incompleto. A escola e a SECTI vão preencher os pontos em aberto.</p>}

      <section className="pilha curta"><h2>Em resumo</h2>
        <ul className="topicos">
          <li>Pedimos só o necessário para combinar a retirada do alimento ou organizar a oficina.</li>
          <li>Não vendemos seus dados nem usamos para propaganda.</li>
          <li>As instituições que recebem o alimento não veem seu nome.</li>
          <li>Os relatórios não levam nome nem contato de quem doa ou participa.</li>
          <li>Você pode mudar de ideia. Veja <a href="#direitos">como pedir</a>.</li>
        </ul>
        <nav aria-label="Partes do aviso" className="fichas-elo nao-imprimir">{INDICE.map(([id, t]) => <a key={id} href={`#${id}`}>{t}</a>)}</nav></section>

      <section className="pilha curta"><h2>Quem responde pelos dados</h2>
        <p>O projeto é do CEET Vasco Coutinho, escola do Governo do Estado do Espírito Santo ligada à SECTI. {p.responsavel ? <>Quem responde: <strong>{p.responsavel.replace(/\.$/, '')}</strong>.</> : <>Quem responde: {FALTA}</>}</p>
        <p className="linhas"><strong>Por que a lei permite:</strong> {p.baseLegal ?? (leiEmCadaParte(p) ? 'Muda conforme o uso. Veja em cada parte, abaixo.' : FALTA)}</p>
        {p.baseLegal && PUBLICOS.some(([k]) => p.usos[k]?.baseLegal) && <p>Quando uma parte abaixo tem outra resposta, vale a dela.</p>}</section>

      <Grupo id="doador" titulo="Quem doa alimento" itens={comEscola('doador', [
        ['O que pedimos', 'Nome, telefone ou e-mail e o local de retirada.'],
        ['Para quê', 'Combinar a retirada e manter o registro de quem doou, para comprovar de onde veio o alimento.'],
        ['Quem vê', 'A equipe, enquanto a oferta espera resposta. Depois do recebimento, só a coordenação: a equipe trabalha com um código.'],
        ['Até quando', 'Se a oferta for recusada, apagamos nome e contato dela na hora. Se for aceita, o cadastro fica guardado durante o projeto.'],
        ['Se não informar', 'Não temos como combinar a retirada.'],
      ])} />

      <Grupo id="oficina" titulo="Quem participa de oficina" itens={comEscola('oficina', [
        ['O que pedimos', 'Nome, telefone ou e-mail e se a pessoa já tem 18 anos. Fotos, só com autorização na ficha em papel.'],
        ['Para quê', 'Organizar a oficina, avisar sobre mudanças, fazer a chamada e contar quantas pessoas participaram.'],
        ['Quem vê', 'A equipe, até 72 horas depois da oficina. Depois disso, contato, idade e responsável só aparecem para a coordenação.'],
        ['Até quando', `${prazo} O nome continua na lista de presença, que comprova a oficina.`],
        ['Se não informar', 'Sem nome não dá para fazer a chamada. Se não quiser deixar contato, faça a inscrição com a equipe, em papel.'],
        ['Questionários', 'As perguntas da oficina, da prova de sabor e dos estudantes não pedem nome nem contato. O resultado só aparece depois que o questionário fecha e com pelo menos três respostas.'],
      ])} />

      <section id="menor" className="pilha curta"><h2>Se você tem menos de 18 anos</h2>
        {p.idadeMinima && <p>As oficinas são para quem tem {p.idadeMinima} anos ou mais.</p>}
        <p>Leia este aviso com quem cuida de você. {(p.idadeMinima ?? 0) < 18 && 'Para a oficina, pedimos também o nome e o contato dessa pessoa, porque é ela que assina a ficha de autorização. '}Ninguém publica sua foto sem ela deixar. Se você enviar uma receita, use só um apelido ou deixe o nome em branco. Se algo incomodar, você ou ela podem pedir para apagar.</p>
        {p.usos.menor?.baseLegal && <p className="linhas"><strong>Por que a lei permite:</strong> {p.usos.menor.baseLegal}</p>}</section>

      <Grupo id="receita" titulo="Quem envia receita ou dica" itens={comEscola('receita', [
        ['O que pedimos', 'O texto e, se você quiser, um nome ou apelido.'],
        ['Quem vê', 'Todo mundo: o nome escolhido aparece no site e no livro gratuito.'],
        ['Se mudar de ideia', 'Tiramos seu nome do site e das próximas versões do livro. Cópias já baixadas não podem ser recolhidas.'],
      ])} />

      <Grupo id="estudante" titulo="Estudantes do projeto" itens={comEscola('estudante', [
        ['O que guardamos', 'Nome, turma, se é bolsista, onde está a autorização, as atividades de que participou e as notas de antes e depois.'],
        ['Para quê', 'Acompanhar a formação e prestar contas do projeto.'],
        ['Quem vê', 'A equipe vê nome, turma, se é bolsista, a autorização e as atividades. As notas, só a coordenação. Os relatórios trazem números da turma, com três respostas ou mais, e o nome de quem é bolsista.'],
        ['Até quando', 'Durante o projeto.'],
      ])} />

      <Grupo id="instituicao" titulo="Instituições que recebem alimento" itens={comEscola('instituicao', [
        ['O que pedimos', 'Nome e contato da instituição, nome e registro do responsável técnico, o termo assinado e, em cada entrega, o nome de quem retirou.'],
        ['Para quê', 'Entregar o alimento a quem pode recebê-lo. A Lei nº 15.224/2025, art. 14, exige o responsável técnico.'],
        ['Quem vê', 'O cadastro, só a coordenação. A equipe trabalha com um código e vê o termo de entrega assinado.'],
        ['Até quando', 'Durante a parceria. Quando ela termina, a coordenação pode apagar o contato e os dados do responsável técnico. Os pesos e os termos de entrega assinados continuam, porque comprovam a entrega.'],
      ])} />

      <Grupo id="quem-faz" titulo="Quem aparece em Quem faz" itens={comEscola('quem-faz', [
        ['O que mostramos', 'Nome, função e, se a pessoa quiser, foto, frase e currículo.'],
        ['Com qual autorização', 'Uma folha assinada pela pessoa ou, se tiver menos de 18 anos, por quem responde por ela. Quem assina a proposta do projeto, que é pública, pode aparecer só com o nome e a função.'],
        ['Se mudar de ideia', 'A coordenação tira do site no mesmo lugar em que incluiu.'],
      ])} />

      <Grupo id="equipe" titulo="Quem usa o sistema com senha" itens={comEscola('equipe', [
        ['O que guardamos', `Nome, e-mail e a senha embaralhada, que ninguém consegue ler.${loginOficial ? ` Quem entra com ${loginOficial} não tem o CPF guardado aqui: fica só um código que não permite descobrir o número.` : ''}`],
        ['Histórico', 'O sistema anota quem entrou e o que cada pessoa fez, para o projeto poder ser conferido. Esse histórico não pode ser apagado. Quando alguém sai e pede para apagar os dados, ficam nele só o número do acesso e as ações. O nome escrito em fichas e relatórios é procurado e conferido à parte.'],
      ])} />

      <section className="pilha curta"><h2>Com quem os dados são compartilhados</h2>
        <p>A SECTI e a Fapes recebem os relatórios do projeto. Eles trazem números e o nome de quem faz parte da equipe, sem nome nem contato de quem doa ou participa. Se a lei obrigar a mostrar um documento, entregamos só o que ela exigir.</p>
        <p>Podemos falar com você por telefone, e-mail ou WhatsApp, que é de outra empresa. Se preferir, peça ligação ou e-mail.</p></section>

      <section className="pilha curta"><h2>Como cuidamos</h2>
        <p>Só entra quem tem senha, e cada pessoa vê apenas o que precisa. As fichas em papel pedem as mesmas coisas, mais a assinatura, e ficam em lugar fechado. As cópias de segurança antigas ainda podem ter dados já apagados, até serem trocadas pelas novas.</p>
        <p>O site não tem anúncio nem ferramenta que acompanha sua visita. Ele guarda no seu aparelho duas coisas: a entrada de quem tem senha, que termina ao sair, e a escolha da letra maior, se você tocar no botão. Para barrar envios em massa, o servidor conta os envios de cada conexão. Quando o site estiver na internet, ele também guarda por seis meses o dia, a hora e o endereço da conexão de cada acesso, para investigar abusos.</p></section>

      {p.decisoes.length > 0 && <section className="pilha curta"><h2>Outras decisões da escola</h2>
        {p.decisoes.map((d, i) => <div key={i}><h3>{d.titulo}</h3><p className="linhas">{d.decisao}</p></div>)}</section>}

      <section id="direitos" className="pilha curta"><h2>Seus direitos</h2>
        <p>Você pode pedir para ver ou corrigir seus dados, retirar a autorização e pedir para apagar. Se a lei obrigar a escola a guardar algum documento, explicamos qual e até quando. Também pode perguntar com quem seus dados foram compartilhados, pedir para levá-los a outro serviço e saber o que acontece se não autorizar (Lei nº 13.709/2018, a LGPD, art. 18).</p>
        <h3>Como pedir</h3>
        <ul className="topicos">
          <li><strong>Com o projeto:</strong> {p.contato ?? FALTA}</li>
          <li><strong>Para saber e ver:</strong> use o <Fora para="https://e-ouv.es.gov.br/">E-Ouv</Fora>, a ouvidoria do Estado.</li>
          <li><strong>Para corrigir, bloquear, levar, apagar ou retirar a autorização:</strong> use o <Fora para="https://e-flow.es.gov.br/flow-definition/7e6b680f-c2ee-67a1-8059-610a0998a564">E-Flow</Fora>.</li>
          <li><strong>Encarregado de dados{!p.encarregado && ' da SECTI'}:</strong> {p.encarregado ? <>{p.encarregado.replace(/\.$/, '')}. Veja também a </> : 'veja a '}<Fora para="https://secti.es.gov.br/encarregado-de-dados">página da secretaria</Fora>.</li>
        </ul>
        <p>O E-Ouv e o E-Flow pedem cadastro no Acesso Cidadão. Se não conseguir usar, fale com o projeto e alguém ajuda. Antes de mostrar ou apagar algo, conferimos se o pedido é seu ou de quem responde por você. A resposta completa sai em até 15 dias.</p>
        <p>Se não resolver, você pode reclamar à <Fora para="https://www.gov.br/anpd/pt-br/canais_atendimento/cidadao-titular-de-dados">ANPD</Fora>, a agência que fiscaliza a lei de proteção de dados.</p></section>

      <div className="nao-imprimir"><button className="botao claro" onClick={() => print()}><Printer aria-hidden="true" /> Imprimir</button></div>
    </>;
  }}</Esperar></article>;
}

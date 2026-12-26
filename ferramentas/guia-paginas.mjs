// Texto e desenho do guia. As imagens e as fontes chegam prontas de guia.mjs.
const passo = (n, t, x) => `<div class="passo"><b>${n}</b><div><h3>${t}</h3><p>${x}</p></div></div>`;
const foto = (src, alt, legenda, classe = '') => `<figure class="${classe}"><img src="${src}" alt="${alt}"><figcaption>${legenda}</figcaption></figure>`;

export const paginas = (img, f) => `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Guia de uso — Rede Solidária</title><style>
@font-face { font-family: Titulo; src: url(${f.titulo}); font-weight: 200 800; } @font-face { font-family: Texto; src: url(${f.texto}); font-weight: 200 800; }
@page { size: A4; margin: 0; }
* { box-sizing: border-box; margin: 0; padding: 0; }
body { font: 11pt/1.42 Texto, sans-serif; color: #17251c; -webkit-print-color-adjust: exact; }
.pg { width: 210mm; height: 297mm; padding: 0 14mm 9mm; display: flex; flex-direction: column; gap: 8mm; overflow: hidden; break-after: page; background: #f3f6ec; } .pg:last-child { break-after: auto; }
h1, h2, h3 { font-family: Titulo, sans-serif; line-height: 1.1; letter-spacing: -.01em; } h1 { font-size: 34pt; font-weight: 800; letter-spacing: -.03em; } h2 { font-size: 17pt; font-weight: 750; margin-bottom: 3mm; } h3 { font-size: 12.5pt; font-weight: 700; margin-bottom: .6mm; }
.capa { background: #ffc83d; margin: 0 -14mm; padding: 12mm 14mm 9mm; } .capa p { margin-top: 2.5mm; font-size: 11.5pt; max-width: 150mm; }
.faixa { background: #15492e; color: #fff; margin: 0 -14mm; padding: 8mm 14mm 7mm; }
.cols { display: grid; gap: 7mm; align-items: start; }
.passo { display: grid; grid-template-columns: 9mm 1fr; gap: 3mm; margin-bottom: 5mm; } .passo:last-child { margin-bottom: 0; }
.passo > b { width: 9mm; height: 9mm; border-radius: 50%; background: #1f6b43; color: #fff; display: grid; place-items: center; font: 750 12pt/1 Titulo; } .faixa .passo > b { background: #ffc83d; color: #17251c; }
figure img { display: block; width: 100%; border: .4mm solid #17251c; border-radius: 3mm; } figcaption { font-size: 8.8pt; color: #4d5d52; margin-top: 1.2mm; } .faixa figcaption { color: #dbe9dc; }
.caixa { background: #fff; border-radius: 3mm; padding: 4mm 5mm; } .alerta { background: #fbe0d8; }
ul { padding-left: 4.5mm; } li { margin-bottom: .9mm; }
.pe { margin-top: auto; font-size: 8.5pt; color: #4d5d52; display: flex; justify-content: space-between; }
</style></head><body>
<section class="pg">
  <header class="capa"><h1>Rede Solidária</h1><p>Guia de uso. Do hortifrúti que o mercado recusa ao prato, com peso conferido e destino comprovado. Laboratório de Gastronomia Criativa, CEET Vasco Coutinho.</p></header>
  <div class="cols" style="grid-template-columns: 1fr 1fr">
    <div class="caixa"><h3>Para abrir</h3><p>Na pasta do sistema, dê dois cliques em <strong>Abrir demonstracao</strong>. O navegador abre sozinho. Os acessos de exemplo aparecem na janela preta. Os dados são inventados e somem a cada início: pode testar sem medo.</p></div>
    <div class="caixa"><h3>Quem usa o quê</h3><ul><li><strong>Quem doa:</strong> só o site, sem senha.</li><li><strong>Equipe:</strong> confere, cozinha e registra.</li><li><strong>Instituição:</strong> reserva e confirma o peso.</li><li><strong>Coordenação:</strong> parceiros, acessos e publicação.</li></ul></div>
  </div>
  <div class="cols" style="grid-template-columns: 1fr 55mm 55mm; flex: 1; gap: 6mm">
    <div><h2>Quem doa</h2>
      ${passo(1, 'Toque em “Quero doar”', 'Um alimento só ou uma caixa com vários. Toque nos desenhos e diga como está: fora do padrão, maduro ou sobra.')}
      ${passo(2, 'Peso e prazo', 'O peso pode ser aproximado. Escolha até quando dá para retirar.')}
      ${passo(3, 'Contato', 'Local, nome e telefone. Só a equipe vê.')}
      ${passo(4, 'Guarde o código', 'Com ele, a pessoa vê o caminho do alimento até o destino final.')}
      <div class="caixa alerta" style="margin-top: 5mm"><h3>Torto pode. Estragado, não.</h3><p>Mofo, podridão, cheiro estranho ou origem desconhecida: não aceite.</p></div></div>
    ${foto(img.doar, 'Escolha do alimento em desenhos', 'Uma pergunta por tela.')}
    ${foto(img.codigo, 'Código de acompanhamento', 'O código aparece no fim.')}
  </div>
  <footer class="pe"><span>As telas deste guia usam dados inventados.</span><span>1 de 2</span></footer>
</section>
<section class="pg">
  <div class="faixa"><div class="cols" style="grid-template-columns: 1fr 92mm; align-items: center">
    <div><h2>A equipe começa por “Hoje”</h2>
      ${passo(1, 'Veja o que precisa de você', 'Cada tarefa tem um botão que leva direto ao lugar certo.')}
      ${passo(2, 'Responda à oferta', 'Combine pelo WhatsApp. Quando chegar, toque em “Chegou: pesar”.')}
      ${passo(3, 'Faça a triagem', 'Separe o que está ruim e responda cinco perguntas. Um “Não” recusa o lote.')}</div>
    ${foto(img.hoje, 'Tela Hoje', 'Tela inicial da equipe.')}</div></div>
  <div class="cols" style="grid-template-columns: repeat(3, 1fr); gap: 17mm">
    ${foto(img.triagem, 'Pergunta da triagem', '<strong>Triagem.</strong> Depois das perguntas, escolha: doar ou usar na cozinha.')}
    ${foto(img.receber, 'Área da instituição', '<strong>Instituição.</strong> Reserva, retira e confirma o peso na balança dela.')}
    ${foto(img.lote, 'Caminho de um lote', '<strong>Lote.</strong> O caminho completo, pronto para imprimir.')}
  </div>
  <div class="cols" style="grid-template-columns: 1fr 1fr; gap: 4mm; align-items: stretch">
    <div class="caixa"><h3>O que conta nos 100 kg</h3><p>O peso que a instituição confirmou ou que foi para a receita. Recusa, casca e <strong>caderno de teste</strong> ficam fora. Passou dos 100? Aumente a meta em <strong>Projeto</strong>.</p></div>
    <div class="caixa"><h3>Antes da primeira doação real</h3><p>Em <strong>Abrir sistema</strong>, crie o acesso da coordenação. Complete o <strong>aviso de privacidade</strong> em <strong>Ajustes</strong> e resolva o que falta em <strong>Projeto &gt; Pendências</strong>.</p></div>
    <div class="caixa"><h3>Sem celular? Papel</h3><p>Em <strong>Projeto &gt; Fichas</strong>, imprima antes. O que for de oficina deve ser lançado no dia ou em até <strong>72 horas</strong>.</p></div>
    <div class="caixa"><h3>No fim do projeto</h3><p>O livro (<strong>Cozinha</strong>) e o relatório final (<strong>Projeto &gt; Relatórios</strong>) se montam sozinhos com o que foi registrado.</p></div>
  </div>
  <footer class="pe"><span>Faça uma cópia dos dados em cada dia de uso (veja o README) e guarde em disco cifrado.</span><span>2 de 2</span></footer>
</section></body></html>`;

// Gera "docs/Guia de uso — Rede Solidária.pdf" com telas tiradas de uma demonstração temporária.
// Antes: dotnet build api  e  npm run build (na pasta web). Uso: node ferramentas/guia.mjs
// Usa o Edge ou o Chrome já instalado. Outro caminho: variável NAVEGADOR.
import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { paginas } from './guia-paginas.mjs';

const raiz = fileURLToPath(new URL('..', import.meta.url));
const navegador = [process.env.NAVEGADOR, 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Google/Chrome/Application/chrome.exe', '/usr/bin/google-chrome', '/usr/bin/chromium',
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'].find((c) => c && existsSync(c));
if (!navegador) throw new Error('Edge ou Chrome não encontrado. Informe o caminho na variável NAVEGADOR.');

const temp = mkdtempSync(join(tmpdir(), 'guia-'));
const porta = await new Promise((ok) => { const s = createServer().listen(0, 'localhost', () => { const { port } = s.address(); s.close(() => ok(port)); }); });
const base = `http://localhost:${porta}`;
const servidor = spawn('dotnet', [join(raiz, 'api/bin/Debug/net10.0/RedeSolidaria.dll'), 'demo', '--urls', base, '--PastaDados', temp], { cwd: join(raiz, 'api'), stdio: ['ignore', 'pipe', 'inherit'] });
const proc = spawn(navegador, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${join(temp, 'perfil')}`, '--no-first-run', '--hide-scrollbars', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
const limite = setTimeout(() => { console.error('Tempo esgotado.'); proc.kill(); servidor.kill(); process.exit(1); }, 120_000);
const esperar = (saida, re) => new Promise((ok, falha) => { let t = ''; saida.on('data', (d) => { t += d; const m = re.exec(t); if (m) ok(m); }); saida.on('close', () => falha(new Error('O programa fechou antes da hora.'))); });

try {
  const lista = esperar(servidor.stdout, /Coordenacao\s+(\S+)\s+(\S+)[\s\S]*?Equipe\s+(\S+)\s+(\S+)[\s\S]*?Receptor\s+(\S+)\s+(\S+)/);
  const ws = new WebSocket((await esperar(proc.stderr, /ws:\/\/\S+/))[0]);
  await new Promise((r) => ws.addEventListener('open', r));
  const a = await lista;
  const acessos = { coordenacao: a.slice(1, 3), equipe: a.slice(3, 5), receptor: a.slice(5, 7) };

  let n = 0, sessionId;
  const espera = new Map();
  ws.addEventListener('message', (e) => { const m = JSON.parse(e.data); if (!m.id) return; const [ok, falha] = espera.get(m.id); m.error ? falha(new Error(m.error.message)) : ok(m.result); });
  const cdp = (method, params = {}) => new Promise((ok, falha) => { espera.set(++n, [ok, falha]); ws.send(JSON.stringify({ id: n, method, params, sessionId })); });
  const { targetId } = await cdp('Target.createTarget', { url: 'about:blank' });
  sessionId = (await cdp('Target.attachToTarget', { targetId, flatten: true })).sessionId;
  await cdp('Page.enable');
  const js = async (expression) => { const r = await cdp('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? 'Erro na página'); return r.result.value; };
  const abrir = async (url, pronto) => {
    await cdp('Page.navigate', { url });
    for (let i = 0; i < 150; i++) { if (await js(pronto).catch(() => false)) return; await new Promise((r) => setTimeout(r, 50)); }
    throw new Error(`A tela não abriu: ${url}`);
  };
  const AJUDA = `window.esp = (ms) => new Promise((r) => setTimeout(r, ms));
    window.toque = async (t) => { const e = [...document.querySelectorAll('main button, main label, dialog button')].find((x) => x.textContent.trim().startsWith(t)); if (!e) throw Error('Não achei ' + t); e.click(); await esp(250); };
    window.escreve = async (nome, v) => { const e = document.querySelector('[name="' + nome + '"]'); Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(e, v); e.dispatchEvent(new Event('input', { bubbles: true })); await esp(50); };`;

  /** Foto da janela, no tamanho pedido, depois de repetir os toques de `preparar`. */
  async function tela({ rota, usuario, largura = 390, altura = 760, preparar = '' }) {
    await cdp('Emulation.setDeviceMetricsOverride', { width: largura, height: altura, deviceScaleFactor: 2, mobile: false });
    await abrir(`${base}/privacidade`, "!!document.querySelector('main h1')");
    await js(`(async () => { const p = (m, c) => fetch('/api/sessao', { method: m, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(c) }); await p('DELETE', {}); ${usuario ? `const r = await p('POST', ${JSON.stringify({ email: acessos[usuario][0], senha: acessos[usuario][1] })}); if (!r.ok) throw Error('Acesso recusado');` : ''} })()`);
    await abrir(base + rota, `location.pathname === '${rota}' && !!document.querySelector('main h1') && !document.querySelector('.esperar')`);
    await js(`(async () => { ${AJUDA} ${preparar}; document.activeElement?.blur(); await document.fonts.ready; await esp(300); })()`);
    return `data:image/png;base64,${(await cdp('Page.captureScreenshot', { format: 'png' })).data}`;
  }

  const imagens = {
    doar: await tela({ rota: '/doar', preparar: "await toque('Cenoura')" }),
    codigo: await tela({ rota: '/doar', preparar: `await toque('Cenoura'); await toque('Fora do padrão'); await toque('Continuar'); await escreve('quantidade', '15'); await toque('Amanhã'); await toque('Continuar');
      await escreve('local', 'Feira de exemplo'); await escreve('nome', 'Ana Exemplo'); await escreve('contato', '(27) 90000-0012'); await toque('Continuar'); document.querySelector('[name=consentimento]').click(); await esp(50); await toque('Enviar oferta'); await esp(600)` }),
    hoje: await tela({ rota: '/equipe', usuario: 'coordenacao', largura: 1180, altura: 700 }),
    triagem: await tela({ rota: '/equipe/lotes/6/triagem', usuario: 'equipe', preparar: "await toque('Está tudo bom')" }),
    receber: await tela({ rota: '/receber', usuario: 'receptor' }),
    lote: await tela({ rota: '/equipe/lotes/1', usuario: 'equipe', altura: 760 }),
  };
  const fonte = (p) => { const d = join(raiz, 'web/node_modules/@fontsource-variable', p, 'files'); return `data:font/woff2;base64,${readFileSync(join(d, readdirSync(d).find((f) => /-latin-wght-normal/.test(f)))).toString('base64')}`; };
  const arquivo = join(temp, 'guia.html');
  writeFileSync(arquivo, paginas(imagens, { titulo: fonte('bricolage-grotesque'), texto: fonte('atkinson-hyperlegible-next') }));
  await abrir(`file:///${arquivo.replaceAll('\\', '/')}`, "document.readyState === 'complete' && [...document.images].every((i) => i.complete)");
  await js('document.fonts.ready.then(() => 1)');
  const sobra = await js("[...document.querySelectorAll('.pg')].map((p) => p.scrollHeight - p.clientHeight)");
  if (sobra.some((x) => x > 0)) throw new Error(`O conteúdo não cabe na página (excesso em px: ${sobra.join(', ')}). Reduza textos ou imagens em guia-paginas.mjs.`);
  const { data } = await cdp('Page.printToPDF', { printBackground: true, preferCSSPageSize: true });
  const destino = join(raiz, 'docs/Guia de uso — Rede Solidária.pdf');
  writeFileSync(destino, Buffer.from(data, 'base64'));
  console.log(`Guia salvo em ${destino}`);
} finally {
  clearTimeout(limite);
  proc.kill(); servidor.kill();
  await new Promise((r) => setTimeout(r, 700));
  try { rmSync(temp, { recursive: true, force: true }); } catch { /* pasta temporária ainda em uso */ }
}
process.exit(0);

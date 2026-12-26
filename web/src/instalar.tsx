import { Smartphone } from 'lucide-react';
import { useState, useSyncExternalStore } from 'react';
import { Janela } from './ui.tsx';

interface Convite extends Event { prompt: () => Promise<{ outcome: 'accepted' | 'dismissed' }> }

// O navegador oferece a instalação uma vez, logo ao abrir: guardamos o convite até a pessoa tocar no botão.
let convite: Convite | null = null;
let instalado = matchMedia('(display-mode: standalone)').matches;
const ouvintes = new Set<() => void>();
const avisarTodos = () => { for (const f of ouvintes) f(); };
window.addEventListener('beforeinstallprompt', (e) => { e.preventDefault(); convite = e as Convite; avisarTodos(); });
window.addEventListener('appinstalled', () => { convite = null; instalado = true; avisarTodos(); });
const ouvir = (f: () => void) => { ouvintes.add(f); return () => { ouvintes.delete(f); }; };

/** Põe o site na tela inicial do celular ou do computador, com ícone próprio. */
export function Instalar() {
  const pronto = useSyncExternalStore(ouvir, () => convite);
  const ja = useSyncExternalStore(ouvir, () => instalado);
  const [ajuda, setAjuda] = useState(false);
  if (ja) return null;
  const tocar = async () => { if (!pronto) { setAjuda(true); return; } await pronto.prompt(); convite = null; avisarTodos(); };
  return <><button type="button" className="elo instalar" onClick={() => void tocar()}><Smartphone aria-hidden="true" /> Instalar como aplicativo</button>
    {ajuda && <Janela titulo="Instalar como aplicativo" aoFechar={() => setAjuda(false)}><div className="pilha">{isSecureContext ? <>
      <p><strong>No Android, com o Chrome:</strong> toque nos três pontinhos e em “Adicionar à tela inicial” ou “Instalar aplicativo”.</p>
      <p><strong>No iPhone, com o Safari:</strong> toque em Compartilhar e em “Adicionar à Tela de Início”.</p>
      <p><strong>No computador, com Chrome ou Edge:</strong> use o ícone de instalar, no fim da barra de endereço.</p></> : <p>A instalação funciona quando o site é aberto por um endereço com https.</p>}
      <p className="dica">O aplicativo precisa de internet e não guarda dados pessoais no aparelho. Para trabalhar sem internet, use as fichas em papel.</p></div></Janela>}</>;
}

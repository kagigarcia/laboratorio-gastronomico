import { Download, QrCode } from 'lucide-react';
import { QRCodeCanvas } from 'qrcode.react';
import { useState, type ReactNode } from 'react';
import { soNesteComputador } from './formato.ts';
import { Janela } from './ui.tsx';

/** QR Code nítido na tela e na impressão. */
export const CodigoQr = ({ url, titulo }: { url: string; titulo: string }) =>
  <QRCodeCanvas value={url} size={960} level="M" marginSize={4} className="qr" role="img" aria-label={`QR Code: ${titulo}`} />;

/** Abre o QR Code para apontar a câmera ou baixar a imagem. */
export function BotaoQr({ url, titulo, children }: { url: string; titulo: string; children: ReactNode }) {
  const [aberto, setAberto] = useState(false);
  const baixar = () => document.querySelector<HTMLCanvasElement>('.janela canvas.qr')?.toBlob((b) => {
    if (!b) return;
    const a = Object.assign(document.createElement('a'), { href: URL.createObjectURL(b), download: `qr-code-${titulo.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')}.png` });
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 1000);
  });
  return <>
    <button type="button" className="botao claro menor" onClick={() => setAberto(true)}><QrCode aria-hidden="true" /> {children}</button>
    {aberto && <Janela titulo={titulo} aoFechar={() => setAberto(false)}><div className="pilha centro">
      <CodigoQr url={url} titulo={titulo} />
      <p className="endereco"><a href={url} target="_blank" rel="noreferrer">{url}</a></p>
      {soNesteComputador(url) && <p className="faixa amarelo">Este endereço só abre neste computador. O QR Code vai funcionar no celular quando o sistema estiver na internet.</p>}
      <button type="button" className="botao" onClick={baixar}><Download aria-hidden="true" /> Baixar imagem</button>
    </div></Janela>}
  </>;
}

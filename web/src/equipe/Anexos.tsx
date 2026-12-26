import { FileText, Paperclip, Trash2 } from 'lucide-react';
import { useRef, useState } from 'react';
import { anexar, enderecoEquipe, equipe, useAcao, useEquipe } from '../api.ts';
import { dia, numero } from '../formato.ts';
import type { Anexo, TipoAnexo } from '../tipos.ts';
import { avisar, Confirmar } from '../ui.tsx';

const tamanho = (b: number) => (b < 1_000_000 ? `${Math.max(1, Math.round(b / 1000))} KB` : `${numero(b / 1_000_000)} MB`);

/** Fotos e PDFs de um registro. Os termos dos parceiros só aparecem para a coordenação. */
export function Anexos({ tipo, alvo, titulo, dica, soImagem = false }: { tipo: TipoAnexo; alvo: number | string; titulo: string; dica?: string; soImagem?: boolean }) {
  const rota = `/anexos/${tipo}/${alvo}`;
  const q = useEquipe<Anexo[]>(rota);
  const campo = useRef<HTMLInputElement>(null);
  const [apagar, setApagar] = useState<Anexo | null>(null);
  const excluir = useAcao((id: number) => equipe('DELETE', `/anexos/${id}`));
  const enviar = useAcao(async (l: File[]) => { for (const a of l) await anexar(rota, a); });
  const erro = enviar.error ?? q.error;
  return (
    <section className="anexos pilha curta nao-imprimir" aria-label={titulo}>
      <div className="linha entre"><h3>{titulo}</h3>
        <button type="button" className="botao claro menor" disabled={enviar.isPending} onClick={() => campo.current?.click()}><Paperclip aria-hidden="true" /> {enviar.isPending ? 'Enviando…' : 'Anexar'}</button>
        <input ref={campo} type="file" multiple hidden accept={soImagem ? 'image/jpeg,image/png,image/webp' : 'image/*,application/pdf'} aria-label={`Anexar em ${titulo}`} onChange={(e) => {
          const l = [...(e.target.files ?? [])];
          e.target.value = '';
          if (l.length) enviar.mutate(l, { onSuccess: () => avisar(l.length === 1 ? 'Arquivo anexado.' : 'Arquivos anexados.') });
        }} /></div>
      <p className="dica">{dica ? `${dica} ` : ''}{soImagem ? 'Imagem' : 'Foto ou PDF'} de até 10 MB.</p>
      {erro && <p className="faixa tomate" role="alert">{erro.message}</p>}
      {!!q.data?.length && <ul>{q.data.map((a) => <li key={a.id}>
        <a href={enderecoEquipe(`/anexos/${a.id}`)} target="_blank" rel="noreferrer">{a.imagem ? <img src={enderecoEquipe(`/anexos/${a.id}`)} alt="" loading="lazy" /> : <span className="figura"><FileText aria-hidden="true" /></span>}<span><strong>{a.nome}</strong><small>{tamanho(a.bytes)}, {dia(a.enviadoEm)}</small></span></a>
        {a.podeExcluir && <button type="button" className="fechar" aria-label={`Excluir ${a.nome}`} onClick={() => setApagar(a)}><Trash2 /></button>}</li>)}</ul>}
      {apagar && <Confirmar perigo titulo="Excluir este arquivo?" texto={<p><strong>{apagar.nome}</strong> será apagado e não poderá ser recuperado.</p>} botao="Excluir arquivo" aoFechar={() => setApagar(null)} acao={() => excluir.mutateAsync(apagar.id)} />}
    </section>
  );
}

import '@fontsource-variable/atkinson-hyperlegible-next/index.css';
import '@fontsource-variable/bricolage-grotesque/index.css';
import './estilo.css';
import { QueryClientProvider } from '@tanstack/react-query';
import { Component, StrictMode, useEffect, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router';
import { consultas } from './api.ts';
import { Ajustes } from './equipe/Ajustes.tsx';
import { LotePagina, Lotes, Ofertas, ParceirosPagina } from './equipe/Alimentos.tsx';
import { EnsaioPagina, Ensaios, FichaTecnica, PrototipoPagina, Prototipos } from './equipe/Cozinha.tsx';
import { Hoje } from './equipe/Hoje.tsx';
import { Equipe } from './equipe/Moldura.tsx';
import { FichaPagina, Fichas, FolhaAutoavaliacao, FolhaAvaliacao, FolhaProva } from './equipe/Fichas.tsx';
import { Historico } from './equipe/Historico.tsx';
import { CustosPagina, RelatorioFinalPagina, RiscosPagina } from './equipe/Encerramento.tsx';
import { PendenciasPagina } from './equipe/Pendencias.tsx';
import { AutoavaliacaoPagina, ProvaPagina, Provas } from './equipe/Sabor.tsx';
import { QuemFazEquipe } from './equipe/QuemFaz.tsx';
import { ParadaPagina, RoteiroEquipe } from './equipe/Roteiro.tsx';
import { Estudantes, OficinaPagina, Oficinas } from './equipe/Pessoas.tsx';
import { Cronograma, Indicadores, RelatorioPagina, Relatorios } from './equipe/ProjetoPaginas.tsx';
import { LivroEquipe, ReceitaPagina, Receitas } from './equipe/Receitas.tsx';
import { Triagem } from './equipe/Triagem.tsx';
import { Acessibilidade } from './publico/Acessibilidade.tsx';
import { Avaliar } from './publico/Avaliar.tsx';
import { Doar } from './publico/Doar.tsx';
import { Inicio } from './publico/Inicio.tsx';
import { Publico } from './publico/Moldura.tsx';
import { Acompanhar, Aprender, Configurar, Entrar, LivroPublico, NaoEncontrada } from './publico/Paginas.tsx';
import { Privacidade } from './publico/Privacidade.tsx';
import { QuemFazPagina } from './publico/Projeto.tsx';
import { Autoavaliar, Provar } from './publico/Provar.tsx';
import { Receber } from './publico/Receber.tsx';
import { RoteiroPagina } from './publico/Roteiro.tsx';
import { Avisos } from './ui.tsx';

/** Ao trocar de tela, começa do topo e atualiza o nome da aba com o título da página. */
function Troca() {
  const { pathname } = useLocation();
  useEffect(() => {
    window.scrollTo(0, 0);
    const nomear = () => { const h = document.querySelector('main h1')?.textContent; document.title = h ? `${h.replace(/\.$/, '')} · Rede Solidária` : 'Rede Solidária'; };
    nomear();
    const o = new MutationObserver(nomear);
    o.observe(document.getElementById('raiz')!, { childList: true, subtree: true });
    return () => o.disconnect();
  }, [pathname]);
  return null;
}

/** Se uma tela falhar, a pessoa vê o que fazer em vez de uma página em branco. */
class Protecao extends Component<{ children: ReactNode }, { falhou: boolean }> {
  override state = { falhou: false };
  static getDerivedStateFromError = () => ({ falhou: true });
  override render() {
    if (!this.state.falhou) return this.props.children;
    return <main className="assistente pronto"><h1>Esta tela não abriu</h1><p>O que você já salvou está guardado. Recarregue para continuar.</p><button className="botao" onClick={() => location.reload()}>Recarregar</button><a href="/">Voltar ao início</a></main>;
  }
}

createRoot(document.getElementById('raiz')!).render(
  <StrictMode>
    <Protecao>
    <QueryClientProvider client={consultas}>
      <BrowserRouter>
        <Troca />
        <Routes>
          <Route element={<Publico />}>
            <Route index element={<Inicio />} /><Route path="doar" element={<Doar />} /><Route path="receber" element={<Receber />} /><Route path="aprender" element={<Aprender />} />
            <Route path="livro" element={<LivroPublico />} /><Route path="roteiro" element={<RoteiroPagina />} /><Route path="provar/:codigo" element={<Provar />} /><Route path="autoavaliacao/:codigo" element={<Autoavaliar />} /><Route path="avaliar/:codigo" element={<Avaliar />} />
            <Route path="acompanhar/:codigo" element={<Acompanhar />} /><Route path="quem-faz" element={<QuemFazPagina />} /><Route path="privacidade" element={<Privacidade />} /><Route path="acessibilidade" element={<Acessibilidade />} /><Route path="entrar" element={<Entrar />} /><Route path="configurar" element={<Configurar />} />
            <Route path="*" element={<NaoEncontrada />} />
          </Route>
          <Route path="equipe" element={<Equipe />}>
            <Route index element={<Hoje />} /><Route path="ofertas" element={<Ofertas />} /><Route path="lotes" element={<Lotes />} /><Route path="lotes/:id" element={<LotePagina />} /><Route path="lotes/:id/triagem" element={<Triagem />} />
            <Route path="parceiros" element={<ParceirosPagina />} /><Route path="ensaios" element={<Ensaios />} /><Route path="ensaios/:id" element={<EnsaioPagina />} /><Route path="prototipos" element={<Prototipos />} />
            <Route path="prototipos/:id" element={<PrototipoPagina />} /><Route path="prototipos/:id/ficha" element={<FichaTecnica />} /><Route path="formacao" element={<Oficinas />} /><Route path="formacao/:id" element={<OficinaPagina />} /><Route path="formacao/:id/avaliacao" element={<FolhaAvaliacao />} />
            <Route path="receitas" element={<Receitas />} /><Route path="receitas/:id" element={<ReceitaPagina />} /><Route path="livro" element={<LivroEquipe />} /><Route path="sabor" element={<Provas />} /><Route path="sabor/:id" element={<ProvaPagina />} /><Route path="sabor/:id/fichas" element={<FolhaProva />} /><Route path="autoavaliacao" element={<AutoavaliacaoPagina />} /><Route path="autoavaliacao/fichas" element={<FolhaAutoavaliacao />} />
          <Route path="custos" element={<CustosPagina />} /><Route path="riscos" element={<RiscosPagina />} /><Route path="pendencias" element={<PendenciasPagina />} /><Route path="relatorio-final" element={<RelatorioFinalPagina />} /><Route path="roteiro" element={<RoteiroEquipe />} /><Route path="roteiro/:id" element={<ParadaPagina />} />
            <Route path="estudantes" element={<Estudantes />} /><Route path="indicadores" element={<Indicadores />} /><Route path="cronograma" element={<Cronograma />} /><Route path="relatorios" element={<Relatorios />} />
            <Route path="relatorios/:id" element={<RelatorioPagina />} /><Route path="fichas" element={<Fichas />} /><Route path="fichas/:tipo" element={<FichaPagina />} /><Route path="ajustes" element={<Ajustes />} /><Route path="quem-faz" element={<QuemFazEquipe />} /><Route path="historico" element={<Historico />} /><Route path="*" element={<Navigate to="/equipe" replace />} />
          </Route>
        </Routes>
        <Avisos />
      </BrowserRouter>
    </QueryClientProvider>
    </Protecao>
  </StrictMode>,
);

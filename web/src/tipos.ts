export type Perfil = 'coordenacao' | 'equipe' | 'receptor';
export type Modo = 'demonstracao' | 'real';
export type Condicao = 'foraPadrao' | 'maduro' | 'excedente';
export type Destino = 'doacao' | 'pedagogico';
export type SituacaoLote = 'emTriagem' | 'recusado' | 'disponivel' | 'reservado' | 'confirmado' | 'emEnsaio' | 'semDestino' | 'anulado';
export type Familia = 'farinhas' | 'conservas' | 'fermentados' | 'molhos' | 'snacks';
export type Resultado = 'ajustar' | 'promissor' | 'descartado';
export type SituacaoOficina = 'planejada' | 'aberta' | 'realizada' | 'cancelada';
export type SituacaoEntrega = 'pendente' | 'andamento' | 'concluida';
export type Nivel = 'ok' | 'atencao' | 'naoServir';

export interface Sessao { id: number; nome: string; email: string; perfil: Perfil }
export interface Criterio { id: string; nome: string; pergunta: string }
export interface Mes { id: string; rotulo: string; ano: number; numero: number }
export interface FamiliaInfo { nome: string; risco: string; controle: string; naoServir: string }
export interface Projeto {
  nome: string; instituicao: string; programa: string; equipe: string[]; metaKg: number; metaOperacoes: number; metaPessoas: number;
  meses: Mes[]; cronograma: { n: number; nome: string; de: number; ate: number }[]; criterios: Criterio[];
  familias: Record<Familia, FamiliaInfo>; metas: Record<string, string>;
}
export interface PainelPublico { mes: string; publicadaEm: string; massaG: number; operacoes: number; pessoas: number; oficinas: number; rodadas: number; prototipos: number; estudantes: number }
export interface OficinaPublica { id: number; titulo: string; descricao: string | null; data: string | null; local: string | null; vagasLivres: number | null; aberta: boolean }
export interface FichaPublica {
  id: number; codigo: string; nome: string; familia: Familia; porcoes: number | null; pesoFinalG: number | null; modoPreparo: string; pontosControle: string;
  alergenicos: string; limitacoes: string | null; uso: 'educativo' | 'podeAvancar';
}
export interface Site {
  projeto: Projeto; modo: Modo; contato: string | null; precisaConfigurar: boolean; usuario: Sessao | null; painel: PainelPublico | null;
  oficinas: OficinaPublica[]; fichas: FichaPublica[]; materiais: { titulo: string; link: string }[];
  receitas: ReceitaPublica[]; livroLiberado: boolean;
}
export type EstadoEtapa = 'feita' | 'atual' | 'futura' | 'interrompida';
export interface Etapa { titulo: string; texto: string; estado: EstadoEtapa; em: string | null }
export interface Acompanhamento { protocolo: string; alimento: string; quantidadeG: number; simulado: boolean; encerrado: boolean; resumo: string; etapas: Etapa[]; caixa: { alimento: string; recebidoG: number; encerrado: boolean; resumo: string; etapas: Etapa[] }[] }

export interface Oferta {
  id: number; protocolo: string; alimento: string; quantidadeG: number; condicao: Condicao; retirarAte: string; vencida: boolean; local: string | null; nome: string | null;
  contato: string | null; situacao: 'nova' | 'recebida' | 'recusada'; motivo: string | null; criadaEm: string; ofertanteId: number | null; ofertanteCodigo: string | null;
  ofertanteComAnuencia: boolean; loteCodigo: string | null; produtos: string[];
}
export interface Lote {
  id: number; codigo: string; alimento: string; ofertanteCodigo: string; recebidoEm: string; recebidoG: number; criterios: string[]; aprovadoG: number | null;
  recusadoG: number | null; motivoRecusa: string | null; destinoRecusa: string | null; destino: Destino | null; pontoRetirada: string | null; retirarAte: string | null;
  vencido: boolean; situacao: SituacaoLote; rotulo: string; receptorCodigo: string | null; entregueG: number | null; divergencia: string | null; comprovante: string | null;
  confirmadoEm: string | null; observacao: string | null; triadoPor: string | null; triadoEm: string | null; usadoG: number; perdaG: number; saldoG: number; contadoG: number;
  ensaios: string[];
}
export interface Massa { totalG: number; doadoG: number; pedagogicoG: number; perdaPreparoG: number; triados: number; recebidoG: number; aprovadoG: number; recusadoG: number }
export interface Livro { lotes: Lote[]; massa: Massa; receptores: { id: number; codigo: string }[] }
export interface LoteReceptor { id: number; codigo: string; alimento: string; aprovadoG: number; retirarAte: string | null; vencido: boolean; pontoRetirada: string | null; situacao: SituacaoLote; entregueG: number | null; confirmadoEm: string | null }
export interface AreaReceptor { nome: string; apto: boolean; disponiveis: LoteReceptor[]; reservados: LoteReceptor[]; recebidos: LoteReceptor[]; totalRecebidoG: number }
export interface Ofertante { id: number; codigo: string; tipo: string | null; anuenciaEm: string | null; ativo: boolean; lotes: number; nome: string | null; contato: string | null; local: string | null; anuenciaEvidencia: string | null }
export interface Receptor { id: number; codigo: string; capacidade: string | null; anuenciaEm: string | null; apto: boolean; ativo: boolean; nome: string | null; contato: string | null; rtNome: string | null; rtRegistro: string | null; anuenciaEvidencia: string | null }
export interface Parceiros { ofertantes: Ofertante[]; receptores: Receptor[] }

export interface Ingrediente { loteId: number | null; loteCodigo: string | null; nome: string; brutoG: number; liquidoG: number; prontoG: number | null; fatorCorrecao: number; indiceCoccao: number | null }
export interface Ensaio {
  id: number; codigo: string; nome: string; familia: Familia; data: string; processo: string; ingredientes: Ingrediente[]; entradaG: number; liquidoG: number; pesoFinalG: number | null;
  rendimento: number | null; ph: number | null; umidade: number | null; atividadeAgua: number | null; seguranca: { nivel: Nivel; texto: string }; sensorial: string | null;
  ajustes: string | null; alergenicos: string | null; fotos: string | null; responsavel: string; resultado: Resultado; prototipoId: number | null; prototipoCodigo: string | null;
}
export interface Prototipo {
  id: number; codigo: string; nome: string; ensaioId: number; familia: Familia; porcoes: number | null; modoPreparo: string | null; pontosControle: string | null; alergenicos: string | null;
  armazenamento: string | null; custoCentavos: number | null; procedimento: string | null; limitacoes: string | null; embalagem: string | null; uso: 'educativo' | 'podeAvancar';
  validacao: string | null; responsavel: string | null; publicado: boolean; fichaCompleta: boolean;
}
export interface LoteCozinha { id: number; codigo: string; alimento: string; saldoG: number }
export interface Laboratorio { ensaios: Ensaio[]; prototipos: Prototipo[]; lotes: LoteCozinha[] }

export type TipoTarefa = 'oferta' | 'triagem' | 'receptor' | 'retirada' | 'cozinha' | 'oficina' | 'receita' | 'entrega';
export interface Tarefa { tipo: TipoTarefa; titulo: string; detalhe: string; botao: string; link: string; urgente: boolean }
export interface Indicador { id: string; meta: number; nome: string; previsto: number; realizado: number; unidade: string | null; prazo: number; detalhe: string | null; evidencia: string }
export interface Entrega { id: string; titulo: string; prazo: number; libera: boolean; publica: boolean; situacao: SituacaoEntrega; evidencia: string | null; observacao: string | null; concluidaEm: string | null; anexos: number }
export interface Painel { mesAtual: number; tarefas: Tarefa[]; indicadores: Indicador[]; massa: Massa; entregas: Entrega[]; previa: PainelPublico; publicacoes: PainelPublico[] }
export interface Inscricao { id: number; nome: string; contato: string | null; menor: boolean; responsavel: string | null; presente: boolean; apagado: boolean }
export interface Oficina { id: number; titulo: string; descricao: string | null; data: string | null; local: string | null; vagas: number | null; situacao: SituacaoOficina; inscricoes: Inscricao[] }
export interface Estudante { id: number; nome: string; turma: string | null; bolsista: boolean; autorizacao: string | null; notaAntes: number | null; notaDepois: number | null; atividades: number; apagado: boolean }
export interface Atividade { id: number; data: string; descricao: string; supervisao: string; estudantes: string[] }
export interface Formacao { oficinas: Oficina[]; estudantes: Estudante[]; atividades: Atividade[] }
export interface Relatorio { id: number; de: string; ate: string; bolsista: string | null; resumo: string | null; dificuldades: string | null; proximos: string | null }
export interface RelatorioCompleto {
  relatorio: Relatorio; simulado: boolean; periodo: Indicador[]; acumulado: Indicador[]; massa: Massa; entregas: Entrega[]; lotes: Lote[]; ensaios: Ensaio[];
  aprendizagem: { estudantes: number; antes: number | null; depois: number | null }; avaliacao: { oficinas: number; total: number; antes: MomentoAvaliacao; depois: MomentoAvaliacao };
}
export type TipoAnexo = 'entrega' | 'ensaio' | 'lote' | 'oficina' | 'ofertante' | 'receptor' | 'receita' | 'prototipo';
export interface Anexo { id: number; nome: string; imagem: boolean; bytes: number; enviadoEm: string; enviadoPor: string | null; podeExcluir: boolean }

export type Momento = 'antes' | 'depois';
export type Preparo = 'sim' | 'emParte' | 'aindaNao';
export interface Pergunta { id: string; texto: string; opcoes: string[] }
export interface Questionario { oficina: string; data: string | null; simulado: boolean; perguntas: Pergunta[] }
export interface Respondida { acertos: number | null; total: number; correcao: { pergunta: string; acertou: boolean; certa: string; porque: string }[] }
export interface MomentoAvaliacao { respostas: number; media: number | null; preparados: number; emParte: number; aindaNao: number }
export interface Avaliacao { codigo: string; total: number; antes: MomentoAvaliacao; depois: MomentoAvaliacao; perguntas: { pergunta: string; antes: number; depois: number }[]; comentarios: string[]; questionario: Pergunta[] }

export type TipoReceita = 'receita' | 'dica';
export type Categoria = 'entradas' | 'principais' | 'acompanhamentos' | 'paes' | 'molhos' | 'doces' | 'bebidas';
export interface ReceitaPublica {
  id: number; tipo: TipoReceita; titulo: string; categoria: Categoria | null; alimento: string | null; porcoes: number | null; minutos: number | null; ingredientes: string | null;
  preparo: string; aproveita: string | null; alergenicos: string | null; guardar: string | null; autor: string | null; fotoId: number | null;
}
export interface Receita { id: number; situacao: 'enviada' | 'rascunho' | 'publicada'; peloSite: boolean; criadaEm: string; conteudo: ReceitaPublica }
export interface FichaLivro {
  id: number; codigo: string; nome: string; familia: Familia; porcoes: number | null; pesoFinalG: number | null; ingredientes: { nome: string; liquidoG: number }[]; modoPreparo: string;
  pontosControle: string; alergenicos: string; armazenamento: string | null; limitacoes: string | null; uso: 'educativo' | 'podeAvancar'; fotoId: number | null;
}
export interface LivroReceitas {
  titulo: string; apresentacao: string; agradecimentos: string | null; referencias: string | null; liberado: boolean; simulado: boolean; ano: number;
  receitas: ReceitaPublica[]; fichas: FichaLivro[]; dicas: ReceitaPublica[];
}
export interface Usuario { id: number; nome: string; email: string; perfil: Perfil; receptorCodigo: string | null; ativo: boolean }
export interface Auditoria { quando: string; quem: string | null; acao: string; alvo: string | null }
export interface Criado { id: number; codigo: string }

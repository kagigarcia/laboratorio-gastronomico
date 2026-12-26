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

export interface Sessao { id: number; nome: string; email: string; perfil: Perfil; contaLigada: boolean; pelaConta: boolean; senhaProvisoria: boolean }
export interface Criterio { id: string; nome: string; pergunta: string }
export interface Mes { id: string; rotulo: string; ano: number; numero: number }
export interface FamiliaInfo { nome: string; risco: string; controle: string; naoServir: string }
export interface Projeto {
  nome: string; instituicao: string; programa: string; equipe: string[]; metaKg: number; metaOperacoes: number; metaPessoas: number;
  meses: Mes[]; cronograma: { n: number; nome: string; de: number; ate: number }[]; criterios: Criterio[];
  familias: Record<Familia, FamiliaInfo>; metas: Record<string, string>;
  /** Meta que vale hoje em cada indicador: a da equipe, quando for maior que a da proposta. */
  alvos: Record<string, number>;
}
export interface Marco { kg: number; em: string | null }
export interface PainelPublico { mes: string; publicadaEm: string; massaG: number; operacoes: number; pessoas: number; oficinas: number; rodadas: number; prototipos: number; estudantes: number }
export interface OficinaPublica { id: number; titulo: string; descricao: string | null; data: string | null; local: string | null; vagas: 'ha' | 'ultimas' | 'esgotadas' | null; aberta: boolean; teste: boolean }
export interface FichaPublica {
  id: number; codigo: string; nome: string; familia: Familia; porcoes: number | null; pesoFinalG: number | null; modoPreparo: string; pontosControle: string;
  alergenicos: string; limitacoes: string | null; uso: 'educativo' | 'podeAvancar';
}
/** O que a escola informou para o aviso de privacidade. Vazio enquanto ela não decide. */
export type Publico = 'doador' | 'oficina' | 'menor' | 'receita' | 'estudante' | 'instituicao' | 'quem-faz' | 'equipe';
/** O que a escola escreveu no aviso. Em usos, só os públicos em que ela escreveu algo. */
export interface Privacidade {
  contato: string | null; responsavel: string | null; baseLegal: string | null; prazoDias: number | null; encarregado: string | null; idadeMinima: number | null;
  usos: Partial<Record<Publico, { baseLegal: string | null; guarda: string | null }>>; decisoes: { titulo: string; decisao: string }[]; versao: string; recebeEnvios: boolean;
}
export type SituacaoPendencia = 'aberta' | 'andamento' | 'resolvida' | 'dispensada';
export interface Pendencia {
  id: number; titulo: string; detalhe: string | null; quemDecide: string | null; prazo: string | null; situacao: SituacaoPendencia; decisao: string | null; evidencia: string | null; resolvidaEm: string | null;
  trava: boolean; noAviso: boolean; anexos: number; revisao: number;
}
/** Um aviso que já foi trocado, com o que a escola tinha escrito nele. */
export interface AvisoAnterior { versao: string; trocadoEm: string; conteudo: Pick<Privacidade, 'baseLegal' | 'prazoDias' | 'idadeMinima' | 'usos' | 'decisoes'> }
export interface Site {
  projeto: Projeto; modo: Modo; privacidade: Privacidade; precisaConfigurar: boolean; usuario: Sessao | null; painel: PainelPublico | null; marcos: Marco[];
  oficinas: OficinaPublica[]; fichas: FichaPublica[]; materiais: { titulo: string; link: string }[];
  receitas: ReceitaPublica[]; livroLiberado: boolean; roteiroAberto: boolean; loginOficial: string | null;
}
export type EstadoEtapa = 'feita' | 'atual' | 'futura' | 'interrompida';
export interface Etapa { titulo: string; texto: string; estado: EstadoEtapa; em: string | null }
export interface Acompanhamento { protocolo: string; alimento: string; quantidadeG: number; simulado: boolean; encerrado: boolean; resumo: string; etapas: Etapa[]; caixa: { alimento: string; recebidoG: number; encerrado: boolean; resumo: string; etapas: Etapa[] }[] }

export interface Oferta {
  id: number; protocolo: string; alimento: string; quantidadeG: number; condicao: Condicao; retirarAte: string; vencida: boolean; local: string | null; nome: string | null;
  contato: string | null; situacao: 'nova' | 'recebida' | 'recusada'; motivo: string | null; criadaEm: string; ofertanteId: number | null; ofertanteCodigo: string | null;
  ofertanteComAnuencia: boolean; loteCodigo: string | null; produtos: string[]; emPapel: boolean; versaoAviso: string | null;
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
export interface Receptor { id: number; codigo: string; capacidade: string | null; anuenciaEm: string | null; apto: boolean; ativo: boolean; nome: string | null; contato: string | null; rtNome: string | null; rtRegistro: string | null; anuenciaEvidencia: string | null; acessos: number; reservados: number }
export interface Parceiros { ofertantes: Ofertante[]; receptores: Receptor[] }

export interface Ingrediente { loteId: number | null; loteCodigo: string | null; nome: string; brutoG: number; liquidoG: number; prontoG: number | null; fatorCorrecao: number; indiceCoccao: number | null }
export interface Ensaio {
  id: number; codigo: string; nome: string; familia: Familia; data: string; processo: string; ingredientes: Ingrediente[]; entradaG: number; liquidoG: number; pesoFinalG: number | null;
  rendimento: number | null; ph: number | null; umidade: number | null; atividadeAgua: number | null; seguranca: { nivel: Nivel; texto: string }; sensorial: string | null;
  ajustes: string | null; alergenicos: string | null; fotos: string | null; responsavel: string; resultado: Resultado; prototipoId: number | null; prototipoCodigo: string | null;
  licao: string | null; licaoNoLivro: boolean;
}
export interface Prototipo {
  id: number; codigo: string; nome: string; ensaioId: number; familia: Familia; porcoes: number | null; modoPreparo: string | null; pontosControle: string | null; alergenicos: string | null;
  armazenamento: string | null; custoCentavos: number | null; procedimento: string | null; limitacoes: string | null; embalagem: string | null; uso: 'educativo' | 'podeAvancar';
  validacao: string | null; responsavel: string | null; publicado: boolean; fichaCompleta: boolean;
}
export interface LoteCozinha { id: number; codigo: string; alimento: string; saldoG: number }
export interface Laboratorio { ensaios: Ensaio[]; prototipos: Prototipo[]; lotes: LoteCozinha[] }

export type TipoTarefa = 'oferta' | 'triagem' | 'receptor' | 'retirada' | 'cozinha' | 'oficina' | 'prova' | 'receita' | 'entrega' | 'privacidade' | 'pendencia';
export interface Tarefa { tipo: TipoTarefa; titulo: string; detalhe: string; botao: string; link: string; urgente: boolean }
export interface Indicador { id: string; meta: number; nome: string; previsto: number; realizado: number; unidade: string | null; prazo: number; detalhe: string | null; evidencia: string; batidaEm: string | null; alvo: number | null; alvoEm: string | null }
export interface Entrega { id: string; titulo: string; prazo: number; libera: boolean; publica: boolean; situacao: SituacaoEntrega; evidencia: string | null; observacao: string | null; concluidaEm: string | null; anexos: number; dica: string | null }
export interface Painel { mesAtual: number; tarefas: Tarefa[]; indicadores: Indicador[]; massa: Massa; marcos: Marco[]; entregas: Entrega[]; previa: PainelPublico; publicacoes: PainelPublico[] }
/** Contato, idade e responsável vêm vazios para a equipe depois do prazo de lançamento. */
export interface Inscricao {
  id: number; nome: string; contato: string | null; menor: boolean | null; responsavel: string | null; contatoResponsavel: string | null; autorizacaoEm: string | null; imagemAutorizada: boolean;
  peloSite: boolean; inscritaEm: string; presente: boolean; apagado: boolean; versaoAviso: string | null;
}
export interface Oficina { id: number; titulo: string; descricao: string | null; data: string | null; local: string | null; vagas: number | null; situacao: SituacaoOficina; lancarAte: string | null; prazoEncerrado: boolean; temContatos: boolean; inscricoes: Inscricao[] }
export interface Estudante { id: number; nome: string; turma: string | null; bolsista: boolean; autorizacao: string | null; notaAntes: number | null; notaDepois: number | null; atividades: number; apagado: boolean }
export interface Atividade { id: number; data: string; descricao: string; supervisao: string; estudantes: string[] }
export interface Formacao { oficinas: Oficina[]; estudantes: Estudante[]; atividades: Atividade[] }
export interface Relatorio { id: number; de: string; ate: string; bolsista: string | null; resumo: string | null; dificuldades: string | null; proximos: string | null }
export interface RelatorioCompleto {
  relatorio: Relatorio; historico: SeloHistorico | null; simulado: boolean; periodo: Indicador[]; acumulado: Indicador[]; massa: Massa; entregas: Entrega[]; lotes: Lote[]; ensaios: Ensaio[];
  aprendizagem: { estudantes: number; antes: number | null; depois: number | null }; avaliacao: { oficinas: number; total: number; antes: MomentoAvaliacao; depois: MomentoAvaliacao; foraDaSoma: number };
}
export type TipoAnexo = 'entrega' | 'ensaio' | 'lote' | 'oficina' | 'ofertante' | 'receptor' | 'receita' | 'prototipo' | 'integrante' | 'marca' | 'parada' | 'custo' | 'pendencia';
export type PapelIntegrante = 'coordenacao' | 'docente' | 'estagiario' | 'estudante' | 'apoio';
export interface IntegrantePublico { nome: string; papel: PapelIntegrante; funcao: string | null; sobre: string | null; link: string | null; fotoId: number | null }
export interface Integrante extends IntegrantePublico { id: number; autorizadoEm: string | null; autorizacaoOnde: string | null; responsavel: string | null; publicado: boolean; proponente: boolean }
export interface QuemFaz { integrantes: IntegrantePublico[]; marcas: number[] }
export interface ParadaPublica {
  id: number; ingrediente: string; regiao: string; ondeProduz: string; naCozinha: string; familia: Familia; tecnica: string; cultura: string;
  fontes: { nome: string; link: string | null }[]; fotoId: number | null; creditoFoto: string | null;
}
export interface Parada { id: number; ordem: number; publicada: boolean; pendencia: string | null; fontes: string | null; creditoFoto: string | null; conteudo: ParadaPublica }
export type Autonomia = 'sozinho' | 'comAjuda' | 'aindaNao';
export type Contagem = Record<Autonomia, number>;
export type TipoProva = 'aula' | 'convidados';
export interface Prova {
  id: number; prototipoId: number; prototipoCodigo: string; prototipo: string; data: string; tipo: TipoProva; codigo: string; pessoas: number; liberadoPor: string; aprovacaoCep: string | null;
  lancarAte: string; encerrada: boolean; respostas: number; medias: Record<'aparencia' | 'aroma' | 'sabor' | 'textura' | 'geral', number> | null; notas: number[]; comentarios: string[];
}
export interface ProvaPublica { prototipo: string; simulado: boolean; tipo: TipoProva; ingredientes: string[]; alergenicos: string }
export interface Autoavaliacao { codigo: string | null; estudantes: number; respostas: number; rendimento: Contagem | null; boasPraticas: Contagem | null; registro: Contagem | null; aprendi: string[]; falta: string[] }
export type CategoriaCusto = 'ingredientes' | 'embalagens' | 'material' | 'equipamento' | 'transporte' | 'impressao' | 'servicos' | 'outros';
export type OrigemCusto = 'escola' | 'programa' | 'doacao' | 'equipe';
export interface Custo { id: number; data: string; categoria: CategoriaCusto; descricao: string; valorCentavos: number; origem: OrigemCusto; comprovantes: number }
export interface ResumoCustos { totalCentavos: number; equipamentoCentavos: number; meses: number; mediaMensalCentavos: number | null; categorias: { categoria: CategoriaCusto; valorCentavos: number }[]; origens: { origem: OrigemCusto; valorCentavos: number }[] }
export interface Custos { custos: Custo[]; resumo: ResumoCustos }
export type NivelRisco = 'baixo' | 'medio' | 'alto';
export type SituacaoRisco = 'acompanhando' | 'aconteceu' | 'superado';
export interface Risco { id: number; descricao: string; probabilidade: NivelRisco; impacto: NivelRisco; resposta: string; situacao: SituacaoRisco; oQueFoiFeito: string | null }
export type TextosFinais = Record<'resumo' | 'aprendizados' | 'falhas' | 'replicacao' | 'proximos', string | null>;
export interface RelatorioFinal {
  textos: TextosFinais; simulado: boolean; geradoEm: string; indicadores: Indicador[]; massa: Massa; entregas: Entrega[]; ensaios: Ensaio[]; prototipos: Prototipo[]; provas: Prova[];
  oficinas: RelatorioCompleto['avaliacao']; aprendizagem: RelatorioCompleto['aprendizagem']; semMelhora: number | null; autoavaliacao: Autoavaliacao; custos: ResumoCustos; riscos: Risco[]; historico: SeloHistorico | null;
}
export interface Anexo { id: number; nome: string; imagem: boolean; bytes: number; enviadoEm: string; enviadoPor: string | null; podeExcluir: boolean }

export type Momento = 'antes' | 'depois';
export type Preparo = 'sim' | 'emParte' | 'aindaNao';
export interface Pergunta { id: string; texto: string; opcoes: string[] }
export interface Questionario { oficina: string; data: string | null; simulado: boolean; perguntas: Pergunta[] }
export interface Respondida { acertos: number | null; total: number; correcao: { pergunta: string; acertou: boolean; certa: string; porque: string }[] }
/** Números vazios: o questionário ainda está aberto ou tem menos de três respostas. */
export interface MomentoAvaliacao { respostas: number; media: number | null; preparados: number | null; emParte: number | null; aindaNao: number | null }
export interface Avaliacao { codigo: string; total: number; encerrada: boolean; momentoEncerrado: Momento | null; antes: MomentoAvaliacao; depois: MomentoAvaliacao; perguntas: { pergunta: string; antes: number | null; depois: number | null }[]; comentarios: string[]; questionario: Pergunta[] }

export type TipoReceita = 'receita' | 'dica';
export type Categoria = 'entradas' | 'principais' | 'acompanhamentos' | 'paes' | 'molhos' | 'doces' | 'bebidas';
export interface ReceitaPublica {
  id: number; tipo: TipoReceita; titulo: string; categoria: Categoria | null; alimento: string | null; porcoes: number | null; minutos: number | null; ingredientes: string | null;
  preparo: string; aproveita: string | null; alergenicos: string | null; guardar: string | null; autor: string | null; fotoId: number | null;
}
export interface Receita { id: number; situacao: 'enviada' | 'rascunho' | 'publicada'; peloSite: boolean; criadaEm: string; autorizadoEm: string | null; conteudo: ReceitaPublica; versaoAviso: string | null }
export interface FichaLivro {
  id: number; codigo: string; nome: string; familia: Familia; porcoes: number | null; pesoFinalG: number | null; ingredientes: { nome: string; liquidoG: number }[]; modoPreparo: string;
  pontosControle: string; alergenicos: string; armazenamento: string | null; limitacoes: string | null; uso: 'educativo' | 'podeAvancar'; fotoId: number | null;
}
export type Licenca = 'byNc' | 'byNcSa' | 'byNcNd';
export interface LivroReceitas {
  titulo: string; apresentacao: string; agradecimentos: string | null; referencias: string | null; liberado: boolean; simulado: boolean; ano: number;
  receitas: ReceitaPublica[]; fichas: FichaLivro[]; dicas: ReceitaPublica[];
  licoes: { id: number; nome: string; familia: Familia; licao: string; ajustes: string | null }[]; licenca: { id: Licenca; nome: string; texto: string; link: string } | null;
}
export interface Usuario { id: number; nome: string; email: string; perfil: Perfil; receptorCodigo: string | null; ativo: boolean; senhaProvisoria: boolean; apagado: boolean }
export interface AcessoCriado { id: number; senhaProvisoria: string | null }
export interface OndeAparece { onde: string; registro: string; texto: string; caderno: 'teste' | 'oficial' | null; link: string }
export interface Auditoria { numero: number; quando: string; quem: string | null; acao: string; alvo: string | null; detalhe: string | null; caderno: 'teste' | 'oficial' | null; selo: string | null }
export interface SeloHistorico { numero: number; selo: string | null }
export interface Conferencia { integro: boolean; registros: number; problema: number | null; semSelo: number; ultimo: SeloHistorico | null }
export interface Criado { id: number; codigo: string }

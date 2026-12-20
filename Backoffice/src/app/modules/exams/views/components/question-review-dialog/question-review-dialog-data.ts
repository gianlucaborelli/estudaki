/** Dados do modal de revisão por IA. */
export interface QuestionReviewDialogData {
  publicNoticeId: string;
  /** Números das questões conhecidas (id → número), para rotular a lista. */
  questionNumbers?: Record<string, number>;
  /** Questão a abrir já selecionada. */
  selectedQuestionId?: string | null;
}

/** Tipos de consulta à IA. */
export type AiConsultationType = 'QuestionReview';

export const AI_CONSULTATION_TYPE_LABELS: Record<AiConsultationType, string> = {
  QuestionReview: 'Revisão de questões',
};

export interface AiUsageFilter {
  /** Datas locais (yyyy-MM-dd), inclusivas. */
  from: string;
  to: string;
  type?: AiConsultationType | null;
  model?: string | null;
  /** Ex.: `publicNotice:{id}`. */
  reference?: string | null;
}

export interface AiUsageByDay {
  date: string;
  model: string | null;
  consultations: number;
  inputTokens: number;
  outputTokens: number;
}

export interface AiUsageByModel {
  model: string | null;
  consultations: number;
  inputTokens: number;
  outputTokens: number;
}

export interface AiUsageReport {
  consultations: number;
  failed: number;
  inputTokens: number;
  outputTokens: number;
  byDay: AiUsageByDay[];
  byModel: AiUsageByModel[];
  models: string[];
}

/** Referência das consultas de um edital. */
export const publicNoticeReference = (publicNoticeId: string): string =>
  `publicNotice:${publicNoticeId}`;

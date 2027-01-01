import { ExamCategory } from '../../exams/models/exam-category';
import { AiConsultationType } from './ai-usage';

/** Situação de um prompt em relação ao que o sistema usa. */
export type AiPromptStatus = 'InUse' | 'Inactive' | 'NotRegistered' | 'NotUsed';

export type AiPromptChangeReason = 'HistoryStart' | 'NewVersion' | 'Revert' | 'ReusedText';

export type AiPromptSaveOutcome =
  'Created' | 'Reused' | 'DescriptionUpdated' | 'TitleUpdated' | 'Unchanged' | 'Reactivated';

export interface AiPromptSummary {
  name: string;
  description: string | null;
  consultationType: AiConsultationType | null;
  status: AiPromptStatus;
  currentHash: string | null;
  /** Quando e por quem a versão em uso entrou em uso. */
  inUseSince: string | null;
  inUseBy: string | null;
}

export interface AiPromptDetail extends AiPromptSummary {
  content: string | null;
  revision: number;
  editable: boolean;
  maxLength: number;
  /** Só nos complementos (#49). */
  complement: AiPromptComplementInfo | null;
}

export interface AiPromptComplementInfo {
  /** Nome do prompt padrão que ele complementa. */
  prompt: string;
  category: ExamCategory;
  title: string;
  /** `false` quando alguma consulta de IA já o usou. */
  canDelete: boolean;
}

export interface AiPromptSaveRequest {
  content: string;
  description: string | null;
  expectedRevision: number;
}

export interface AiPromptSaveResult {
  outcome: AiPromptSaveOutcome;
  prompt: AiPromptDetail;
}

export interface AiPromptRevertRequest {
  hash: string;
  expectedRevision: number;
}

export interface AiPromptHistoryVersion {
  hash: string;
  createdAt: string;
  createdBy: string | null;
  isCurrent: boolean;
  consultations: number;
}

export interface AiPromptChange {
  fromHash: string | null;
  toHash: string;
  reason: AiPromptChangeReason;
  changedAt: string;
  changedBy: string | null;
}

export interface AiPromptHistory {
  currentHash: string | null;
  revision: number;
  versions: AiPromptHistoryVersion[];
  changes: AiPromptChange[];
  /** Textos usados por consultas antes do início do histórico. */
  preHistory: { hash: string; consultations: number }[];
}

export interface AiPromptVersion {
  hash: string;
  content: string;
  createdAt: string;
  createdBy: string | null;
  isCurrent: boolean;
}

export const AI_PROMPT_STATUS_LABELS: Record<AiPromptStatus, string> = {
  InUse: 'Em uso',
  Inactive: 'Inativo',
  NotRegistered: 'Não cadastrado',
  NotUsed: 'Não usado pelo sistema',
};

export const AI_PROMPT_REASON_LABELS: Record<AiPromptChangeReason, string> = {
  HistoryStart: 'Início do histórico',
  NewVersion: 'Nova versão',
  Revert: 'Voltar versão',
  ReusedText: 'Reuso de texto antigo',
};

/** Para que serve cada prompt, pelo tipo de consulta que o usa. */
export const AI_PROMPT_PURPOSE_LABELS: Record<AiConsultationType, string> = {
  QuestionReview: 'Revisão de questões por IA',
};

export const UNKNOWN_AUTHOR_LABEL = 'anterior ao histórico';

/** Conflito numa ação que não é a do editor, em que não há texto digitado a preservar. */
export const PROMPT_CONFLICT_MESSAGE =
  'O prompt foi alterado por outra pessoa. Confira a versão em uso e tente de novo.';

/** Um complemento inativo só deixa de ser enviado; nada falha por causa dele. */
export function complementStatusLabel(isActive: boolean): string {
  return isActive ? 'Ativo' : 'Inativo';
}

/** Aviso das situações em que as consultas de IA falham por falta do prompt. */
export function promptWarning(status: AiPromptStatus): string | null {
  switch (status) {
    case 'NotRegistered':
      return 'As consultas de IA que dependem dele falham até ele ser cadastrado.';
    case 'Inactive':
      return 'As consultas de IA que dependem dele falham até ele ser reativado.';
    default:
      return null;
  }
}

export function promptPurpose(type: AiConsultationType | null): string {
  return type ? (AI_PROMPT_PURPOSE_LABELS[type] ?? type) : '—';
}

/** Identificador curto de uma versão. */
export function shortHash(hash: string): string {
  return hash.slice(0, 12);
}

export function formatDateTime(value: string): string {
  return new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' }).format(
    new Date(value),
  );
}

export function consultationCount(count: number): string {
  return `${new Intl.NumberFormat('pt-BR').format(count)} ${count === 1 ? 'consulta' : 'consultas'}`;
}

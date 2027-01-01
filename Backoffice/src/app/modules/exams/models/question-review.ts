/** Situação da revisão mais recente de uma questão (`None` quando nunca foi revisada). */
export type ReviewStatus = 'None' | 'Pending' | 'Failed' | 'AwaitingDecision' | 'Decided';

/** Motivo de falha de uma revisão. */
export type ReviewError =
  'publish_failed' | 'timeout' | 'provider_error' | 'invalid_response' | 'prompt_not_found';

export interface ReviewCounts {
  pending: number;
  failed: number;
  awaitingDecision: number;
  decided: number;
  none: number;
}

export interface ReviewProgressItem {
  questionId: string;
  /** Número da questão na prova do edital; `null` quando ainda não definido. */
  questionNumber: number | null;
  latestReviewId: string | null;
  status: ReviewStatus;
  error: ReviewError | null;
}

export interface ReviewProgress {
  counts: ReviewCounts;
  questions: ReviewProgressItem[];
}

export interface RequestReviewResult {
  total: number;
  sent: number;
  skippedInProgress: number;
  failedToSend: number;
}

/** Evento `review-updated` do SSE. */
export interface ReviewUpdatedEvent {
  reviewId: string;
  questionId: string;
  status: ReviewStatus;
  error: ReviewError | null;
  counts: ReviewCounts;
}

/** Eventos do stream: `open` (também após reconexão) e `review-updated`. */
export type ReviewStreamEvent =
  { type: 'open' } | { type: 'review-updated'; data: ReviewUpdatedEvent };

export type ReviewItemKind = 'Statement' | 'Alternative' | 'Support' | 'MainArea' | 'SubAreas';
export type ReviewItemState =
  'Pending' | 'Accepted' | 'Rejected' | 'PartiallyAccepted' | 'Outdated';
export type ReviewDecision = 'Accepted' | 'Rejected';

/** Uma correção dentro de um item, calculada pela API; o destaque da tela vem daqui. */
export interface ReviewChange {
  id: string;
  /** Trecho removido (texto com `[imagem]`); para área/subáreas, o valor inteiro. */
  removed: string;
  inserted: string;
  start: number;
  contextBefore: string;
  contextAfter: string;
  /** Códigos de caracteres parecidos (ex.: `curly-double-quote>straight-double-quote`). */
  labels: string[];
  decision: ReviewDecision | null;
}

/** Sugestão repetida, escondida por uma observação de revisão anterior. */
export interface ReviewHiddenChange {
  removed: string;
  inserted: string;
  note: string;
}

export interface ReviewItem {
  field: string;
  kind: ReviewItemKind;
  /** Texto (HTML com `[imagem]`) ou, para `subAreas`, lista de nomes. */
  before: string | string[];
  after: string | string[];
  state: ReviewItemState;
  /** Antes e depois só diferem em aspas, traços, espaços ou forma Unicode. */
  typographyOnly: boolean;
  supportUsageCount: number | null;
  decidedBy: string | null;
  decidedAt: string | null;
  changes: ReviewChange[];
  hiddenChanges: ReviewHiddenChange[];
}

/** Decisão de uma mudança ao confirmar o item; `note` só em `Rejected`. */
export interface ReviewChangeDecisionRequest {
  changeId: string;
  decision: ReviewDecision;
  note?: string;
}

/** Observação de revisão (motivo de uma recusa), da questão ou de um texto de apoio dela. */
export interface ReviewNote {
  id: string;
  field: string;
  targetType: 'Question' | 'QuestionSupport';
  removed: string;
  inserted: string;
  contextBefore: string;
  contextAfter: string;
  note: string;
  reviewId: string;
  createdBy: string;
  createdAt: string;
}

/** Tamanho máximo de uma observação de revisão. */
export const REVIEW_NOTE_MAX_LENGTH = 500;

/** Nomes em português das classes de caracteres parecidos (FR-014a). */
export const LOOKALIKE_LABELS: Record<string, string> = {
  'curly-double-quote': 'aspas curvas',
  'straight-double-quote': 'aspas retas',
  'curly-single-quote': 'apóstrofo curvo',
  'straight-single-quote': 'apóstrofo reto',
  'en-dash': 'meia-risca (–)',
  'em-dash': 'travessão (—)',
  hyphen: 'hífen (-)',
  nbsp: 'espaço que não quebra linha',
  'line-break': 'quebra de linha',
  'double-space': 'espaço duplo',
  space: 'espaço',
};

/**
 * Descreve um código de etiqueta: `curly-double-quote>straight-double-quote` vira
 * "aspas curvas → aspas retas".
 */
export function describeLookalike(code: string): string {
  if (code === 'unicode-normalization') {
    return 'mesmo caractere, codificado de outro jeito';
  }
  const describe = (side: string) =>
    side
      ? side
          .split('+')
          .map((part) => LOOKALIKE_LABELS[part] ?? part)
          .join(' e ')
      : 'nada';
  const [from, to = ''] = code.split('>');
  return `${describe(from)} → ${describe(to)}`;
}

export interface ReviewDefect {
  type: string;
  description: string;
  severity: string;
}

export interface ReviewDetail {
  reviewId: string;
  questionId: string;
  publicNoticeId: string;
  status: Exclude<ReviewStatus, 'None'>;
  error: ReviewError | null;
  requestedBy: string;
  requestedAt: string;
  completedAt: string | null;
  decidedAt: string | null;
  summary: string;
  defects: ReviewDefect[];
  items: ReviewItem[];
  /** Prompts usados, como estavam na hora; `null` enquanto não há resultado. */
  prompts: ReviewPrompts | null;
}

export interface ReviewPrompts {
  name: string;
  hash: string;
  complements: { title: string; hash: string }[];
}

export interface RequestQuestionReviewResult {
  reviewId: string;
  status: 'Pending' | 'Failed';
}

export interface ReviewHistoryEntry {
  reviewId: string;
  status: Exclude<ReviewStatus, 'None'>;
  error: ReviewError | null;
  requestedBy: string;
  requestedAt: string;
  completedAt: string | null;
  decidedAt: string | null;
  acceptedCount: number;
  rejectedCount: number;
  partiallyAcceptedCount: number;
}

/** Rótulos em português da situação da revisão. */
export const REVIEW_STATUS_LABELS: Record<ReviewStatus, string> = {
  None: 'Não revisada',
  Pending: 'Em revisão',
  Failed: 'Falhou',
  AwaitingDecision: 'Aguardando decisão',
  Decided: 'Decidida',
};

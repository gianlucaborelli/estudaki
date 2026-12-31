import { AiPromptDetail, AiPromptHistory } from '../../modules/ai/models/ai-prompt';

export const HASH_ONE = '1'.repeat(64);
export const HASH_TWO = '2'.repeat(64);

/** Prompt em uso para os testes. */
export function promptFixture(changes: Partial<AiPromptDetail> = {}): AiPromptDetail {
  return {
    name: 'review-question',
    description: 'Revisa uma questão.',
    consultationType: 'QuestionReview',
    status: 'InUse',
    currentHash: HASH_TWO,
    inUseSince: '2026-12-30T10:00:00Z',
    inUseBy: 'ana@example.com',
    content: '# Papel\nVocê revisa.',
    revision: 2,
    editable: true,
    maxLength: 50000,
    ...changes,
  };
}

export function historyFixture(changes: Partial<AiPromptHistory> = {}): AiPromptHistory {
  return {
    currentHash: HASH_TWO,
    revision: 2,
    versions: [
      {
        hash: HASH_TWO,
        createdAt: '2026-12-30T10:00:00Z',
        createdBy: 'ana@example.com',
        isCurrent: true,
        consultations: 12,
      },
      {
        hash: HASH_ONE,
        createdAt: '2026-12-20T10:00:00Z',
        createdBy: null,
        isCurrent: false,
        consultations: 230,
      },
    ],
    changes: [
      {
        fromHash: HASH_ONE,
        toHash: HASH_TWO,
        reason: 'NewVersion',
        changedAt: '2026-12-30T10:00:00Z',
        changedBy: 'ana@example.com',
      },
      {
        fromHash: null,
        toHash: HASH_ONE,
        reason: 'HistoryStart',
        changedAt: '2026-12-20T10:00:00Z',
        changedBy: null,
      },
    ],
    preHistory: [{ hash: 'f'.repeat(64), consultations: 40 }],
    ...changes,
  };
}

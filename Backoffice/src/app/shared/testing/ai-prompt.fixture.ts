import { AiPromptDetail, AiPromptHistory } from '../../modules/ai/models/ai-prompt';
import { AiPromptComplementCategory } from '../../modules/ai/models/ai-prompt-complement';
import { ExamCategory } from '../../modules/exams/models/exam-category';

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
    complement: null,
    ...changes,
  };
}

/** Complemento ativo, nunca usado. */
export function complementFixture(changes: Partial<AiPromptDetail> = {}): AiPromptDetail {
  return promptFixture({
    name: 'review-question-0f3c',
    description: null,
    content: 'Áreas da OAB.',
    revision: 4,
    complement: {
      prompt: 'review-question',
      category: ExamCategory.BarExam,
      title: 'Áreas da OAB',
      canDelete: true,
    },
    ...changes,
  });
}

/** OAB com dois complementos, o segundo inativo; ENEM sem nenhum. */
export function complementCategoriesFixture(): AiPromptComplementCategory[] {
  return [
    {
      category: ExamCategory.BarExam,
      orderRevision: 5,
      complements: [
        {
          name: 'c1',
          title: 'Áreas da OAB',
          isActive: true,
          currentHash: HASH_ONE,
          inUseSince: '2026-12-30T10:00:00Z',
          inUseBy: 'ana@example.com',
          revision: 3,
        },
        {
          name: 'c2',
          title: 'Formato da FGV',
          isActive: false,
          currentHash: HASH_TWO,
          inUseSince: '2026-12-30T10:00:00Z',
          inUseBy: 'ana@example.com',
          revision: 7,
        },
      ],
    },
    { category: ExamCategory.NationalExam, orderRevision: 0, complements: [] },
  ];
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

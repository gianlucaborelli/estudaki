import { Exam } from './exam';

/** Níveis de similaridade mínima oferecidos na análise de repetidas, em %. */
export const SIMILARITY_LEVELS = [75, 80, 85, 90, 95] as const;
export type SimilarityLevel = (typeof SIMILARITY_LEVELS)[number];
export const DEFAULT_SIMILARITY: SimilarityLevel = 90;

export interface DuplicateQuestionExam {
  examId: string;
  questionNumber: number;
}

export interface DuplicateQuestion {
  questionId: string;
  isPublished: boolean;
  /** Identifica o texto conferido; a unificação é recusada se ele mudar. */
  contentHash: string;
  exams: DuplicateQuestionExam[];
}

export interface DuplicateQuestionGroup {
  /** Menor similaridade entre as questões do grupo, em %. */
  similarity: number;
  /** Início do enunciado, para reconhecer o grupo na lista. */
  excerpt: string;
  alternativeOrderDiffers: boolean;
  /** Palavras do alerta de sentido invertido; vazio quando não há alerta. */
  invertedMeaningWords: string[];
  questions: DuplicateQuestion[];
}

export interface DuplicateQuestionGroups {
  minimumSimilarity: number;
  questionCount: number;
  groups: DuplicateQuestionGroup[];
}

/** `removed` só existe na questão de referência; `inserted`, só na questão comparada. */
export interface TextPart {
  kind: 'equal' | 'removed' | 'inserted';
  text: string;
}

export interface TextComparison {
  parts: TextPart[];
  images: string[];
}

export interface AlternativeComparison extends TextComparison {
  referenceOption: string | null;
  option: string | null;
}

export interface QuestionComparison {
  questionId: string;
  contentHash: string;
  statement: TextComparison;
  alternatives: AlternativeComparison[];
}

export interface UnifyQuestionsRequest {
  keptQuestionId: string;
  questions: { questionId: string; contentHash: string }[];
  confirmedPublishedQuestionIds: string[];
}

export interface UnifyQuestionsResult {
  questionId: string;
  examCount: number;
  removedCount: number;
}

/** Nome da prova exibido na unificação: cargo, área e fase preenchidos. */
export function examLabel(exam: Pick<Exam, 'position' | 'area' | 'phase'> | undefined): string {
  const parts = [exam?.position, exam?.area, exam?.phase].filter((part) => !!part?.trim());
  return parts.length > 0 ? parts.join(' - ') : 'Prova sem nome';
}

/** "Contador, nº 12" para cada prova da questão. */
export function questionExamLabels(question: DuplicateQuestion, exams: Exam[]): string[] {
  return question.exams.map((link) => {
    const label = examLabel(exams.find((exam) => exam.id === link.examId));
    return `${label}, ${link.questionNumber > 0 ? `nº ${link.questionNumber}` : 'sem número'}`;
  });
}

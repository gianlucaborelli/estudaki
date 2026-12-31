import { ExamCategory } from './exam-category';
import { QuestionType } from './question-type';

export interface Question {
  questionId: string;
  publicNoticeId: string;
  examId: string;
  /** Prova de onde veio esta versão; `null` quando não registrada. */
  sourceExamId: string | null;
  /** Em quantas provas a questão aparece. */
  examCount: number;
  publicNoticeNumber: string;
  year: number;
  examinerOrganization: string;
  contractingOrganization: string;
  examCategory: ExamCategory;
  phase: string;
  positions: string[];
  area: string;
  educationLevel: string;
  publicNoticeFileUrl: string;
  examBookletUrl: string;
  answerKeyUrl: string;
  isNullified: boolean;
  isPublished: boolean;
  /** Já revisada por uma pessoa; vale em todas as provas. Ausente equivale a não revisada. */
  isReviewed?: boolean;
  indexNowStatus: IndexNowStatus | null;
  questionNumber: number;
  questionType: QuestionType;
  mainArea: string;
  subAreas: string[];
  statement: string;
  questionContents: BlockContent[];
  questionSupports: QuestionSupport[];
  choices: QuestionChoice[];
  createdAt: string;
}

export type IndexNowStatus = 'pending' | 'submitted' | 'failed';

export interface QuestionChoice {
  option: string;
  contentBlocks: BlockContent[];
  explanation: string;
  isCorrect: boolean;
}

export interface QuestionSupport {
  id: string;
  content: string;
  publicNoticeId: string;
}

export type BlockContent = ParagraphBlock | ImageBlock;

export interface ParagraphBlock {
  order: number;
  type: 'paragraph';
  text: string;
  title: string;
  source: string;
}

export interface ImageBlock {
  order: number;
  type: 'image';
  key: string;
  title: string;
  source: string;
  description: string;
}

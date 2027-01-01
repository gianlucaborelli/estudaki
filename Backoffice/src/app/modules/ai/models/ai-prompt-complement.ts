import { ExamCategory } from '../../exams/models/exam-category';

export const MAX_COMPLEMENT_TITLE_LENGTH = 100;

/** Complementos de uma categoria, na ordem em que vão para a IA. */
export interface AiPromptComplementCategory {
  category: ExamCategory;
  orderRevision: number;
  complements: AiPromptComplement[];
}

export interface AiPromptComplement {
  name: string;
  title: string;
  isActive: boolean;
  currentHash: string;
  inUseSince: string;
  inUseBy: string | null;
  revision: number;
}

export interface AiPromptComplementCreateRequest {
  prompt: string;
  category: ExamCategory;
  title: string;
  content: string;
  isActive: boolean;
}

export interface AiPromptComplementSaveRequest {
  title: string;
  content: string;
  expectedRevision: number;
}

export interface AiPromptComplementActiveRequest {
  isActive: boolean;
  expectedRevision: number;
}

export interface AiPromptComplementOrderRequest {
  prompt: string;
  category: ExamCategory;
  names: string[];
  expectedRevision: number;
}

/** Texto que uma consulta da categoria enviaria agora; `available` é `false` sem prompt padrão em uso. */
export interface AiPromptPreview {
  available: boolean;
  instructions: string | null;
  complements: { name: string; title: string; hash: string }[];
}

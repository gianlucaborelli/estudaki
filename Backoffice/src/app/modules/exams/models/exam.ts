import { EducationLevel } from './education-level';

export interface Exam {
  id: string;
  phase: string;
  position: string;
  area: string;
  educationLevel: EducationLevel;
  examBookletUrl: string;
  answerKeyUrl: string;
  answerKeyItems: AnswerKeyItem[];
}

// Shape not defined yet: the answer key items are kept as free-form objects.
export type AnswerKeyItem = Record<string, unknown>;

import { Exam } from '../../../models/exam';
import { Question, QuestionSupport } from '../../../models/question';

export interface QuestionEditorDialogData {
  question?: Question;
  availableQuestionSupports: QuestionSupport[];
  examId: string;
  publicNoticeId: string;
  /** Provas do edital, para informar de qual veio a versão da questão. */
  exams?: Exam[];
}

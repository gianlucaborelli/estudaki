import { Exam } from '../../../models/exam';

/** Dados do modal de unificação de questões repetidas. */
export interface QuestionUnifyDialogData {
  publicNoticeId: string;
  exams: Exam[];
}

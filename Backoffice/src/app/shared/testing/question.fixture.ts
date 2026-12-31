import { ExamCategory } from '../../modules/exams/models/exam-category';
import { Question } from '../../modules/exams/models/question';
import { QuestionType } from '../../modules/exams/models/question-type';

export function buildQuestion(overrides: Partial<Question> = {}): Question {
  return {
    questionId: 'question-1',
    publicNoticeId: 'notice-1',
    examId: 'exam-1',
    sourceExamId: 'exam-1',
    examCount: 1,
    publicNoticeNumber: '01/2026',
    year: 2026,
    examinerOrganization: 'Banca',
    contractingOrganization: 'Órgão',
    examCategory: ExamCategory.PublicServiceExam,
    phase: '1ª fase',
    positions: [],
    area: 'Direito',
    educationLevel: 'Superior',
    publicNoticeFileUrl: '',
    examBookletUrl: '',
    answerKeyUrl: '',
    isNullified: false,
    isPublished: false,
    indexNowStatus: null,
    questionNumber: 1,
    questionType: QuestionType.MultipleChoice,
    mainArea: 'Direito Constitucional',
    subAreas: [],
    statement: '<p>Enunciado</p>',
    questionContents: [],
    questionSupports: [],
    choices: [],
    createdAt: '',
    ...overrides,
  };
}

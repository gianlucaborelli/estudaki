import { examLabel } from './duplicate-question';
import { Exam } from './exam';
import { Question } from './question';

/**
 * Aviso sobre a prova de onde veio a versão de uma questão presente em várias provas: a ordem das
 * alternativas dessa prova é a referência ao lançar o gabarito. `null` quando está em uma só.
 */
export function sourceExamNotice(
  question: Pick<Question, 'sourceExamId' | 'examCount'>,
  exams: Exam[],
): string | null {
  if (!question.examCount || question.examCount < 2) {
    return null;
  }
  if (!question.sourceExamId) {
    return 'Prova de origem não registrada. Confira a ordem das alternativas no caderno ao lançar o gabarito.';
  }
  const exam = exams.find((item) => item.id === question.sourceExamId);
  const source = exam ? `da prova: ${examLabel(exam)}` : 'de uma prova de outro edital';
  return `Versão ${source}. Use a ordem das alternativas desta prova ao lançar o gabarito.`;
}

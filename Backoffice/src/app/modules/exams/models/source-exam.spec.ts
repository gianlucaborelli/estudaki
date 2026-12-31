import { Exam } from './exam';
import { sourceExamNotice } from './source-exam';

describe('sourceExamNotice', () => {
  const exams = [{ id: 'a', position: 'Contador', area: '', phase: 'Objetiva' }] as Exam[];

  it('says nothing when the question is in a single exam', () => {
    expect(sourceExamNotice({ sourceExamId: 'a', examCount: 1 }, exams)).toBeNull();
  });

  it('names the exam the version came from', () => {
    expect(sourceExamNotice({ sourceExamId: 'a', examCount: 3 }, exams)).toContain(
      'Versão da prova: Contador - Objetiva.',
    );
  });

  it('tells when the source is unknown or belongs to another notice', () => {
    expect(sourceExamNotice({ sourceExamId: null, examCount: 2 }, exams)).toContain(
      'Prova de origem não registrada',
    );
    expect(sourceExamNotice({ sourceExamId: 'x', examCount: 2 }, exams)).toContain('outro edital');
  });
});

import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import {
  DuplicateQuestionGroups,
  QuestionComparison,
  UnifyQuestionsRequest,
  UnifyQuestionsResult,
} from '../models/duplicate-question';

@Service()
export class DuplicateQuestionService {
  private readonly http = inject(HttpClient);

  getGroups(
    publicNoticeId: string,
    minimumSimilarity: number,
  ): Observable<DuplicateQuestionGroups> {
    return this.http.get<DuplicateQuestionGroups>(this.url(publicNoticeId), {
      params: new HttpParams().set('minimumSimilarity', minimumSimilarity),
      withCredentials: true,
    });
  }

  /** Diferenças de cada questão em relação à de referência. */
  compare(
    publicNoticeId: string,
    referenceQuestionId: string,
    questionIds: string[],
  ): Observable<QuestionComparison[]> {
    return this.http
      .post<{ questions: QuestionComparison[] }>(
        `${this.url(publicNoticeId)}/comparison`,
        { referenceQuestionId, questionIds },
        { withCredentials: true },
      )
      .pipe(map((response) => response.questions));
  }

  unify(publicNoticeId: string, request: UnifyQuestionsRequest): Observable<UnifyQuestionsResult> {
    return this.http.post<UnifyQuestionsResult>(
      `${this.url(publicNoticeId)}/unification`,
      request,
      { withCredentials: true },
    );
  }

  /** Questões que causaram o erro (`questionIds` do Problem Details). */
  errorQuestionIds(error: unknown): string[] {
    const body = error instanceof HttpErrorResponse ? error.error : undefined;
    const ids =
      body && typeof body === 'object' ? (body as { questionIds?: unknown }).questionIds : [];
    return Array.isArray(ids) ? ids.filter((id): id is string => typeof id === 'string') : [];
  }

  private url(publicNoticeId: string): string {
    return `/api/exams/${encodeURIComponent(publicNoticeId)}/duplicate-questions`;
  }
}

import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, NgZone, PLATFORM_ID, Service } from '@angular/core';
import { EMPTY, Observable } from 'rxjs';
import {
  RequestQuestionReviewResult,
  RequestReviewResult,
  ReviewChangeDecisionRequest,
  ReviewDetail,
  ReviewHistoryEntry,
  ReviewNote,
  ReviewProgress,
  ReviewStreamEvent,
  ReviewUpdatedEvent,
} from '../models/question-review';

/** Fábrica do `EventSource`, substituível nos testes. */
export type EventSourceFactory = (url: string) => EventSource;

export const defaultEventSourceFactory: EventSourceFactory = (url) =>
  new EventSource(url, { withCredentials: true });

@Service()
export class QuestionReviewService {
  private readonly http = inject(HttpClient);
  private readonly platformId = inject(PLATFORM_ID);
  private readonly zone = inject(NgZone);

  /** Usada por `events`; os testes trocam por uma fábrica falsa. */
  eventSourceFactory: EventSourceFactory = defaultEventSourceFactory;

  requestPublicNoticeReview(
    publicNoticeId: string,
    dryRun: boolean,
  ): Observable<RequestReviewResult> {
    return this.http.post<RequestReviewResult>(
      '/api/questions/reviews',
      { publicNoticeId, dryRun },
      { withCredentials: true },
    );
  }

  getProgress(publicNoticeId: string): Observable<ReviewProgress> {
    return this.http.get<ReviewProgress>('/api/questions/reviews', {
      params: new HttpParams().set('publicNoticeId', publicNoticeId),
      withCredentials: true,
    });
  }

  requestQuestionReview(questionId: string): Observable<RequestQuestionReviewResult> {
    return this.http.post<RequestQuestionReviewResult>(
      `/api/questions/${encodeURIComponent(questionId)}/reviews`,
      null,
      { withCredentials: true },
    );
  }

  getHistory(questionId: string): Observable<ReviewHistoryEntry[]> {
    return this.http.get<ReviewHistoryEntry[]>(
      `/api/questions/${encodeURIComponent(questionId)}/reviews`,
      { withCredentials: true },
    );
  }

  getReview(reviewId: string): Observable<ReviewDetail> {
    return this.http.get<ReviewDetail>(`/api/questions/reviews/${encodeURIComponent(reviewId)}`, {
      withCredentials: true,
    });
  }

  /** Confirma um item com a decisão de cada uma das suas mudanças (sem "aceitar/recusar tudo"). */
  decide(
    reviewId: string,
    field: string,
    changes: ReviewChangeDecisionRequest[],
  ): Observable<ReviewDetail> {
    return this.http.post<ReviewDetail>(
      `/api/questions/reviews/${encodeURIComponent(reviewId)}/decisions`,
      { field, changes },
      { withCredentials: true },
    );
  }

  /** Observações de revisão da questão e dos textos de apoio dela. */
  getNotes(questionId: string): Observable<ReviewNote[]> {
    return this.http.get<ReviewNote[]>(
      `/api/questions/${encodeURIComponent(questionId)}/review-notes`,
      { withCredentials: true },
    );
  }

  /**
   * Avisos de revisão do edital por Server-Sent Events. Emite `open` a cada conexão (inclusive
   * reconexões automáticas, quando o andamento deve ser recarregado) e `review-updated`.
   * Fecha a conexão no unsubscribe. No SSR não conecta.
   */
  events(publicNoticeId: string): Observable<ReviewStreamEvent> {
    if (!isPlatformBrowser(this.platformId)) {
      return EMPTY;
    }

    return new Observable<ReviewStreamEvent>((subscriber) => {
      const url = `/api/questions/reviews/events?publicNoticeId=${encodeURIComponent(publicNoticeId)}`;
      const source = this.eventSourceFactory(url);

      const onOpen = () => this.zone.run(() => subscriber.next({ type: 'open' }));
      const onUpdate = (event: Event) => {
        try {
          const data = JSON.parse((event as MessageEvent<string>).data) as ReviewUpdatedEvent;
          this.zone.run(() => subscriber.next({ type: 'review-updated', data }));
        } catch (error) {
          console.error('Evento de revisão inválido', error);
        }
      };

      source.addEventListener('open', onOpen);
      source.addEventListener('review-updated', onUpdate);

      return () => {
        source.removeEventListener('open', onOpen);
        source.removeEventListener('review-updated', onUpdate);
        source.close();
      };
    });
  }
}

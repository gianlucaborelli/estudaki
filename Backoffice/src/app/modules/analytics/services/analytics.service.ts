import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AnalyticsQuestions, AnalyticsVisits } from '../models/analytics.models';

@Injectable({ providedIn: 'root' })
export class AnalyticsService {
  private http = inject(HttpClient);

  getVisits(from?: string, to?: string): Observable<AnalyticsVisits> {
    return this.http.get<AnalyticsVisits>('/api/backoffice/analytics/visits', {
      params: this.periodParams(from, to),
      withCredentials: true,
    });
  }

  getQuestions(from?: string, to?: string): Observable<AnalyticsQuestions> {
    return this.http.get<AnalyticsQuestions>('/api/backoffice/analytics/questions', {
      params: this.periodParams(from, to),
      withCredentials: true,
    });
  }

  private periodParams(from?: string, to?: string): HttpParams {
    let params = new HttpParams();
    if (from) {
      params = params.set('from', from);
    }
    if (to) {
      params = params.set('to', to);
    }
    return params;
  }
}

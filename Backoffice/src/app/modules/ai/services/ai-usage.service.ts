import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { AiUsageFilter, AiUsageReport } from '../models/ai-usage';

@Service()
export class AiUsageService {
  private readonly http = inject(HttpClient);

  getUsage(filter: AiUsageFilter): Observable<AiUsageReport> {
    let params = new HttpParams().set('from', filter.from).set('to', filter.to);
    if (filter.type) {
      params = params.set('type', filter.type);
    }
    if (filter.model) {
      params = params.set('model', filter.model);
    }
    if (filter.reference) {
      params = params.set('reference', filter.reference);
    }

    return this.http.get<AiUsageReport>('/api/ai/consultations/usage', {
      params,
      withCredentials: true,
    });
  }
}

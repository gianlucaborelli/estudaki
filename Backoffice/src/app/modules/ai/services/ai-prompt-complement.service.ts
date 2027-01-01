import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { ExamCategory } from '../../exams/models/exam-category';
import { AiPromptDetail, AiPromptSaveResult } from '../models/ai-prompt';
import {
  AiPromptComplementActiveRequest,
  AiPromptComplementCategory,
  AiPromptComplementCreateRequest,
  AiPromptComplementOrderRequest,
  AiPromptComplementSaveRequest,
  AiPromptPreview,
} from '../models/ai-prompt-complement';

const BASE_URL = '/api/ai/prompt-complements';
const OPTIONS = { withCredentials: true };

/** Complementos por categoria; o detalhe e o histórico de um deles vêm do `AiPromptService`. */
@Service()
export class AiPromptComplementService {
  private readonly http = inject(HttpClient);

  list(prompt: string): Observable<AiPromptComplementCategory[]> {
    return this.http.get<AiPromptComplementCategory[]>(BASE_URL, {
      ...OPTIONS,
      params: { prompt },
    });
  }

  create(request: AiPromptComplementCreateRequest): Observable<AiPromptDetail> {
    return this.http.post<AiPromptDetail>(BASE_URL, request, OPTIONS);
  }

  save(name: string, request: AiPromptComplementSaveRequest): Observable<AiPromptSaveResult> {
    return this.http.put<AiPromptSaveResult>(this.url(name), request, OPTIONS);
  }

  setActive(name: string, request: AiPromptComplementActiveRequest): Observable<AiPromptDetail> {
    return this.http.put<AiPromptDetail>(`${this.url(name)}/active`, request, OPTIONS);
  }

  delete(name: string, expectedRevision: number): Observable<void> {
    return this.http.delete<void>(this.url(name), { ...OPTIONS, params: { expectedRevision } });
  }

  reorder(request: AiPromptComplementOrderRequest): Observable<AiPromptComplementCategory> {
    return this.http.put<AiPromptComplementCategory>(`${BASE_URL}/order`, request, OPTIONS);
  }

  preview(prompt: string, category: ExamCategory): Observable<AiPromptPreview> {
    return this.http.get<AiPromptPreview>(`${BASE_URL}/preview`, {
      ...OPTIONS,
      params: { prompt, category },
    });
  }

  private url(name: string): string {
    return `${BASE_URL}/${encodeURIComponent(name)}`;
  }
}

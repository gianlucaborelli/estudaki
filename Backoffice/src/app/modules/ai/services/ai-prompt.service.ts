import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AiPromptDetail,
  AiPromptHistory,
  AiPromptRevertRequest,
  AiPromptSaveRequest,
  AiPromptSaveResult,
  AiPromptSummary,
  AiPromptVersion,
} from '../models/ai-prompt';

const BASE_URL = '/api/ai/prompts';
const OPTIONS = { withCredentials: true };

@Service()
export class AiPromptService {
  private readonly http = inject(HttpClient);

  list(): Observable<AiPromptSummary[]> {
    return this.http.get<AiPromptSummary[]>(BASE_URL, OPTIONS);
  }

  get(name: string): Observable<AiPromptDetail> {
    return this.http.get<AiPromptDetail>(this.url(name), OPTIONS);
  }

  save(name: string, request: AiPromptSaveRequest): Observable<AiPromptSaveResult> {
    return this.http.put<AiPromptSaveResult>(this.url(name), request, OPTIONS);
  }

  history(name: string): Observable<AiPromptHistory> {
    return this.http.get<AiPromptHistory>(`${this.url(name)}/versions`, OPTIONS);
  }

  version(name: string, hash: string): Observable<AiPromptVersion> {
    return this.http.get<AiPromptVersion>(`${this.url(name)}/versions/${hash}`, OPTIONS);
  }

  revert(name: string, request: AiPromptRevertRequest): Observable<AiPromptDetail> {
    return this.http.post<AiPromptDetail>(`${this.url(name)}/revert`, request, OPTIONS);
  }

  private url(name: string): string {
    return `${BASE_URL}/${encodeURIComponent(name)}`;
  }
}

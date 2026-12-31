import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';
import { AiPromptService } from './ai-prompt.service';

describe('AiPromptService', () => {
  let service: AiPromptService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AiPromptService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function expectRequest(
    call: Observable<unknown>,
    method: string,
    url: string,
    body: unknown = null,
  ) {
    call.subscribe();
    const request = http.expectOne(url).request;
    expect(request.method).toBe(method);
    expect(request.withCredentials).toBe(true);
    expect(request.body).toEqual(body);
  }

  it('calls the endpoints of the contract', () => {
    const save = { content: 'texto', description: null, expectedRevision: 3 };
    const revert = { hash: 'abc', expectedRevision: 3 };

    expectRequest(service.list(), 'GET', '/api/ai/prompts');
    expectRequest(service.get('review-question'), 'GET', '/api/ai/prompts/review-question');
    expectRequest(
      service.save('review-question', save),
      'PUT',
      '/api/ai/prompts/review-question',
      save,
    );
    expectRequest(
      service.history('review-question'),
      'GET',
      '/api/ai/prompts/review-question/versions',
    );
    expectRequest(
      service.version('review-question', 'abc'),
      'GET',
      '/api/ai/prompts/review-question/versions/abc',
    );
    expectRequest(
      service.revert('review-question', revert),
      'POST',
      '/api/ai/prompts/review-question/revert',
      revert,
    );
  });

  it('escapes the name', () => {
    expectRequest(service.get('a/b'), 'GET', '/api/ai/prompts/a%2Fb');
  });
});

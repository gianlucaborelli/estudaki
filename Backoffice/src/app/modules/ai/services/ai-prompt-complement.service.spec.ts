import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';
import { ExamCategory } from '../../exams/models/exam-category';
import { AiPromptComplementService } from './ai-prompt-complement.service';

const URL = '/api/ai/prompt-complements';

describe('AiPromptComplementService', () => {
  let service: AiPromptComplementService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AiPromptComplementService);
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
    const request = http.expectOne((item) => item.urlWithParams === url).request;
    expect(request.method).toBe(method);
    expect(request.withCredentials).toBe(true);
    expect(request.body).toEqual(body);
  }

  it('calls the endpoints of the contract', () => {
    const category = ExamCategory.BarExam;
    const create = {
      prompt: 'review-question',
      category,
      title: 'OAB',
      content: 'texto',
      isActive: true,
    };
    const save = { title: 'OAB', content: 'texto', expectedRevision: 3 };
    const active = { isActive: false, expectedRevision: 3 };
    const order = { prompt: 'review-question', category, names: ['c2', 'c1'], expectedRevision: 2 };

    expectRequest(service.list('review-question'), 'GET', `${URL}?prompt=review-question`);
    expectRequest(service.create(create), 'POST', URL, create);
    expectRequest(service.save('c1', save), 'PUT', `${URL}/c1`, save);
    expectRequest(service.setActive('c1', active), 'PUT', `${URL}/c1/active`, active);
    expectRequest(service.delete('c1', 3), 'DELETE', `${URL}/c1?expectedRevision=3`);
    expectRequest(service.reorder(order), 'PUT', `${URL}/order`, order);
    expectRequest(
      service.preview('review-question', category),
      'GET',
      `${URL}/preview?prompt=review-question&category=BarExam`,
    );
  });
});

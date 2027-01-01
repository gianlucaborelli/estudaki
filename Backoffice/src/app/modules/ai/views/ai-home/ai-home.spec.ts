import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { routes } from '../../../../app.routes';
import { AiPromptService } from '../../services/ai-prompt.service';

@Component({ template: 'uso' })
class UsagePage {}

@Component({ template: 'detalhe' })
class DetailPage {}

/** As rotas reais de IA, sem os guards e com as telas pesadas trocadas. */
function aiRoutes(): Routes {
  const pages: Record<string, unknown> = { usage: UsagePage, 'ai/prompts/:name': DetailPage };
  const open = (list: Routes): Routes =>
    list.map((route) => ({
      ...route,
      canActivate: undefined,
      canDeactivate: undefined,
      ...(pages[route.path!] ? { loadComponent: () => pages[route.path!] as never } : {}),
      ...(route.children ? { children: open(route.children) } : {}),
    }));
  const children = routes.find((route) => route.children)!.children!;
  return open(children.filter((route) => route.path?.startsWith('ai')));
}

describe('AiHome', () => {
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(aiRoutes()),
        { provide: AiPromptService, useValue: { list: () => of([]) } },
      ],
    });
    harness = await RouterTestingHarness.create();
  });

  const element = () => harness.fixture.nativeElement as HTMLElement;
  const tabs = () => Array.from(element().querySelectorAll<HTMLAnchorElement>('[role=tab]'));
  const selected = () =>
    tabs()
      .filter((tab) => tab.getAttribute('aria-selected') === 'true')
      .map((tab) => tab.textContent?.trim());

  async function open(url: string): Promise<void> {
    await harness.navigateByUrl(url);
    await harness.fixture.whenStable();
  }

  it('opens the prompts tab first', async () => {
    await open('/ai');

    expect(TestBed.inject(Router).url).toBe('/ai/prompts');
    expect(tabs().map((tab) => tab.textContent?.trim())).toEqual(['Prompts', 'Uso']);
    expect(selected()).toEqual(['Prompts']);
    expect(element().querySelector('app-ai-prompt-list')).not.toBeNull();
  });

  it('opens the usage tab by its address and by a click', async () => {
    await open('/ai/usage');
    expect(selected()).toEqual(['Uso']);
    expect(element().textContent).toContain('uso');

    await open('/ai/prompts');
    tabs()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/ai/usage');
    expect(selected()).toEqual(['Uso']);
  });

  it('shows a prompt without the tabs', async () => {
    await open('/ai/prompts/review-question');

    expect(element().textContent).toContain('detalhe');
    expect(tabs()).toHaveLength(0);
  });
});

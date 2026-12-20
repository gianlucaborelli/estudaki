import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

let consent = true;
vi.mock('$lib/consent/cookie-consent', () => ({ hasAnalyticsConsent: () => consent }));

type Service = typeof import('./analytics.service');

const SESSION = '/api/analytics/session';
const VIEW = '/api/analytics/questions/q1/views';

/** Respostas dos eventos: com ou sem sessão ativa. */
let sessionActive = true;
let fetchMock: ReturnType<typeof vi.fn>;

function calls(path: string, method = 'POST'): number {
	return fetchMock.mock.calls.filter(
		([url, init]) => url === path && (init as RequestInit).method === method
	).length;
}

async function flush(): Promise<void> {
	for (let i = 0; i < 10; i++) await new Promise((resolve) => setTimeout(resolve, 0));
}

async function load(): Promise<Service> {
	vi.resetModules();
	return import('./analytics.service');
}

beforeEach(() => {
	consent = true;
	sessionActive = true;
	fetchMock = vi.fn(async (url: string) =>
		url === SESSION
			? new Response(null, { status: 200 })
			: Response.json({ sessionActive: consent && sessionActive })
	);
	vi.stubGlobal('fetch', fetchMock);
});

afterEach(() => {
	vi.unstubAllGlobals();
	vi.useRealTimers();
});

describe('sessão', () => {
	it('cria a sessão antes do primeiro evento de quem consentiu', async () => {
		const service = await load();

		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(SESSION)).toBe(1);
		expect(calls(VIEW)).toBe(1);
		expect(fetchMock.mock.calls[0][0]).toBe(SESSION);
	});

	it('mantém a sessão enquanto há eventos, mesmo depois de 30 minutos', async () => {
		vi.useFakeTimers({ toFake: ['Date'] });
		const service = await load();

		for (let minute = 0; minute <= 60; minute += 10) {
			vi.setSystemTime(new Date(2026, 11, 19, 10, minute));
			service.trackQuestionAttempt('q1', 'A');
			await flush();
		}

		expect(calls(SESSION)).toBe(1);
	});

	it('recria a sessão quando o servidor diz que ela não está mais ativa', async () => {
		const service = await load();
		service.trackQuestionAttempt('q1', 'A');
		await flush();

		sessionActive = false;
		service.trackQuestionAttempt('q2', 'B');
		await flush();
		sessionActive = true;
		service.trackQuestionAttempt('q3', 'C');
		await flush();

		expect(calls(SESSION)).toBe(2);
		// O evento anônimo já foi contado pelo servidor: não é reenviado.
		expect(calls('/api/analytics/questions/q2/attempts')).toBe(1);
	});

	it('sem consentimento não cria sessão', async () => {
		consent = false;
		const service = await load();

		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(SESSION)).toBe(0);
		expect(calls(VIEW)).toBe(1);
	});
});

describe('visualizações', () => {
	it('conta a mesma questão uma vez por sessão', async () => {
		const service = await load();

		service.trackQuestionView('q1', 'Direct');
		service.trackQuestionView('q1', 'Direct');
		await flush();
		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(VIEW)).toBe(1);
	});

	it('sem consentimento conta a mesma questão uma vez por carregamento da página', async () => {
		consent = false;
		const service = await load();

		service.trackQuestionView('q1', 'Search');
		service.trackQuestionView('q1', 'Search');
		await flush();

		expect(calls(VIEW)).toBe(1);
	});

	it('contextos diferentes são eventos diferentes', async () => {
		const service = await load();

		service.trackQuestionView('q1', 'Search');
		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(VIEW)).toBe(2);
	});

	it('conta de novo numa sessão nova', async () => {
		const service = await load();
		service.trackQuestionView('q1', 'Direct');
		await flush();

		sessionActive = false;
		service.trackQuestionAttempt('q2', 'B');
		await flush();
		sessionActive = true;
		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(VIEW)).toBe(2);
	});

	it('uma falha de rede não impede uma nova tentativa', async () => {
		const service = await load();
		fetchMock.mockImplementationOnce(async () => new Response(null, { status: 200 }));
		fetchMock.mockImplementationOnce(async () => {
			throw new TypeError('offline');
		});

		service.trackQuestionView('q1', 'Direct');
		await flush();
		service.trackQuestionView('q1', 'Direct');
		await flush();

		expect(calls(VIEW)).toBe(2);
	});
});

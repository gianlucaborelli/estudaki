import { hasAnalyticsConsent } from '$lib/consent/cookie-consent';

/** A sessão no servidor expira após 30 min sem eventos; renovamos antes disso. */
const SESSION_REFRESH_MS = 25 * 60 * 1000;

let sessionInitialization: Promise<void> | undefined;
let lastSessionActivity = 0;

async function send(path: string, method: 'POST' | 'DELETE', body?: unknown): Promise<void> {
	const response = await fetch(path, {
		method,
		credentials: 'include',
		headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
		body: body === undefined ? undefined : JSON.stringify(body)
	});

	if (!response.ok) {
		throw new Error(`Analytics request failed with status ${response.status}`);
	}

	await response.arrayBuffer();
}

/** Cria ou renova a sessão de quem consentiu com cookies de estatística. */
function ensureSession(): Promise<void> {
	if (Date.now() - lastSessionActivity > SESSION_REFRESH_MS) {
		sessionInitialization = undefined;
	}

	sessionInitialization ??= send('/api/analytics/session', 'POST')
		.then(() => {
			lastSessionActivity = Date.now();
		})
		.catch(() => {
			sessionInitialization = undefined;
		});

	return sessionInitialization;
}

/**
 * Chamado com o consentimento de estatísticas: a cada carregamento (changed = false) e quando
 * o visitante muda a escolha (changed = true).
 */
export function onAnalyticsConsentChanged(accepted: boolean, changed: boolean): void {
	if (accepted) {
		void ensureSession();
		return;
	}

	sessionInitialization = undefined;
	lastSessionActivity = 0;
	if (changed) {
		void send('/api/analytics/session', 'DELETE').catch(() => undefined);
	}
}

/**
 * Com consentimento, o evento é ligado à sessão (que é renovada a cada evento). Sem
 * consentimento, é enviado sem cookies e contado de forma anônima.
 */
function track(path: string, body: unknown): void {
	const ready = hasAnalyticsConsent() ? ensureSession() : Promise.resolve();
	void ready
		.then(() => send(path, 'POST', body))
		.then(() => {
			if (hasAnalyticsConsent()) lastSessionActivity = Date.now();
		})
		.catch(() => undefined);
}

export type QuestionViewContext = 'Search' | 'Direct';

export function trackQuestionView(questionId: string, context: QuestionViewContext): void {
	track(`/api/analytics/questions/${encodeURIComponent(questionId)}/views`, { context });
}

export function trackQuestionAttempt(questionId: string, optionSelected: string): void {
	track(`/api/analytics/questions/${encodeURIComponent(questionId)}/attempts`, {
		optionSelected
	});
}

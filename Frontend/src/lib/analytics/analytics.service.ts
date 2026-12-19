import { hasAnalyticsConsent } from '$lib/consent/cookie-consent';

/** A sessão no servidor expira após 30 min sem eventos; renovamos antes disso. */
const SESSION_REFRESH_MS = 25 * 60 * 1000;

let sessionInitialization: Promise<void> | undefined;
let lastSessionActivity = 0;
let sessionPending = false;
/** Visualizações já enviadas (questão + contexto) na sessão atual ou, sem sessão, neste carregamento. */
const viewed = new Set<string>();

async function send(path: string, method: 'POST' | 'DELETE', body?: unknown): Promise<Response> {
	const response = await fetch(path, {
		method,
		credentials: 'include',
		headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
		body: body === undefined ? undefined : JSON.stringify(body)
	});

	if (!response.ok) {
		throw new Error(`Analytics request failed with status ${response.status}`);
	}

	return response;
}

/** Esquece a sessão: o próximo evento cria outra, e as visualizações voltam a contar. */
function resetSession(): void {
	sessionInitialization = undefined;
	lastSessionActivity = 0;
	viewed.clear();
}

/** O servidor diz se o evento foi ligado a uma sessão ativa. */
async function sessionWasActive(response: Response): Promise<boolean> {
	try {
		const body = (await response.json()) as { sessionActive?: unknown };
		return body.sessionActive === true;
	} catch {
		return false;
	}
}

/** Cria ou renova a sessão de quem consentiu com cookies de estatística. */
function ensureSession(): Promise<void> {
	if (!sessionPending && Date.now() - lastSessionActivity > SESSION_REFRESH_MS) {
		// Depois de um tempo parado a sessão pode ser outra: as visualizações voltam a contar.
		if (lastSessionActivity !== 0) viewed.clear();
		sessionInitialization = undefined;
	}

	if (!sessionInitialization) {
		sessionPending = true;
		sessionInitialization = send('/api/analytics/session', 'POST')
			.then(() => {
				lastSessionActivity = Date.now();
			})
			.catch(() => {
				sessionInitialization = undefined;
			})
			.finally(() => {
				sessionPending = false;
			});
	}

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

	resetSession();
	if (changed) {
		void send('/api/analytics/session', 'DELETE').catch(() => undefined);
	}
}

/**
 * Com consentimento, o evento é ligado à sessão (que é renovada a cada evento). Se o servidor
 * responde que a sessão não está mais ativa, o evento já foi contado como anônimo (não é
 * reenviado) e o próximo cria uma sessão nova. Sem consentimento, o evento é sempre anônimo.
 */
function track(path: string, body: unknown): Promise<void> {
	const withSession = hasAnalyticsConsent();
	const ready = withSession ? ensureSession() : Promise.resolve();
	return ready
		.then(() => send(path, 'POST', body))
		.then(async (response) => {
			if (!withSession) return;
			if (await sessionWasActive(response)) lastSessionActivity = Date.now();
			else resetSession();
		});
}

export type QuestionViewContext = 'Search' | 'Direct';

/** Conta a questão uma vez por sessão (sem consentimento, uma vez por carregamento da página). */
export function trackQuestionView(questionId: string, context: QuestionViewContext): void {
	const key = `${context}:${questionId}`;
	if (viewed.has(key)) return;

	viewed.add(key);
	track(`/api/analytics/questions/${encodeURIComponent(questionId)}/views`, { context }).catch(() =>
		viewed.delete(key)
	);
}

export function trackQuestionAttempt(questionId: string, optionSelected: string): void {
	track(`/api/analytics/questions/${encodeURIComponent(questionId)}/attempts`, {
		optionSelected
	}).catch(() => undefined);
}

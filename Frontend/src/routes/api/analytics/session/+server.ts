import { hasAnalyticsConsent } from '$lib/server/analytics-consent';
import { clearAnalyticsCookies, proxyAnalytics } from '$lib/server/analytics-proxy';
import type { RequestHandler } from './$types';

/** Só cria sessão para quem aceitou cookies de estatística. */
export const POST: RequestHandler = ({ request, cookies, getClientAddress }) =>
	hasAnalyticsConsent(cookies)
		? proxyAnalytics(request, cookies, getClientAddress, '/api/analytics/session')
		: new Response(null, { status: 204 });

/** Consentimento retirado: apaga visitor_id e session_id deste navegador. */
export const DELETE: RequestHandler = ({ cookies }) => {
	clearAnalyticsCookies(cookies);
	return new Response(null, { status: 204 });
};

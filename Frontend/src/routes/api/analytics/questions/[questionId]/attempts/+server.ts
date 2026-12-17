import { proxyAnalytics } from '$lib/server/analytics-proxy';
import type { RequestHandler } from './$types';

export const POST: RequestHandler = ({ request, cookies, params, getClientAddress }) =>
	proxyAnalytics(
		request,
		cookies,
		getClientAddress,
		`/api/analytics/questions/${encodeURIComponent(params.questionId)}/attempts`
	);

import { proxyAnalytics } from '$lib/server/analytics-proxy';
import type { RequestHandler } from './$types';

export const POST: RequestHandler = ({ request, cookies }) =>
    proxyAnalytics(request, cookies, '/api/analytics/session');

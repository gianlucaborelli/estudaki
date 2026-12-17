import { API_URL } from '$env/static/private';
import type { Cookies } from '@sveltejs/kit';
import { hasAnalyticsConsent } from './analytics-consent';
import { clientAddressHeaders } from './client-address';

const ANALYTICS_COOKIES = new Set(['visitor_id', 'session_id']);

/**
 * Repassa eventos de analytics para a API. Os cookies visitor_id/session_id ficam no domínio
 * do Frontend: só eles são enviados à API e os Set-Cookie dela são reaplicados aqui.
 * Sem consentimento para estatísticas, eles não são enviados nem gravados (o evento é anônimo)
 * e os que sobraram de antes são apagados.
 */
export async function proxyAnalytics(
	request: Request,
	cookies: Cookies,
	getClientAddress: () => string,
	path: string
): Promise<Response> {
	const consented = hasAnalyticsConsent(cookies);
	if (!consented) {
		clearAnalyticsCookies(cookies);
	}

	const headers = new Headers(clientAddressHeaders(getClientAddress));
	const contentType = request.headers.get('content-type');
	const analyticsCookies = [...ANALYTICS_COOKIES]
		.filter(() => consented)
		.map((name) => [name, cookies.get(name)] as const)
		.filter(([, value]) => value)
		.map(([name, value]) => `${name}=${value}`);

	if (analyticsCookies.length > 0) {
		headers.set('cookie', analyticsCookies.join('; '));
	}

	if (contentType) {
		headers.set('content-type', contentType);
	}

	const upstreamResponse = await fetch(`${API_URL}${path}`, {
		method: request.method,
		headers,
		body: request.method === 'GET' || request.method === 'HEAD' ? undefined : await request.text()
	});

	if (consented) {
		for (const setCookie of upstreamResponse.headers.getSetCookie()) {
			applyUpstreamCookie(cookies, setCookie);
		}
	}

	const responseHeaders = new Headers();
	const upstreamContentType = upstreamResponse.headers.get('content-type');
	if (upstreamContentType) {
		responseHeaders.set('content-type', upstreamContentType);
	}

	const body =
		upstreamResponse.status === 204 ||
		upstreamResponse.status === 205 ||
		upstreamResponse.status === 304
			? undefined
			: await upstreamResponse.arrayBuffer();

	return new Response(body, {
		status: upstreamResponse.status,
		headers: responseHeaders
	});
}

/** Apaga os cookies de analytics (consentimento retirado). */
export function clearAnalyticsCookies(cookies: Cookies): void {
	for (const name of ANALYTICS_COOKIES) {
		cookies.delete(name, { path: '/' });
	}
}

function applyUpstreamCookie(cookies: Cookies, setCookie: string): void {
	const [pair, ...attributes] = setCookie.split(';');
	const separatorIndex = pair.indexOf('=');
	if (separatorIndex <= 0) return;

	const name = pair.slice(0, separatorIndex).trim();
	const value = pair.slice(separatorIndex + 1).trim();
	if (!ANALYTICS_COOKIES.has(name)) return;

	const maxAgeAttribute = attributes
		.map((attribute) => attribute.trim().split('='))
		.find(([key]) => key.toLowerCase() === 'max-age');
	const maxAge = maxAgeAttribute ? Number(maxAgeAttribute[1]) : undefined;

	// A API expira o cookie (Max-Age=0) quando a sessão acabou.
	if (!value || maxAge === 0) {
		cookies.delete(name, { path: '/' });
		return;
	}

	cookies.set(name, value, {
		httpOnly: true,
		secure: process.env.NODE_ENV === 'production',
		sameSite: 'lax',
		path: '/',
		maxAge: maxAge && maxAge > 0 ? maxAge : undefined
	});
}

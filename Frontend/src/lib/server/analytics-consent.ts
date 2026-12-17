import type { Cookies } from '@sveltejs/kit';

/** Mesmo nome de cookie e categoria configurados em $lib/consent/cookie-consent. */
const CONSENT_COOKIE = 'cc_cookie';
const ANALYTICS_CATEGORY = 'analytics';

/**
 * Lê no servidor o consentimento gravado pelo vanilla-cookieconsent. Os cookies de analytics
 * são httpOnly e o JavaScript do banner não consegue apagá-los; por isso o servidor só os usa
 * (e os mantém) quando a categoria de estatísticas foi aceita.
 */
export function hasAnalyticsConsent(cookies: Cookies): boolean {
	const raw = cookies.get(CONSENT_COOKIE);
	if (!raw) return false;

	try {
		const consent = JSON.parse(raw) as { categories?: unknown };
		return Array.isArray(consent.categories) && consent.categories.includes(ANALYTICS_CATEGORY);
	} catch {
		return false;
	}
}

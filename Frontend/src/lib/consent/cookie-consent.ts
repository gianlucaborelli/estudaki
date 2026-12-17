import 'vanilla-cookieconsent/dist/cookieconsent.css';
import * as CookieConsent from 'vanilla-cookieconsent';

export const ANALYTICS_CATEGORY = 'analytics';
const CONSENT_COOKIE = 'cc_cookie';

/** changed = true quando o visitante acabou de mudar a escolha (não em cada carregamento). */
type ConsentListener = (analyticsAccepted: boolean, changed: boolean) => void;

let started = false;

/**
 * Aviso de cookies discreto (canto inferior). Categorias: essenciais (sempre ativos) e
 * estatísticas (analytics próprio do EstudaKi). Sem aceite, o analytics só conta eventos
 * anônimos, sem cookies.
 */
export function startCookieConsent(onChange: ConsentListener): void {
	if (started) return;
	started = true;

	const notify = (changed: boolean) => () =>
		onChange(CookieConsent.acceptedCategory(ANALYTICS_CATEGORY), changed);

	void CookieConsent.run({
		cookie: { name: CONSENT_COOKIE, expiresAfterDays: 182, sameSite: 'Lax' },
		guiOptions: {
			consentModal: { layout: 'box inline', position: 'bottom right', equalWeightButtons: true },
			preferencesModal: { layout: 'box', equalWeightButtons: true }
		},
		categories: {
			necessary: { enabled: true, readOnly: true },
			[ANALYTICS_CATEGORY]: {
				autoClear: { cookies: [{ name: 'visitor_id' }, { name: 'session_id' }] }
			}
		},
		onConsent: notify(false),
		onChange: notify(true),
		language: {
			default: 'pt',
			translations: {
				pt: {
					consentModal: {
						title: 'Cookies no EstudaKi',
						description:
							'Usamos cookies essenciais para o site funcionar e, com a sua permissão, cookies de estatística para entender quais questões são mais estudadas. Não usamos cookies de terceiros nem de publicidade.',
						acceptAllBtn: 'Aceitar',
						acceptNecessaryBtn: 'Recusar',
						showPreferencesBtn: 'Gerenciar preferências'
					},
					preferencesModal: {
						title: 'Preferências de cookies',
						acceptAllBtn: 'Aceitar todos',
						acceptNecessaryBtn: 'Recusar todos',
						savePreferencesBtn: 'Salvar preferências',
						closeIconLabel: 'Fechar',
						sections: [
							{
								description:
									'Escolha quais cookies o EstudaKi pode usar. Você pode mudar de ideia a qualquer momento pelo link "Preferências de cookies" no rodapé.'
							},
							{
								title: 'Essenciais',
								description:
									'Necessários para o funcionamento do site, como guardar esta escolha. Não podem ser desativados.',
								linkedCategory: 'necessary'
							},
							{
								title: 'Estatísticas',
								description:
									'Um identificador anônimo de visitante (1 ano) e de sessão (30 minutos) para medir visitas e o uso das questões. Sem eles, contamos apenas acessos anônimos, sem identificar você.',
								linkedCategory: ANALYTICS_CATEGORY
							}
						]
					}
				}
			}
		}
	});
}

/**
 * Lê o consentimento direto do cookie gravado pelo banner, para funcionar mesmo antes de o
 * banner iniciar (os efeitos dos componentes filhos rodam antes do efeito do layout).
 */
export function hasAnalyticsConsent(): boolean {
	if (started) return CookieConsent.acceptedCategory(ANALYTICS_CATEGORY);
	if (typeof document === 'undefined') return false;

	const raw = document.cookie
		.split('; ')
		.find((cookie) => cookie.startsWith(`${CONSENT_COOKIE}=`))
		?.slice(CONSENT_COOKIE.length + 1);
	if (!raw) return false;

	try {
		const consent = JSON.parse(decodeURIComponent(raw)) as { categories?: unknown };
		return Array.isArray(consent.categories) && consent.categories.includes(ANALYTICS_CATEGORY);
	} catch {
		return false;
	}
}

export function showCookiePreferences(): void {
	CookieConsent.showPreferences();
}

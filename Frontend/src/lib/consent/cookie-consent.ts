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
							'Usamos cookies para o site funcionar e, com a sua permissão, para melhorar o EstudaKi.',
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
									'Escolha quais cookies o EstudaKi pode usar. Você pode mudar a escolha quando quiser em "Preferências de cookies", no rodapé.'
							},
							{
								title: 'Essenciais',
								description:
									'Necessários para o site funcionar, como guardar esta escolha (6 meses). Não podem ser desativados.',
								linkedCategory: 'necessary'
							},
							{
								title: 'Estatísticas',
								description:
									'Guardam um identificador anônimo de visitante (1 ano) e de sessão (30 minutos) para medir visitas e quais questões são vistas e respondidas. Não usamos cookies de terceiros nem de publicidade. Sem eles, contamos apenas acessos anônimos.',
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

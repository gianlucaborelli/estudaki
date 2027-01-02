import { API_URL } from '$env/static/private';

/**
 * Chama a API a partir do servidor. As mensagens de erro vêm no idioma do site, qualquer que seja
 * o do navegador do visitante.
 */
export function apiFetch(
	fetch: typeof globalThis.fetch,
	path: string,
	init: RequestInit = {}
): Promise<Response> {
	const headers = new Headers(init.headers);
	headers.set('Accept-Language', 'pt-BR');
	return fetch(`${API_URL}${path}`, { ...init, headers });
}

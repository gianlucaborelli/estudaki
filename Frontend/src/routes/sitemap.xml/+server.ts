import { apiFetch } from '$lib/server/api';
import type { RequestHandler } from './$types';

export const GET: RequestHandler = async ({ fetch }) => {
	const response = await apiFetch(fetch, '/sitemap.xml');

	if (!response.ok) {
		return new Response('Sitemap indisponível', { status: response.status });
	}

	return new Response(response.body, {
		status: response.status,
		headers: {
			'Content-Type': 'application/xml'
		}
	});
};

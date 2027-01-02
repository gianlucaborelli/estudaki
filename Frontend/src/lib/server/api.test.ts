import { describe, expect, it, vi } from 'vitest';
import { apiFetch } from './api';

vi.mock('$env/static/private', () => ({ API_URL: 'http://api.test' }));

describe('apiFetch', () => {
	it('pede as mensagens em português e preserva o resto da chamada', async () => {
		const fetchMock = vi.fn(async () => new Response());

		await apiFetch(fetchMock, '/api/contacts', {
			method: 'POST',
			headers: { 'Content-Type': 'application/json', 'X-Forwarded-For': '203.0.113.7' },
			body: '{}'
		});

		const [url, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
		expect(url).toBe('http://api.test/api/contacts');
		expect(init).toMatchObject({ method: 'POST', body: '{}' });
		expect(Object.fromEntries(init.headers as Headers)).toEqual({
			'accept-language': 'pt-BR',
			'content-type': 'application/json',
			'x-forwarded-for': '203.0.113.7'
		});
	});

	it('não deixa o idioma recebido passar', async () => {
		const fetchMock = vi.fn(async () => new Response());
		await apiFetch(fetchMock, '/x', { headers: { 'accept-language': 'en-US' } });
		const [, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
		expect((init.headers as Headers).get('accept-language')).toBe('pt-BR');
	});
});

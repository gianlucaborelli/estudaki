import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { actions } from './+page.server';

vi.mock('$env/static/private', () => ({ API_URL: 'http://api.test' }));

const values = { name: 'Ana', email: 'ana@exemplo.com', message: 'Oi', canBeReplied: false };

async function send(fetch: () => Promise<Response>) {
	const body = new FormData();
	for (const [name, value] of Object.entries(values)) body.set(name, String(value));
	return actions.default({
		request: new Request('http://site.test/contact', { method: 'POST', body }),
		fetch,
		getClientAddress: () => '203.0.113.7'
	} as unknown as Parameters<typeof actions.default>[0]);
}

beforeEach(() => {
	vi.spyOn(console, 'error').mockImplementation(() => undefined);
});

afterEach(() => {
	vi.restoreAllMocks();
});

describe('envio do contato', () => {
	it('mostra o erro da API no campo e devolve o que foi digitado', async () => {
		const result = await send(async () =>
			Response.json(
				{
					code: 'validation.failed',
					detail: 'Há campos inválidos.',
					traceId: 'trace-1',
					errors: { email: ['E-mail inválido.'] }
				},
				{ status: 400 }
			)
		);

		expect(result).toMatchObject({
			status: 400,
			data: { errors: { email: 'E-mail inválido.' }, values }
		});
		expect(JSON.stringify(result)).not.toContain('trace-1');
	});

	it('usa 500 e a mensagem genérica quando a API não responde', async () => {
		const result = await send(async () => {
			throw new TypeError('fetch failed');
		});

		expect(result).toMatchObject({
			status: 500,
			data: {
				errors: { general: 'Não foi possível enviar sua mensagem. Tente novamente.' },
				values
			}
		});
	});

	it('confirma o envio', async () => {
		expect(await send(async () => new Response(null, { status: 201 }))).toEqual({ success: true });
	});
});

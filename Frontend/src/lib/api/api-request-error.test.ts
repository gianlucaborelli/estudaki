import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiRequestError, readApiError, toFormErrors } from './api-request-error';

const FIELDS = ['name', 'email'] as const;

const problem = (status: number, body: Record<string, unknown>) =>
	Response.json({ title: 'English', status, traceId: 'trace-1', ...body }, { status });
const validation = (errors: unknown) =>
	problem(400, { code: 'validation.failed', detail: 'Há campos inválidos.', errors });
const form = async (response: Response) =>
	toFormErrors(await readApiError(response, 'Failed'), FIELDS, 'Genérica.');

beforeEach(() => {
	vi.spyOn(console, 'error').mockImplementation(() => undefined);
});

afterEach(() => {
	vi.restoreAllMocks();
});

describe('readApiError', () => {
	it('lê o código e o texto, e deixa o traceId só no log', async () => {
		const error = await readApiError(
			problem(429, { code: 'rate_limit.exceeded', detail: 'Aguarde um minuto.' }),
			'Failed'
		);

		expect(error).toMatchObject({
			status: 429,
			code: 'rate_limit.exceeded',
			detail: 'Aguarde um minuto.',
			fieldErrors: {}
		});
		expect(JSON.stringify({ ...error, message: error.message })).not.toContain('trace-1');
		expect(console.error).toHaveBeenCalledWith('Failed', {
			status: 429,
			code: 'rate_limit.exceeded',
			traceId: 'trace-1'
		});
	});

	it.each([
		['HTML', new Response('<html></html>', { status: 502 })],
		['vazio', new Response(null, { status: 502 })],
		['nulo', Response.json(null, { status: 502 })],
		['sem code', problem(502, { detail: 'Raw' })],
		['sem detail', problem(502, { code: 'a.b' })]
	])('não usa o texto de um corpo inválido: %s', async (_, response) => {
		const error = await readApiError(response, 'Failed');
		expect(error.status).toBe(502);
		expect(error.code).toBeUndefined();
		expect(error.detail).toBeUndefined();
	});
});

describe('toFormErrors', () => {
	it('põe cada mensagem no seu campo, sem alerta geral', async () => {
		expect(await form(validation({ name: ['Curto.', 'Inválido.'], email: ['Errado.'] }))).toEqual({
			status: 400,
			errors: { name: 'Curto. Inválido.', email: 'Errado.' }
		});
	});

	it('mostra no alerta geral o que não é do formulário', async () => {
		expect(await form(validation({ name: ['Curto.'], questionId: ['Questão inválida.'] }))).toEqual(
			{ status: 400, errors: { name: 'Curto.', general: 'Questão inválida.' } }
		);
	});

	it.each([undefined, null, {}, { name: [] }])(
		'usa o texto geral sem campos: %j',
		async (errors) => {
			expect(await form(validation(errors))).toEqual({
				status: 400,
				errors: { general: 'Há campos inválidos.' }
			});
		}
	);

	it('mantém o status e o texto dos demais erros', async () => {
		expect(
			await form(problem(404, { code: 'question.not_found', detail: 'A questão não existe.' }))
		).toEqual({ status: 404, errors: { general: 'A questão não existe.' } });
	});

	it('usa a mensagem do formulário sem texto da API', () => {
		expect(toFormErrors(new ApiRequestError('Failed', 502), FIELDS, 'Genérica.')).toEqual({
			status: 502,
			errors: { general: 'Genérica.' }
		});
		expect(toFormErrors(new TypeError('fetch failed'), FIELDS, 'Genérica.')).toEqual({
			status: 500,
			errors: { general: 'Genérica.' }
		});
	});
});

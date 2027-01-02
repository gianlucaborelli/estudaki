/**
 * Erro lançado pelos serviços que chamam a API. Quando a resposta é um Problem Details, leva o
 * código estável e os textos já no idioma do usuário.
 */
export class ApiRequestError extends Error {
	constructor(
		message: string,
		readonly status: number,
		readonly code?: string,
		readonly detail?: string,
		readonly fieldErrors: Record<string, string> = {}
	) {
		super(message);
		this.name = 'ApiRequestError';
	}
}

/**
 * Lê o erro de uma resposta da API. O `traceId` vai só para o log do servidor: não é mostrado ao
 * visitante.
 */
export async function readApiError(response: Response, message: string): Promise<ApiRequestError> {
	const body = await readJson(response);
	const { code, detail, traceId, errors } = body;
	const isProblem = typeof code === 'string' && code && typeof detail === 'string' && detail;

	console.error(message, {
		status: response.status,
		code: isProblem ? code : undefined,
		traceId
	});

	return isProblem
		? new ApiRequestError(
				message,
				response.status,
				code,
				detail,
				code === 'validation.failed' ? readFields(errors) : {}
			)
		: new ApiRequestError(message, response.status);
}

/**
 * Distribui o erro pelos campos do formulário. O que não é de um campo conhecido vai para
 * `general`, com `fallback` quando não há texto da API.
 */
export function toFormErrors<Field extends string>(
	error: unknown,
	fields: readonly Field[],
	fallback: string
): { status: number; errors: Partial<Record<Field | 'general', string>> } {
	const errors: Partial<Record<Field | 'general', string>> = {};
	if (!(error instanceof ApiRequestError)) {
		return { status: 500, errors: { ...errors, general: fallback } };
	}

	const general: string[] = [];
	for (const [name, text] of Object.entries(error.fieldErrors)) {
		const field = fields.find((known) => known === name);
		if (field) {
			errors[field] = text;
		} else {
			general.push(text);
		}
	}

	if (general.length > 0) {
		errors.general = general.join(' ');
	} else if (Object.keys(errors).length === 0) {
		errors.general = error.detail ?? fallback;
	}
	return { status: error.status, errors };
}

async function readJson(response: Response): Promise<Record<string, unknown>> {
	try {
		const body: unknown = await response.json();
		return body && typeof body === 'object' ? (body as Record<string, unknown>) : {};
	} catch {
		return {};
	}
}

function readFields(errors: unknown): Record<string, string> {
	if (!errors || typeof errors !== 'object') return {};

	return Object.fromEntries(
		Object.entries(errors)
			.filter(([, messages]) => Array.isArray(messages) && messages.length > 0)
			.map(([field, messages]) => [field, (messages as unknown[]).join(' ')])
	);
}

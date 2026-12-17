/**
 * Error thrown by the API services, keeping the HTTP status so the caller can choose
 * the message shown to the user.
 */
export class ApiRequestError extends Error {
	constructor(
		message: string,
		readonly status: number
	) {
		super(message);
		this.name = 'ApiRequestError';
	}
}

export const TOO_MANY_REQUESTS_MESSAGE =
	'Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente.';

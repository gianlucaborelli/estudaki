import { API_URL } from '$env/static/private';
import type { Contact } from '$lib/contact/types/contact';
import { ApiRequestError } from '$lib/api/api-request-error';

export async function createContact(
	fetch: typeof globalThis.fetch,
	contact: Contact,
	forwardedHeaders: Record<string, string> = {}
): Promise<void> {
	const response = await fetch(`${API_URL}/api/contacts`, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json', ...forwardedHeaders },
		body: JSON.stringify(contact)
	});

	if (!response.ok) {
		throw new ApiRequestError(
			`Failed to send contact message: ${response.status}`,
			response.status
		);
	}
}

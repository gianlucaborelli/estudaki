import type { Contact } from '$lib/contact/types/contact';
import { readApiError } from '$lib/api/api-request-error';
import { apiFetch } from '$lib/server/api';

export async function createContact(
	fetch: typeof globalThis.fetch,
	contact: Contact,
	forwardedHeaders: Record<string, string> = {}
): Promise<void> {
	const response = await apiFetch(fetch, '/api/contacts', {
		method: 'POST',
		headers: { 'Content-Type': 'application/json', ...forwardedHeaders },
		body: JSON.stringify(contact)
	});

	if (!response.ok) {
		throw await readApiError(response, 'Failed to send contact message');
	}
}

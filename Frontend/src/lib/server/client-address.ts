/**
 * Headers that tell the API who the visitor is. The API only sees this server, so its
 * per-client rate limits depend on the forwarded address.
 *
 * In production adapter-node reads the address from X-Forwarded-For (ADDRESS_HEADER and
 * XFF_DEPTH in entrypoint.sh); if it cannot be resolved, nothing is forwarded.
 */
export function clientAddressHeaders(getClientAddress: () => string): Record<string, string> {
	try {
		return { 'X-Forwarded-For': getClientAddress() };
	} catch {
		return {};
	}
}

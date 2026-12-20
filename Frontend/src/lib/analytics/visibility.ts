/**
 * Chama `callback` uma única vez, quando ao menos `threshold` do elemento entra na tela.
 * Devolve a função que para de observar. Sem IntersectionObserver, considera o elemento visível.
 */
export function onFirstVisible(node: Element, callback: () => void, threshold = 0.5): () => void {
	if (typeof IntersectionObserver === 'undefined') {
		callback();
		return () => undefined;
	}

	const observer = new IntersectionObserver(
		(entries) => {
			if (entries.some((entry) => entry.isIntersecting && entry.intersectionRatio >= threshold)) {
				observer.disconnect();
				callback();
			}
		},
		{ threshold }
	);
	observer.observe(node);
	return () => observer.disconnect();
}

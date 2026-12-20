import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { onFirstVisible } from './visibility';

type Callback = (entries: Partial<IntersectionObserverEntry>[]) => void;

let observers: FakeObserver[];

class FakeObserver {
	observed: Element[] = [];
	disconnected = false;
	constructor(
		public callback: Callback,
		public options?: IntersectionObserverInit
	) {
		observers.push(this);
	}
	observe(node: Element) {
		this.observed.push(node);
	}
	disconnect() {
		this.disconnected = true;
	}
	emit(isIntersecting: boolean, intersectionRatio: number) {
		if (!this.disconnected) this.callback([{ isIntersecting, intersectionRatio }]);
	}
}

const node = {} as Element;

beforeEach(() => {
	observers = [];
	vi.stubGlobal('IntersectionObserver', FakeObserver);
});

afterEach(() => vi.unstubAllGlobals());

describe('onFirstVisible', () => {
	it('só dispara quando metade do elemento entra na tela, uma única vez', () => {
		const callback = vi.fn();
		onFirstVisible(node, callback);
		const [observer] = observers;

		expect(observer.observed).toEqual([node]);
		expect(observer.options?.threshold).toBe(0.5);
		expect(callback).not.toHaveBeenCalled();

		observer.emit(true, 0.2);
		expect(callback).not.toHaveBeenCalled();

		observer.emit(true, 0.6);
		observer.emit(true, 1);
		expect(callback).toHaveBeenCalledTimes(1);
		expect(observer.disconnected).toBe(true);
	});

	it('a limpeza para de observar', () => {
		const callback = vi.fn();
		const stop = onFirstVisible(node, callback);

		stop();

		expect(observers[0].disconnected).toBe(true);
	});

	it('sem IntersectionObserver considera o elemento visível', () => {
		vi.stubGlobal('IntersectionObserver', undefined);
		const callback = vi.fn();

		onFirstVisible(node, callback);

		expect(callback).toHaveBeenCalledTimes(1);
	});
});

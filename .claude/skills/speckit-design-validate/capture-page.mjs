// Screenshot de página inteira com o Chrome sem janela, via protocolo de depuração.
// Uso: node capture-page.mjs <url> <largura> <arquivo.png>
// Usado pela "Captura" do CLAUDE.md (validação de design e raiz do Penpot).
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const [url, widthArg, out] = process.argv.slice(2);
if (!url || !widthArg || !out) {
	console.error('Uso: node capture-page.mjs <url> <largura> <arquivo.png>');
	process.exit(2);
}
const width = Number(widthArg);
const chrome =
	process.env.CHROME_PATH ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const profile = mkdtempSync(join(tmpdir(), 'capture-page-'));
const proc = spawn(chrome, [
	'--headless=new',
	'--hide-scrollbars',
	'--disable-gpu',
	'--no-first-run',
	'--remote-debugging-port=0',
	`--user-data-dir=${profile}`,
	'about:blank'
]);

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function devtoolsPort() {
	const file = join(profile, 'DevToolsActivePort');
	for (let i = 0; i < 100; i++) {
		if (existsSync(file)) return readFileSync(file, 'utf8').split('\n')[0];
		await sleep(100);
	}
	throw new Error('Chrome não abriu a porta de depuração');
}

try {
	const port = await devtoolsPort();
	const targets = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
	const page = targets.find((t) => t.type === 'page');
	const ws = new WebSocket(page.webSocketDebuggerUrl);
	await new Promise((r, j) => {
		ws.onopen = r;
		ws.onerror = j;
	});
	let id = 0;
	const pending = new Map();
	const waiters = [];
	ws.onmessage = (e) => {
		const msg = JSON.parse(e.data);
		if (msg.id && pending.has(msg.id)) {
			const { resolve, reject } = pending.get(msg.id);
			pending.delete(msg.id);
			msg.error ? reject(new Error(msg.error.message)) : resolve(msg.result);
		} else if (msg.method) {
			waiters.filter((w) => w.method === msg.method).forEach((w) => w.resolve(msg.params));
		}
	};
	const send = (method, params = {}) =>
		new Promise((resolve, reject) => {
			pending.set(++id, { resolve, reject });
			ws.send(JSON.stringify({ id, method, params }));
		});
	const once = (method) => new Promise((resolve) => waiters.push({ method, resolve }));
	const metrics = (height) =>
		send('Emulation.setDeviceMetricsOverride', {
			width,
			height,
			deviceScaleFactor: 1,
			mobile: false
		});

	await send('Page.enable');
	await metrics(900);
	const loaded = once('Page.loadEventFired');
	await send('Page.navigate', { url });
	await loaded;
	await sleep(1500);
	const { cssContentSize } = await send('Page.getLayoutMetrics');
	await metrics(Math.ceil(cssContentSize.height));
	await sleep(500);
	const { data } = await send('Page.captureScreenshot', {
		format: 'png',
		captureBeyondViewport: true
	});
	writeFileSync(out, Buffer.from(data, 'base64'));
	console.log(`${out} ${width}x${Math.ceil(cssContentSize.height)}`);
	ws.close();
} finally {
	proc.kill();
	await sleep(300);
	rmSync(profile, { recursive: true, force: true, maxRetries: 5 });
}

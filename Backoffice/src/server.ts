import 'dotenv/config';

import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';
import { Readable } from 'node:stream';
import type { ReadableStream as WebReadableStream } from 'node:stream/web';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine({
  // Atrás do Traefik: confia apenas nos headers de proxy necessários
  trustProxyHeaders: [
    'x-forwarded-host',
    'x-forwarded-proto',
    'x-forwarded-port',
    'x-forwarded-for',
  ],
});

const apiUrl = process.env['API_URL'];

app.use('/api', async (req, res) => {
  // Cancela a chamada à API quando o navegador desiste (ex.: modal de revisão fechado no meio do SSE).
  const upstream = new AbortController();
  res.on('close', () => {
    if (!res.writableFinished) {
      upstream.abort();
    }
  });

  try {
    const targetUrl = `${apiUrl}${req.originalUrl}`;
    console.log(`Proxying request to: ${targetUrl}`);
    const headers = new Headers();

    // Encaminha headers relevantes
    for (const [key, value] of Object.entries(req.headers)) {
      if (value !== undefined && key.toLowerCase() !== 'host') {
        if (Array.isArray(value)) {
          value.forEach((v) => headers.append(key, v));
        } else {
          headers.set(key, value);
        }
      }
    }

    // O Backoffice é em português, qualquer que seja o idioma do navegador.
    headers.set('accept-language', 'pt-BR');

    const hasBody = !['GET', 'HEAD'].includes(req.method);

    const response = await fetch(targetUrl, {
      method: req.method,
      headers,
      // Node's fetch accepts the incoming request stream as body when `duplex` is declared
      body: (hasBody ? req : undefined) as unknown as BodyInit | undefined,
      duplex: hasBody ? 'half' : undefined,
      signal: upstream.signal,
    } as RequestInit);

    // Status
    res.status(response.status);

    // Headers da resposta
    response.headers.forEach((value, key) => {
      // Set-Cookie precisa de tratamento especial
      if (key.toLowerCase() === 'set-cookie') {
        return;
      }

      res.setHeader(key, value);
    });

    // Repassa cookies
    const setCookie = response.headers.getSetCookie();

    if (setCookie.length > 0) {
      res.setHeader('Set-Cookie', setCookie);
    }

    // Server-Sent Events: repassa o corpo em streaming, sem bufferizar (cada evento chega na hora).
    const contentType = response.headers.get('content-type') ?? '';
    if (contentType.startsWith('text/event-stream') && response.body) {
      res.removeHeader('content-length');
      res.setHeader('Cache-Control', 'no-cache');
      res.setHeader('X-Accel-Buffering', 'no');
      res.flushHeaders();
      const stream = Readable.fromWeb(response.body as WebReadableStream<Uint8Array>);
      stream.on('error', () => res.end());
      stream.pipe(res);
      return;
    }

    const body = await response.arrayBuffer();

    res.send(Buffer.from(body));
  } catch (error) {
    if (upstream.signal.aborted) {
      return;
    }
    console.error(error);

    if (res.headersSent) {
      res.end();
      return;
    }

    res.status(502).json({
      message: 'Erro ao comunicar com a API',
    });
  }
});
/**
 * Example Express Rest API endpoints can be defined here.
 * Uncomment and define endpoints as necessary.
 *
 * Example:
 * ```ts
 * app.get('/api/{*splat}', (req, res) => {
 *   // Handle API request
 * });
 * ```
 */

/**
 * Serve static files from /browser
 */
app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false,
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) => (response ? writeResponseToNodeResponse(response, res) : next()))
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);

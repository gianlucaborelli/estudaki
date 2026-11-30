import { API_URL } from '$env/static/private';
import type { Cookies } from '@sveltejs/kit';

export async function proxyAnalytics(
    request: Request,
    cookies: Cookies,
    path: string
): Promise<Response> {
    const headers = new Headers();
    const cookie = request.headers.get('cookie');
    const contentType = request.headers.get('content-type');

    if (cookie) {
        headers.set('cookie', cookie);
    }

    if (contentType) {
        headers.set('content-type', contentType);
    }

    const upstreamResponse = await fetch(`${API_URL}${path}`, {
        method: request.method,
        headers,
        body: request.method === 'GET' || request.method === 'HEAD' ? undefined : await request.text()
    });

    const responseHeaders = new Headers();
    const upstreamContentType = upstreamResponse.headers.get('content-type');
    const setCookies = upstreamResponse.headers.getSetCookie();

    if (upstreamContentType) {
        responseHeaders.set('content-type', upstreamContentType);
    }

    for (const setCookie of setCookies) {
        const cookieValue = setCookie.split(';', 1)[0];
        const separatorIndex = cookieValue.indexOf('=');

        if (separatorIndex > 0) {
            const name = cookieValue.slice(0, separatorIndex);
            const value = cookieValue.slice(separatorIndex + 1);
            cookies.set(name, value, {
                httpOnly: true,
                secure: process.env.NODE_ENV === 'production',
                sameSite: 'lax',
                path: '/',
                maxAge: name === 'visitor_id' ? 60 * 60 * 24 * 365 : 60 * 30
            });
        }
    }

    const body =
        upstreamResponse.status === 204 ||
        upstreamResponse.status === 205 ||
        upstreamResponse.status === 304
            ? undefined
            : await upstreamResponse.arrayBuffer();

    return new Response(body, {
        status: upstreamResponse.status,
        headers: responseHeaders
    });
}

// Acceso a la API y a Mailpit. Nunca imprime cuerpos de solicitud, contraseñas ni tokens.
import { setTimeout as delay } from 'node:timers/promises';

async function send(url, { method = 'GET', body, token } = {}) {
    const headers = {};

    if (body !== undefined) headers['Content-Type'] = 'application/json';
    if (token) headers.Authorization = `Bearer ${token}`;

    const { origin, pathname } = new URL(url);
    let response;

    try {
        response = await fetch(url, {
            method,
            headers,
            body: body === undefined ? undefined : JSON.stringify(body),
            // Una redirección podría salir de la máquina local.
            redirect: 'error'
        });
    } catch {
        throw new Error(`Sin respuesta de ${origin} (${method} ${pathname}). ¿Está en marcha?`);
    }

    const text = await response.text();
    const json = response.headers.get('content-type')?.includes('json') ? JSON.parse(text) : null;

    if (!response.ok) {
        const reason = [json?.code, json?.detail, json?.errors && JSON.stringify(json.errors)].filter(Boolean).join(' ');
        throw new Error(`${method} ${pathname} respondió ${response.status}. ${reason}`);
    }

    return json;
}

/** Cliente sin sesión o, con `token`, autenticado. */
export function apiClient(apiUrl, token) {
    const request = (method, path, body) => send(`${apiUrl}/api/v1${path}`, { method, body, token });
    const get = (path) => request('GET', path);

    return {
        get,
        post: (path, body) => request('POST', path, body),
        put: (path, body) => request('PUT', path, body),
        /** Recorre todas las páginas de un listado. */
        async list(path) {
            const separator = path.includes('?') ? '&' : '?';
            const items = [];

            for (let page = 1; ; page++) {
                const result = await get(`${path}${separator}page=${page}&pageSize=100`);
                items.push(...result.items);

                if (result.items.length === 0 || items.length >= result.total) return items;
            }
        }
    };
}

export async function signIn(apiUrl, { email, password }) {
    const { accessToken } = await apiClient(apiUrl).post('/auth/login', { email, password });
    return apiClient(apiUrl, accessToken);
}

export function mailbox(mailpitUrl) {
    const search = (email) => `${mailpitUrl}/api/v1/search?query=${encodeURIComponent(`to:"${email}"`)}`;

    return {
        /** Borra los correos de cargas anteriores a esa dirección. */
        clear: (email) => send(search(email), { method: 'DELETE' }),
        /** Token del enlace del último correo recibido. La API lo envía en segundo plano: se espera hasta 15 segundos. */
        async resetToken(email) {
            let messages = [];

            for (let attempt = 0; attempt < 60 && !messages?.length; attempt++) {
                if (attempt > 0) await delay(250);
                ({ messages } = await send(search(email)));
            }

            if (!messages?.length) {
                throw new Error(`Mailpit no recibió correos para ${email}. ¿La API usa este Mailpit?`);
            }

            const { Text } = await send(`${mailpitUrl}/api/v1/message/${messages[0].ID}`);
            const link = Text.match(/https?:\/\/\S+[?&]token=\S+/)?.[0];

            if (!link) {
                throw new Error(`El correo para ${email} no trae un enlace con token.`);
            }

            return new URL(link).searchParams.get('token');
        }
    };
}

/** Elemento de un listado por una propiedad que lo identifica. */
export function findBy(items, key, value) {
    const item = items.find((candidate) => candidate[key] === value);

    if (!item) {
        throw new Error(`No se encontró el elemento con ${key} = ${value}.`);
    }

    return item;
}

// The only place that talks to the server: every page calls api(...) instead of fetch(...).

import { toast } from './ui.js';

const CSRF_COOKIE = 'XSRF-TOKEN';
const CSRF_HEADER = 'X-XSRF-TOKEN';

export class ApiError extends Error {
    constructor(status, message, details) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.details = details || null;
    }
}

export async function api(path, options) {
    const settings = options || {};
    const method = (settings.method || 'GET').toUpperCase();
    const changesData = method !== 'GET' && method !== 'HEAD';

    if (changesData) {
        await ensureCsrfToken(false);
    }

    let result = await send(path, method, settings);

    if (changesData && isAntiforgeryFailure(result)) {
        await ensureCsrfToken(true);
        result = await send(path, method, settings);
    }

    if (result.ok) {
        return result.data;
    }

    throw createError(result, settings);
}

async function send(path, method, settings) {
    const headers = {};
    let body;

    if (settings.form) {
        body = settings.form;
    } else if (settings.body !== undefined) {
        headers['Content-Type'] = 'application/json';
        body = JSON.stringify(settings.body);
    }

    if (method !== 'GET' && method !== 'HEAD') {
        const token = readCookie(CSRF_COOKIE);
        if (token !== null) {
            headers[CSRF_HEADER] = token;
        }
    }

    let response;
    try {
        response = await fetch(path, { method: method, headers: headers, body: body, credentials: 'same-origin' });
    } catch (networkError) {
        throw new ApiError(0, 'Could not reach the server. Check your connection and try again.');
    }

    const data = await readBody(response);
    return { ok: response.ok, status: response.status, data: data };
}

async function readBody(response) {
    if (response.status === 204) {
        return null;
    }

    const contentType = response.headers.get('Content-Type') || '';
    if (contentType.includes('json')) {
        return await response.json();
    }

    return null;
}

async function ensureCsrfToken(forceRefresh) {
    if (!forceRefresh && readCookie(CSRF_COOKIE) !== null) {
        return;
    }

    await fetch('/api/auth/csrf', { credentials: 'same-origin' });
}

function isAntiforgeryFailure(result) {
    return result.status === 400 && (result.data === null || result.data.error === undefined);
}

function createError(result, settings) {
    let message = defaultMessage(result.status);
    let details = null;

    if (result.data !== null && result.data.error !== undefined) {
        message = result.data.error;
        details = result.data.details || null;
    }

    if (result.status === 401 && settings.redirectOn401 !== false && isProtectedPage()) {
        redirectToLogin();
    }

    if (result.status === 429) {
        toast('Too many requests. Please wait a minute and try again.', 'error');
    }

    return new ApiError(result.status, message, details);
}

function defaultMessage(status) {
    if (status === 401) {
        return 'You must be logged in.';
    }

    if (status === 403) {
        return 'You do not have permission to perform this action.';
    }

    if (status === 404) {
        return 'Not found.';
    }

    return 'Something went wrong. Please try again.';
}

function readCookie(name) {
    const parts = document.cookie.split(';');
    for (const part of parts) {
        const trimmed = part.trim();
        if (trimmed.startsWith(name + '=')) {
            return decodeURIComponent(trimmed.substring(name.length + 1));
        }
    }

    return null;
}

function isProtectedPage() {
    return document.body !== null && document.body.hasAttribute('data-require-role');
}

export function redirectToLogin() {
    const returnUrl = window.location.pathname + window.location.search;
    window.location.href = '/login.html?returnUrl=' + encodeURIComponent(returnUrl);
}

export function uploadForm(path, method, formData, onProgress) {
    return new Promise(function (resolve, reject) {
        async function start() {
            await ensureCsrfToken(false);

            const request = new XMLHttpRequest();
            request.open(method, path);
            request.withCredentials = true;

            const token = readCookie(CSRF_COOKIE);
            if (token !== null) {
                request.setRequestHeader(CSRF_HEADER, token);
            }

            function handleProgress(event) {
                if (event.lengthComputable) {
                    onProgress(Math.round((event.loaded / event.total) * 100));
                }
            }

            function handleLoad() {
                let data = null;
                try {
                    data = request.responseText ? JSON.parse(request.responseText) : null;
                } catch (parseError) {
                    data = null;
                }

                if (request.status >= 200 && request.status < 300) {
                    resolve(data);
                    return;
                }

                reject(createError({ ok: false, status: request.status, data: data }, {}));
            }

            function handleNetworkError() {
                reject(new ApiError(0, 'The upload failed. Check your connection and try again.'));
            }

            request.upload.addEventListener('progress', handleProgress);
            request.addEventListener('load', handleLoad);
            request.addEventListener('error', handleNetworkError);
            request.send(formData);
        }

        start();
    });
}

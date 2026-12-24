// reCAPTCHA v2 checkbox: loads Google's script once and renders the widget inside a form.

import { api } from './api.js';

const SCRIPT_URL = 'https://www.google.com/recaptcha/api.js?render=explicit';

let scriptPromise = null;

export async function renderCaptcha(container) {
    const config = await api('/api/config/public');
    await loadScript();

    return new Promise(function (resolve) {
        function renderWidget() {
            const widgetId = window.grecaptcha.render(container, { sitekey: config.recaptchaSiteKey });
            resolve(widgetId);
        }

        window.grecaptcha.ready(renderWidget);
    });
}

export function getCaptchaToken(widgetId) {
    if (widgetId === null || !window.grecaptcha) {
        return '';
    }

    return window.grecaptcha.getResponse(widgetId);
}

export function resetCaptcha(widgetId) {
    if (widgetId !== null && window.grecaptcha) {
        window.grecaptcha.reset(widgetId);
    }
}

function loadScript() {
    if (scriptPromise === null) {
        scriptPromise = new Promise(function (resolve, reject) {
            const script = document.createElement('script');
            script.src = SCRIPT_URL;
            script.async = true;
            script.addEventListener('load', resolve);
            script.addEventListener('error', reject);
            document.head.append(script);
        });
    }

    return scriptPromise;
}

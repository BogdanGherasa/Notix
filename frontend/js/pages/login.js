// Log in form: browser checks, reCAPTCHA, server errors next to the fields, then redirect.

import { api } from '../api.js';
import { setCurrentUser } from '../auth.js';
import { renderCaptcha, getCaptchaToken, resetCaptcha } from '../captcha.js';
import { isValidEmail, isSafeReturnUrl } from '../validation.js';
import { showFieldErrors, clearFieldErrors, showFormError, hideFormError } from '../ui.js';

const form = document.getElementById('login-form');
let captchaId = null;

init();

async function init() {
    form.addEventListener('submit', handleSubmit);

    try {
        captchaId = await renderCaptcha(document.getElementById('login-captcha'));
    } catch (error) {
        showFormError(form, 'The anti-robot check could not be loaded. Refresh the page and try again.');
    }
}

async function handleSubmit(event) {
    event.preventDefault();
    clearFieldErrors(form);
    hideFormError(form);

    const email = form.elements.email.value.trim();
    const password = form.elements.password.value;
    const captchaToken = getCaptchaToken(captchaId);

    const errors = {};
    if (!isValidEmail(email)) {
        errors.email = 'Enter a valid email address.';
    }

    if (password.length === 0) {
        errors.password = 'Enter your password.';
    }

    if (captchaToken === '') {
        errors.captcha = 'Please confirm you are not a robot.';
    }

    if (Object.keys(errors).length > 0) {
        showFieldErrors(form, errors);
        return;
    }

    const submitButton = form.querySelector('button[type="submit"]');
    submitButton.disabled = true;

    try {
        const user = await api('/api/auth/login', {
            method: 'POST',
            body: { email: email, password: password, captchaToken: captchaToken }
        });

        setCurrentUser(user);
        window.location.href = readReturnUrl();
    } catch (error) {
        if (error.details) {
            showFieldErrors(form, error.details);
        } else {
            showFormError(form, error.message);
        }

        resetCaptcha(captchaId);
        submitButton.disabled = false;
    }
}

function readReturnUrl() {
    const returnUrl = new URLSearchParams(window.location.search).get('returnUrl');
    if (isSafeReturnUrl(returnUrl)) {
        return returnUrl;
    }

    return '/';
}

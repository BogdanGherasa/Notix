// Create account form: name, email, password, role (buy or sell), reCAPTCHA.

import { api } from '../api.js';
import { setCurrentUser } from '../auth.js';
import { renderCaptcha, getCaptchaToken, resetCaptcha } from '../captcha.js';
import { isValidEmail, isValidPassword } from '../validation.js';
import { showFieldErrors, clearFieldErrors, showFormError, hideFormError } from '../ui.js';

const form = document.getElementById('register-form');
let captchaId = null;

init();

async function init() {
    const role = new URLSearchParams(window.location.search).get('role');
    if (role === 'Seller') {
        form.elements.role.value = 'Seller';
    }

    form.addEventListener('submit', handleSubmit);

    try {
        captchaId = await renderCaptcha(document.getElementById('register-captcha'));
    } catch (error) {
        showFormError(form, 'The anti-robot check could not be loaded. Refresh the page and try again.');
    }
}

async function handleSubmit(event) {
    event.preventDefault();
    clearFieldErrors(form);
    hideFormError(form);

    const displayName = form.elements.displayName.value.trim();
    const email = form.elements.email.value.trim();
    const password = form.elements.password.value;
    const role = form.elements.role.value;
    const captchaToken = getCaptchaToken(captchaId);

    const errors = {};
    if (displayName.length < 2 || displayName.length > 50) {
        errors.displayName = 'The name must have 2-50 characters.';
    }

    if (!isValidEmail(email)) {
        errors.email = 'Enter a valid email address.';
    }

    if (!isValidPassword(password)) {
        errors.password = 'The password must have 8-100 characters, with at least one letter and one digit.';
    }

    if (role !== 'Buyer' && role !== 'Seller') {
        errors.role = 'Choose whether you want to buy or sell.';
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
        const user = await api('/api/auth/register', {
            method: 'POST',
            body: { displayName: displayName, email: email, password: password, role: role, captchaToken: captchaToken }
        });

        setCurrentUser(user);
        window.location.href = user.role === 'Seller' ? '/seller.html' : '/catalog.html';
    } catch (error) {
        if (error.details) {
            showFieldErrors(form, error.details);
        } else if (error.status === 409) {
            showFieldErrors(form, { email: error.message });
        } else {
            showFormError(form, error.message);
        }

        resetCaptcha(captchaId);
        submitButton.disabled = false;
    }
}

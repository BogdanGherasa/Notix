// Return page after Stripe: asks the server whether the order is paid, retrying a few times.

import { api } from '../api.js';
import { layoutReady } from '../layout.js';
import { el } from '../ui.js';

const MAX_ATTEMPTS = 4;
const RETRY_DELAY_MS = 2000;

const statusBox = document.getElementById('confirm-status');

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    const sessionId = new URLSearchParams(window.location.search).get('session_id');
    if (!sessionId) {
        showMessage('No payment was found for this page.', 'Go to your cart', '/cart.html');
        return;
    }

    await checkPayment(sessionId, 1);
}

async function checkPayment(sessionId, attempt) {
    let result;
    try {
        result = await api('/api/checkout/confirm?session_id=' + encodeURIComponent(sessionId));
    } catch (error) {
        showMessage(error.message, 'Go to your cart', '/cart.html');
        return;
    }

    if (result.status === 'Paid') {
        showMessage('Payment confirmed. Your materials are in your library.', 'Open my library', '/library.html');
        return;
    }

    if (result.status === 'Canceled') {
        showMessage('This payment was cancelled. Your materials are still in your cart.', 'Back to the cart', '/cart.html');
        return;
    }

    if (attempt < MAX_ATTEMPTS) {
        statusBox.replaceChildren(el('p', {}, 'Processing your payment…'));
        setTimeout(createRetry(sessionId, attempt + 1), RETRY_DELAY_MS);
        return;
    }

    showMessage('Your payment is still being processed. It will appear in your library within a minute.', 'Open my library', '/library.html');
}

function createRetry(sessionId, attempt) {
    return function () {
        checkPayment(sessionId, attempt);
    };
}

function showMessage(text, linkText, linkHref) {
    statusBox.replaceChildren(
        el('p', { class: 'page-intro' }, text),
        el('p', { class: 'message-actions' }, el('a', { class: 'btn btn-primary', href: linkHref }, linkText)));
}

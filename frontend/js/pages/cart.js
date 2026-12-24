// Cart: list, remove, total and the Pay button that sends the buyer to Stripe.

import { api } from '../api.js';
import { layoutReady, updateCartBadge } from '../layout.js';
import { el, toast, formatPrice, createEmptyState } from '../ui.js';

const itemList = document.getElementById('cart-items');
const payButton = document.getElementById('pay-button');

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    payButton.addEventListener('click', handlePayClick);
    await loadCart();
}

async function loadCart() {
    try {
        renderCart(await api('/api/cart'));
    } catch (error) {
        itemList.replaceChildren(el('li', {}, createEmptyState('The cart could not be loaded. Please refresh the page.')));
    }
}

function renderCart(cart) {
    updateCartBadge(cart.count);
    document.getElementById('cart-count').textContent = cart.count === 1 ? '1 material' : cart.count + ' materials';
    document.getElementById('cart-total').textContent = formatPrice(cart.total);
    payButton.disabled = cart.count === 0;

    if (cart.count === 0) {
        itemList.replaceChildren(el('li', {}, createEmptyState('Your cart is empty.', 'Browse the catalog', '/catalog.html')));
        return;
    }

    const items = [];
    for (const item of cart.items) {
        items.push(createCartItem(item));
    }

    itemList.replaceChildren(...items);
}

function createCartItem(item) {
    const removeButton = el('button', { type: 'button', class: 'btn btn-danger btn-small', 'aria-label': 'Remove ' + item.title }, 'Remove');

    async function handleRemoveClick() {
        removeButton.disabled = true;
        try {
            renderCart(await api('/api/cart/' + item.materialId, { method: 'DELETE' }));
            toast('Removed from cart.', 'info');
        } catch (error) {
            toast(error.message, 'error');
            removeButton.disabled = false;
        }
    }

    removeButton.addEventListener('click', handleRemoveClick);

    return el('li', { class: 'cart-item' },
        el('img', { src: item.coverUrl, alt: 'Cover of ' + item.title, width: 72, height: 96 }),
        el('div', { class: 'cart-item-text' },
            el('a', { href: '/material.html?id=' + item.materialId, class: 'cart-item-title' }, item.title),
            el('p', { class: 'card-meta' }, item.subjectName + ' · ' + item.universityName),
            el('p', { class: 'price' }, formatPrice(item.price))),
        removeButton);
}

async function handlePayClick() {
    payButton.disabled = true;
    payButton.textContent = 'Redirecting to Stripe…';

    try {
        const checkout = await api('/api/checkout', { method: 'POST' });
        window.location.href = checkout.url;
    } catch (error) {
        payButton.textContent = 'Pay with card';

        if (error.status === 409 && error.details) {
            const titles = [];
            for (const id of Object.keys(error.details)) {
                titles.push(error.details[id]);
            }

            toast(error.message + ' Removed: ' + titles.join(', ') + '.', 'error');
            await loadCart();
            return;
        }

        toast(error.message, 'error');
        payButton.disabled = false;
    }
}

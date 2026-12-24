// Library: the materials the user bought, with Download and Review links.

import { api } from '../api.js';
import { layoutReady } from '../layout.js';
import { el, formatDate, createSkeletonCards, createEmptyState } from '../ui.js';

const list = document.getElementById('library-list');

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    list.replaceChildren(...createSkeletonCards(4));

    try {
        const items = await api('/api/library');
        renderLibrary(items);
    } catch (error) {
        list.replaceChildren(el('li', { class: 'card-grid-message' }, createEmptyState('Your library could not be loaded. Please refresh the page.')));
    }
}

function renderLibrary(items) {
    if (items.length === 0) {
        list.replaceChildren(el('li', { class: 'card-grid-message' },
            createEmptyState('You have not bought any materials yet.', 'Browse the catalog', '/catalog.html')));
        return;
    }

    const cards = [];
    for (const item of items) {
        cards.push(createLibraryCard(item));
    }

    list.replaceChildren(...cards);
}

function createLibraryCard(item) {
    const actions = el('div', { class: 'card-actions' },
        el('a', { class: 'btn btn-primary btn-small', href: item.downloadUrl }, 'Download PDF'));

    if (item.canReview) {
        actions.append(el('a', { class: 'btn btn-small', href: '/material.html?id=' + item.materialId + '#reviews-title' }, 'Write a review'));
    }

    const title = item.isDeleted
        ? el('span', {}, item.title)
        : el('a', { href: '/material.html?id=' + item.materialId }, item.title);

    return el('li', { class: 'card' },
        el('img', { class: 'card-media', src: item.coverUrl, alt: 'Cover of ' + item.title, width: 300, height: 400, loading: 'lazy' }),
        el('div', { class: 'card-body' },
            el('h3', { class: 'card-title' }, title),
            el('p', { class: 'card-meta' }, item.subjectName + ' · ' + item.universityName),
            el('p', { class: 'card-meta' }, 'Bought on ' + formatDate(item.purchasedAt)),
            item.isDeleted ? el('p', { class: 'card-meta' }, 'The seller removed this material from the catalog. You can still download it.') : null,
            actions));
}

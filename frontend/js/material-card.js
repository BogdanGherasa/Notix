// The material card used in the catalog, on the home page and under "Similar materials".

import { el, formatPrice } from './ui.js';

export function createMaterialCard(material) {
    const link = '/material.html?id=' + material.id;

    return el('li', { class: 'card' },
        el('img', {
            class: 'card-media',
            src: material.coverUrl,
            alt: 'Cover of ' + material.title,
            width: 300,
            height: 400,
            loading: 'lazy'
        }),
        el('div', { class: 'card-body' },
            el('h3', { class: 'card-title' }, el('a', { href: link }, material.title)),
            el('p', { class: 'card-meta' }, material.subjectName + ' · Year ' + material.studyYear),
            el('p', { class: 'card-meta' }, material.universityName),
            el('div', { class: 'card-footer' },
                el('span', { class: 'card-category' }, material.categoryName),
                el('span', { class: 'price' }, formatPrice(material.price)))));
}

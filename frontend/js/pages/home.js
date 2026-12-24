// Home page: recommended materials carousel, categories and site numbers.

import { api } from '../api.js';
import { createCarousel } from '../carousel.js';
import { el, formatPrice, createEmptyState } from '../ui.js';

loadFeatured();
loadCategories();
loadStats();

async function loadFeatured() {
    const container = document.getElementById('featured');
    container.replaceChildren(el('div', { class: 'skeleton featured-skeleton', 'aria-hidden': 'true' }));

    try {
        const materials = await api('/api/materials/featured');
        if (materials.length === 0) {
            container.replaceChildren(createEmptyState('No materials have been published yet.', 'Become the first seller', '/register.html?role=Seller'));
            return;
        }

        const slides = [];
        for (const material of materials) {
            slides.push(createFeaturedSlide(material));
        }

        createCarousel(container, slides, { autoplay: true, label: 'Recommended materials' });
    } catch (error) {
        container.replaceChildren(createEmptyState('The recommended materials could not be loaded.'));
    }
}

function createFeaturedSlide(material) {
    const link = '/material.html?id=' + material.id;

    return el('article', { class: 'featured-slide' },
        el('img', {
            src: material.coverUrl,
            alt: 'Cover of ' + material.title,
            width: 300,
            height: 400
        }),
        el('div', { class: 'featured-text' },
            el('p', { class: 'card-meta' }, material.categoryName),
            el('h3', { class: 'featured-title' }, material.title),
            el('p', { class: 'card-meta' }, material.subjectName + ' · ' + material.facultyName + ', ' + material.universityName),
            el('p', { class: 'price' }, formatPrice(material.price)),
            el('a', { class: 'btn btn-primary', href: link }, 'View material')));
}

async function loadCategories() {
    const list = document.getElementById('category-list');

    try {
        const categories = await api('/api/lookups/categories');
        const items = [];
        for (const category of categories) {
            items.push(el('li', {},
                el('a', { class: 'category-link', href: '/catalog.html?categoryId=' + category.id },
                    el('img', { src: '/img/category.svg', alt: '', width: 48, height: 48 }),
                    el('span', {}, category.name))));
        }

        list.replaceChildren(...items);
    } catch (error) {
        list.replaceChildren(el('li', {}, el('a', { href: '/catalog.html' }, 'Browse the whole catalog')));
    }
}

async function loadStats() {
    try {
        const stats = await api('/api/stats');
        setStat('stat-materials', stats.materials);
        setStat('stat-universities', stats.universities);
        setStat('stat-sellers', stats.sellers);
        setStat('stat-sales', stats.sales);
    } catch (error) {
        document.getElementById('stats').hidden = true;
    }
}

function setStat(id, value) {
    document.getElementById(id).textContent = String(value);
}

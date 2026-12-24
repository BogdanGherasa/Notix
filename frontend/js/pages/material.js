// Material page: gallery carousel, details table, buy button, reviews and similar materials.

import { api } from '../api.js';
import { layoutReady, updateCartBadge, bounceCartBadge } from '../layout.js';
import { createCarousel } from '../carousel.js';
import { createMaterialCard } from '../material-card.js';
import { el, toast, formatPrice, formatSize, formatDate, renderStars, showFieldErrors, clearFieldErrors, showFormError, hideFormError } from '../ui.js';

const materialId = readMaterialId();

init();

async function init() {
    if (materialId === null) {
        window.location.replace('/404.html');
        return;
    }

    const page = await layoutReady;

    let material;
    try {
        material = await api('/api/materials/' + materialId);
    } catch (error) {
        showNotFound(error);
        return;
    }

    renderMaterial(material, page.user);
    loadReviews(material);
    loadSimilar();
}

function readMaterialId() {
    const id = parseInt(new URLSearchParams(window.location.search).get('id'), 10);
    if (isNaN(id) || id < 1) {
        return null;
    }

    return id;
}

function showNotFound(error) {
    document.getElementById('material-title').textContent = 'Material not found';
    const message = error.status === 404
        ? 'This material does not exist or is not available any more.'
        : 'The material could not be loaded. Please try again.';

    document.getElementById('material-content').replaceChildren(
        el('div', { class: 'empty-state' },
            el('p', {}, message),
            el('a', { class: 'btn btn-primary', href: '/catalog.html' }, 'Browse the catalog')));
}

function renderMaterial(material, user) {
    document.title = material.title + ' | Notix';
    document.getElementById('material-title').textContent = material.title;

    renderTags(material);
    renderGallery(material);
    renderPurchaseBox(material, user);
    renderDetails(material);
    document.getElementById('material-description').textContent = material.description;
    document.getElementById('material-content').removeAttribute('aria-busy');
}

function renderTags(material) {
    const list = document.getElementById('material-tags');
    const items = [];

    if (material.status !== 'Approved') {
        items.push(el('li', {}, el('span', { class: 'status status-' + material.status.toLowerCase() }, material.status)));
    }

    for (const tag of material.tags) {
        items.push(el('li', { class: 'tag' }, tag));
    }

    list.replaceChildren(...items);
}

function renderGallery(material) {
    const slides = [el('img', { src: material.coverUrl, alt: 'Cover of ' + material.title, width: 600, height: 800 })];

    for (let i = 0; i < material.previewUrls.length; i++) {
        slides.push(el('img', {
            src: material.previewUrls[i],
            alt: 'Preview page ' + (i + 1) + ' of ' + material.title,
            width: 600,
            height: 800,
            loading: 'lazy'
        }));
    }

    createCarousel(document.getElementById('material-gallery'), slides, { autoplay: false, label: 'Cover and preview pages' });
}

function renderPurchaseBox(material, user) {
    const box = document.getElementById('purchase-box');
    box.replaceChildren(
        el('p', { class: 'purchase-price price' }, formatPrice(material.price)),
        createMainAction(material, user),
        el('p', { class: 'form-hint' }, 'PDF · ' + material.pageCount + ' pages · ' + formatSize(material.fileSizeBytes)));
}

function createMainAction(material, user) {
    const viewer = material.viewer;
    const downloadUrl = '/api/materials/' + material.id + '/download';

    if (user === null) {
        const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
        return el('a', { class: 'btn btn-primary', href: '/login.html?returnUrl=' + returnUrl }, 'Log in to buy');
    }

    if (user.role === 'Admin') {
        return el('a', { class: 'btn btn-primary', href: downloadUrl }, 'Download for review');
    }

    if (viewer.isAuthor) {
        return el('button', { type: 'button', class: 'btn', disabled: true }, 'This is your material');
    }

    if (viewer.owned) {
        return el('a', { class: 'btn btn-primary', href: downloadUrl }, 'Download PDF');
    }

    if (viewer.inCart) {
        return el('a', { class: 'btn btn-primary', href: '/cart.html' }, 'View cart');
    }

    if (viewer.canBuy) {
        const button = el('button', { type: 'button', class: 'btn btn-primary' }, 'Add to cart');

        async function handleAddClick() {
            button.disabled = true;
            try {
                const cart = await api('/api/cart/' + material.id, { method: 'POST' });
                updateCartBadge(cart.count);
                bounceCartBadge();
                toast('Added to cart.', 'success');
                button.replaceWith(el('a', { class: 'btn btn-primary', href: '/cart.html' }, 'View cart'));
            } catch (error) {
                toast(error.message, 'error');
                button.disabled = false;
            }
        }

        button.addEventListener('click', handleAddClick);
        return button;
    }

    return el('button', { type: 'button', class: 'btn', disabled: true }, 'Not available');
}

function renderDetails(material) {
    const rows = [
        ['University', material.universityName],
        ['Faculty', material.facultyName],
        ['Subject', material.subjectName],
        ['Year of study', 'Year ' + material.studyYear],
        ['Category', material.categoryName],
        ['Pages', String(material.pageCount)],
        ['File size', formatSize(material.fileSizeBytes)],
        ['Price', formatPrice(material.price)],
        ['Seller', material.sellerName]
    ];

    const body = document.getElementById('details-body');
    const tableRows = [];
    for (const row of rows) {
        tableRows.push(el('tr', {}, el('th', { scope: 'row' }, row[0]), el('td', {}, row[1])));
    }

    body.replaceChildren(...tableRows);
}

async function loadReviews(material) {
    renderRatingSummary(material.averageRating, material.reviewCount);

    if (material.viewer.canReview) {
        document.getElementById('review-form-slot').replaceChildren(createReviewForm(material));
    }

    try {
        const reviews = await api('/api/materials/' + material.id + '/reviews');
        renderReviewList(reviews);
    } catch (error) {
        document.getElementById('review-list').replaceChildren(el('li', {}, 'The reviews could not be loaded.'));
    }
}

function renderRatingSummary(averageRating, reviewCount) {
    const text = reviewCount === 1 ? '1 review' : reviewCount + ' reviews';
    const summary = document.getElementById('rating-summary');

    if (averageRating === null) {
        summary.replaceChildren(renderStars(null));
        return;
    }

    summary.replaceChildren(
        el('strong', { class: 'rating-value' }, averageRating.toFixed(1)),
        renderStars(averageRating),
        el('span', { class: 'card-meta' }, text));
}

function renderReviewList(reviews) {
    const list = document.getElementById('review-list');

    if (reviews.length === 0) {
        list.replaceChildren(el('li', { class: 'card-meta' }, 'No reviews yet.'));
        return;
    }

    const items = [];
    for (const review of reviews) {
        items.push(el('li', { class: 'review' },
            el('div', { class: 'review-header' },
                el('strong', {}, review.authorName),
                renderStars(review.rating),
                el('span', { class: 'card-meta' }, formatDate(review.createdAt))),
            review.comment ? el('p', {}, review.comment) : null));
    }

    list.replaceChildren(...items);
}

function createReviewForm(material) {
    const ratingOptions = [el('option', { value: '' }, 'Choose a rating')];
    for (let value = 5; value >= 1; value--) {
        ratingOptions.push(el('option', { value: value }, value + (value === 1 ? ' star' : ' stars')));
    }

    const form = el('form', { id: 'review-form', class: 'form review-form', novalidate: true },
        el('h3', {}, 'Write a review'),
        el('div', { class: 'form-field' },
            el('label', { for: 'review-rating' }, 'Rating'),
            el('select', { id: 'review-rating', name: 'rating', required: true }, ratingOptions)),
        el('div', { class: 'form-field' },
            el('label', { for: 'review-comment' }, 'Comment (optional)'),
            el('textarea', { id: 'review-comment', name: 'comment', maxlength: 1000 })),
        el('button', { type: 'submit', class: 'btn btn-primary' }, 'Publish review'));

    async function handleSubmit(event) {
        event.preventDefault();
        clearFieldErrors(form);
        hideFormError(form);

        const rating = parseInt(form.elements.rating.value, 10);
        if (isNaN(rating)) {
            showFieldErrors(form, { rating: 'Choose a rating from 1 to 5.' });
            return;
        }

        const submitButton = form.querySelector('button[type="submit"]');
        submitButton.disabled = true;

        try {
            await api('/api/materials/' + material.id + '/reviews', {
                method: 'POST',
                body: { rating: rating, comment: form.elements.comment.value.trim() }
            });

            toast('Review published.', 'success');
            form.remove();
            const updated = await api('/api/materials/' + material.id);
            renderRatingSummary(updated.averageRating, updated.reviewCount);
            renderReviewList(await api('/api/materials/' + material.id + '/reviews'));
        } catch (error) {
            if (error.details) {
                showFieldErrors(form, error.details);
            } else {
                showFormError(form, error.message);
            }

            submitButton.disabled = false;
        }
    }

    form.addEventListener('submit', handleSubmit);
    return form;
}

async function loadSimilar() {
    const list = document.getElementById('similar-list');

    try {
        const materials = await api('/api/materials/' + materialId + '/similar');
        if (materials.length === 0) {
            document.getElementById('similar-section').hidden = true;
            return;
        }

        const cards = [];
        for (const material of materials) {
            cards.push(createMaterialCard(material));
        }

        list.replaceChildren(...cards);
    } catch (error) {
        document.getElementById('similar-section').hidden = true;
    }
}

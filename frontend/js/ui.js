// Small helpers shared by every page: safe DOM creation, toasts and formatting.

export function el(tag, attributes, ...children) {
    const element = document.createElement(tag);

    if (attributes) {
        for (const name of Object.keys(attributes)) {
            setSafeAttribute(element, name, attributes[name]);
        }
    }

    for (const child of children) {
        appendChild(element, child);
    }

    return element;
}

function setSafeAttribute(element, name, value) {
    if (value === null || value === undefined || value === false) {
        return;
    }

    if (name.toLowerCase().startsWith('on')) {
        throw new Error('Inline event handlers are not allowed: use addEventListener instead of "' + name + '".');
    }

    const text = value === true ? '' : String(value);

    if ((name === 'href' || name === 'src') && text.trim().toLowerCase().startsWith('javascript:')) {
        throw new Error('Unsafe URL in "' + name + '".');
    }

    element.setAttribute(name, text);
}

function appendChild(parent, child) {
    if (child === null || child === undefined || child === false) {
        return;
    }

    if (Array.isArray(child)) {
        for (const item of child) {
            appendChild(parent, item);
        }
        return;
    }

    if (child instanceof Node) {
        parent.append(child);
        return;
    }

    parent.append(document.createTextNode(String(child)));
}

const TOAST_DURATION_MS = 4000;

export function toast(message, type) {
    const container = getToastContainer();
    const kind = type || 'info';

    const closeButton = el('button', { type: 'button', class: 'toast-close', 'aria-label': 'Close' }, '×');
    const item = el('div', { class: 'toast toast-' + kind }, el('span', {}, message), closeButton);

    function removeToast() {
        item.remove();
    }

    closeButton.addEventListener('click', removeToast);
    container.append(item);
    setTimeout(removeToast, TOAST_DURATION_MS);
}

function getToastContainer() {
    let container = document.getElementById('toast-container');
    if (container === null) {
        container = el('div', { id: 'toast-container', class: 'toast-container', role: 'status', 'aria-live': 'polite' });
        document.body.append(container);
    }

    return container;
}

export function formatPrice(price) {
    return (price / 100).toFixed(2) + ' RON';
}

export function formatSize(bytes) {
    if (bytes < 1024) {
        return bytes + ' B';
    }

    if (bytes < 1024 * 1024) {
        return (bytes / 1024).toFixed(1) + ' KB';
    }

    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
}

export function formatDate(isoText) {
    const date = new Date(isoText);
    return date.toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
}

export function renderStars(rating) {
    if (rating === null || rating === undefined) {
        return el('span', { class: 'stars stars-empty' }, 'No ratings yet');
    }

    const fullStars = Math.round(rating);
    let text = '';
    for (let i = 1; i <= 5; i++) {
        text += i <= fullStars ? '★' : '☆';
    }

    return el('span', { class: 'stars', 'aria-label': 'Rated ' + rating.toFixed(1) + ' out of 5' }, text);
}

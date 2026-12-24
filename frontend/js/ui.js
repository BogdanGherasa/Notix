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

export function openDialog(options) {
    const dialog = el('dialog', { class: 'dialog', 'aria-labelledby': 'dialog-title' });
    const errorBox = el('p', { class: 'form-error', role: 'alert', hidden: true });
    const cancelButton = el('button', { type: 'button', class: 'btn' }, options.cancelText || 'Cancel');
    const confirmButton = el('button', {
        type: 'button',
        class: options.danger ? 'btn btn-danger' : 'btn btn-primary'
    }, options.confirmText || 'Confirm');

    dialog.append(
        el('h2', { id: 'dialog-title', class: 'dialog-title' }, options.title),
        el('div', { class: 'dialog-body' }, options.body),
        errorBox,
        el('div', { class: 'dialog-actions' }, cancelButton, confirmButton));

    document.body.append(dialog);
    dialog.showModal();

    return new Promise(function (resolve) {
        function close(result) {
            dialog.close();
            dialog.remove();
            resolve(result);
        }

        async function handleConfirmClick() {
            if (!options.onConfirm) {
                close(true);
                return;
            }

            confirmButton.disabled = true;
            errorBox.hidden = true;
            try {
                const canClose = await options.onConfirm();
                if (canClose !== false) {
                    close(true);
                    return;
                }
            } catch (error) {
                errorBox.textContent = error.message;
                errorBox.hidden = false;
            }

            confirmButton.disabled = false;
        }

        function handleCancel(event) {
            event.preventDefault();
            close(false);
        }

        function handleFormSubmit(event) {
            event.preventDefault();
            handleConfirmClick();
        }

        confirmButton.addEventListener('click', handleConfirmClick);
        dialog.addEventListener('submit', handleFormSubmit);
        cancelButton.addEventListener('click', handleCancel);
        dialog.addEventListener('cancel', handleCancel);
    });
}

export function confirmDialog(title, message, confirmText) {
    return openDialog({
        title: title,
        body: el('p', {}, message),
        confirmText: confirmText,
        danger: true
    });
}

export function showFieldErrors(form, details) {
    clearFieldErrors(form);
    if (!details) {
        return;
    }

    let firstInvalid = null;
    for (const name of Object.keys(details)) {
        const errorId = form.id + '-' + name + '-error';
        const message = el('p', { id: errorId, class: 'field-error' }, details[name]);
        const input = form.querySelector('[name="' + name + '"]');

        if (input === null) {
            const area = form.querySelector('[data-error-for="' + name + '"]');
            if (area === null) {
                showFormError(form, details[name]);
            } else {
                area.append(message);
            }
            continue;
        }

        input.setAttribute('aria-invalid', 'true');
        input.setAttribute('aria-describedby', errorId);

        const field = input.closest('.form-field') || input.parentElement;
        field.append(message);

        if (firstInvalid === null) {
            firstInvalid = input;
        }
    }

    if (firstInvalid !== null) {
        firstInvalid.focus();
    }
}

export function clearFieldErrors(form) {
    for (const message of form.querySelectorAll('.field-error')) {
        message.remove();
    }

    for (const input of form.querySelectorAll('[aria-invalid]')) {
        input.removeAttribute('aria-invalid');
        input.removeAttribute('aria-describedby');
    }
}

export function showFormError(form, message) {
    let box = form.querySelector('.form-error');
    if (box === null) {
        box = el('p', { class: 'form-error', role: 'alert' });
        form.prepend(box);
    }

    box.textContent = message;
    box.hidden = false;
}

export function hideFormError(form) {
    const box = form.querySelector('.form-error');
    if (box !== null) {
        box.hidden = true;
    }
}

export function createSkeletonCards(count) {
    const items = [];
    for (let i = 0; i < count; i++) {
        items.push(el('li', { class: 'skeleton skeleton-card', 'aria-hidden': 'true' }));
    }

    return items;
}

export function createEmptyState(message, linkText, linkHref) {
    const box = el('div', { class: 'empty-state' }, el('p', {}, message));
    if (linkText) {
        box.append(el('a', { class: 'btn btn-primary', href: linkHref }, linkText));
    }

    return box;
}

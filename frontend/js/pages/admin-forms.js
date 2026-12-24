// Small helpers shared by the admin tabs: form fields, edit dialogs and tables.

import { el, openDialog, showFieldErrors } from '../ui.js';

export function createField(field) {
    const id = 'field-' + field.name;
    let control;

    if (field.type === 'select') {
        const options = [el('option', { value: '' }, field.placeholder || 'Choose…')];
        for (const option of field.options) {
            options.push(el('option', { value: option.value }, option.text));
        }

        control = el('select', { id: id, name: field.name }, options);
    } else if (field.type === 'textarea') {
        control = el('textarea', { id: id, name: field.name, rows: 6 });
    } else {
        control = el('input', { id: id, name: field.name, type: field.type || 'text' });
    }

    if (field.value !== undefined && field.value !== null) {
        control.value = String(field.value);
    }

    return el('div', { class: 'form-field' }, el('label', { for: id }, field.label), control);
}

export function editInDialog(options) {
    const fieldElements = [];
    for (const field of options.fields) {
        fieldElements.push(createField(field));
    }

    const form = el('form', { id: 'dialog-form', class: 'form', novalidate: true }, fieldElements);

    async function handleConfirm() {
        const values = {};
        for (const field of options.fields) {
            values[field.name] = form.elements[field.name].value.trim();
        }

        try {
            await options.save(values);
            return true;
        } catch (error) {
            if (error.details) {
                showFieldErrors(form, error.details);
                return false;
            }

            throw error;
        }
    }

    return openDialog({
        title: options.title,
        body: form,
        confirmText: options.confirmText || 'Save',
        onConfirm: handleConfirm
    });
}

export function createTable(headers, rows, emptyMessage) {
    const headerCells = [];
    for (const header of headers) {
        headerCells.push(el('th', { scope: 'col' }, header));
    }

    let bodyRows = rows;
    if (rows.length === 0) {
        bodyRows = [el('tr', {}, el('td', { colspan: headers.length }, emptyMessage))];
    }

    return el('div', { class: 'table-wrap' },
        el('table', {},
            el('thead', {}, el('tr', {}, headerCells)),
            el('tbody', {}, bodyRows)));
}

export function createButton(text, className, onClick) {
    const button = el('button', { type: 'button', class: 'btn btn-small ' + (className || '') }, text);

    async function handleClick() {
        button.disabled = true;
        try {
            await onClick();
        } finally {
            button.disabled = false;
        }
    }

    button.addEventListener('click', handleClick);
    return button;
}

export function toNumber(value) {
    const number = parseInt(value, 10);
    return isNaN(number) ? 0 : number;
}

// Admin tab "Moderation": filter by status, approve, reject with a reason, download, edit, delete.

import { api } from '../api.js';
import { el, toast, formatPrice, formatDate, confirmDialog } from '../ui.js';
import { editInDialog, createTable, createButton, toNumber } from './admin-forms.js';

let panel = null;
let categories = [];
let subjects = [];

export async function showModeration(container) {
    panel = container;

    const filter = el('select', { id: 'moderation-status', name: 'status' },
        el('option', { value: 'Pending' }, 'Waiting for review'),
        el('option', { value: 'Approved' }, 'Approved'),
        el('option', { value: 'Rejected' }, 'Rejected'),
        el('option', { value: '' }, 'All materials'));

    filter.addEventListener('change', loadMaterials);

    panel.replaceChildren(
        el('div', { class: 'panel-toolbar' },
            el('label', { for: 'moderation-status' }, 'Show'),
            filter),
        el('div', { id: 'moderation-table' }, el('p', {}, 'Loading…')));

    try {
        const lookups = await Promise.all([api('/api/admin/categories'), api('/api/admin/subjects')]);
        categories = lookups[0];
        subjects = lookups[1];
    } catch (error) {
        toast('The categories and subjects could not be loaded.', 'error');
    }

    await loadMaterials();
}

async function loadMaterials() {
    const status = document.getElementById('moderation-status').value;
    const target = document.getElementById('moderation-table');

    try {
        const materials = await api('/api/admin/materials' + (status === '' ? '' : '?status=' + status));
        const rows = [];
        for (const material of materials) {
            rows.push(createRow(material));
        }

        target.replaceChildren(createTable(
            ['Material', 'Seller', 'Price', 'Status', 'Added', 'Actions'],
            rows,
            'No materials with this status.'));
    } catch (error) {
        target.replaceChildren(el('p', { class: 'form-error' }, error.message));
    }
}

function createRow(material) {
    const statusText = material.isDeleted ? 'Deleted' : material.status;
    const statusClass = material.isDeleted ? 'status-deleted' : 'status-' + material.status.toLowerCase();

    return el('tr', {},
        el('td', {},
            el('a', { href: '/material.html?id=' + material.id }, material.title),
            el('div', { class: 'card-meta' }, material.subjectName + ' · ' + material.universityName + ' · ' + material.pageCount + ' pages'),
            material.rejectionReason ? el('div', { class: 'card-meta' }, 'Reason: ' + material.rejectionReason) : null),
        el('td', {}, material.sellerName, el('div', { class: 'card-meta' }, material.sellerEmail)),
        el('td', {}, formatPrice(material.price)),
        el('td', {}, el('span', { class: 'status ' + statusClass }, statusText)),
        el('td', {}, formatDate(material.createdAt)),
        el('td', {}, createActions(material)));
}

function createActions(material) {
    const actions = el('div', { class: 'table-actions' },
        el('a', { class: 'btn btn-small', href: '/api/materials/' + material.id + '/download' }, 'Download'));

    if (material.isDeleted) {
        return actions;
    }

    if (material.status !== 'Approved') {
        actions.append(createButton('Approve', 'btn-primary', createApproveHandler(material)));
    }

    if (material.status !== 'Rejected') {
        actions.append(createButton('Reject', '', createRejectHandler(material)));
    }

    actions.append(
        createButton('Edit', '', createEditHandler(material)),
        createButton('Delete', 'btn-danger', createDeleteHandler(material)));

    return actions;
}

function createApproveHandler(material) {
    return async function () {
        try {
            await api('/api/admin/materials/' + material.id + '/approve', { method: 'POST' });
            toast('"' + material.title + '" is now in the catalog.', 'success');
            await loadMaterials();
        } catch (error) {
            toast(error.message, 'error');
        }
    };
}

function createRejectHandler(material) {
    return async function () {
        async function save(values) {
            await api('/api/admin/materials/' + material.id + '/reject', { method: 'POST', body: { reason: values.reason } });
        }

        const saved = await editInDialog({
            title: 'Reject "' + material.title + '"',
            confirmText: 'Reject material',
            fields: [{ name: 'reason', label: 'Reason shown to the seller (5-500 characters)', type: 'textarea' }],
            save: save
        });

        if (saved) {
            toast('Material rejected.', 'success');
            await loadMaterials();
        }
    };
}

function createEditHandler(material) {
    return async function () {
        const categoryOptions = [];
        for (const category of categories) {
            categoryOptions.push({ value: category.id, text: category.name });
        }

        const subjectOptions = [];
        for (const subject of subjects) {
            subjectOptions.push({
                value: subject.id,
                text: subject.universityName + ' – ' + subject.facultyName + ' – ' + subject.name + ' (year ' + subject.studyYear + ')'
            });
        }

        async function save(values) {
            await api('/api/admin/materials/' + material.id, {
                method: 'PUT',
                body: {
                    title: values.title,
                    description: values.description,
                    price: values.price,
                    subjectId: toNumber(values.subjectId),
                    categoryId: toNumber(values.categoryId)
                }
            });
        }

        const saved = await editInDialog({
            title: 'Edit material',
            fields: [
                { name: 'title', label: 'Title', value: material.title },
                { name: 'description', label: 'Description', type: 'textarea', value: material.description },
                { name: 'price', label: 'Price (RON)', value: (material.price / 100).toFixed(2) },
                { name: 'subjectId', label: 'Subject', type: 'select', options: subjectOptions, value: material.subjectId },
                { name: 'categoryId', label: 'Category', type: 'select', options: categoryOptions, value: material.categoryId }
            ],
            save: save
        });

        if (saved) {
            toast('Material updated.', 'success');
            await loadMaterials();
        }
    };
}

function createDeleteHandler(material) {
    return async function () {
        const confirmed = await confirmDialog(
            'Delete this material?',
            '"' + material.title + '" will be removed from the catalog. Buyers keep access to it.',
            'Delete material');

        if (!confirmed) {
            return;
        }

        try {
            await api('/api/admin/materials/' + material.id, { method: 'DELETE' });
            toast('Material deleted.', 'success');
            await loadMaterials();
        } catch (error) {
            toast(error.message, 'error');
        }
    };
}

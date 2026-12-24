// Seller dashboard: totals, table of own materials, edit and delete with a confirmation dialog.

import { api } from '../api.js';
import { layoutReady } from '../layout.js';
import { el, toast, formatPrice, formatDate, confirmDialog, createEmptyState } from '../ui.js';

const tableBody = document.getElementById('seller-materials');

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    showSavedMessage();
    await loadMaterials();
}

function showSavedMessage() {
    const saved = new URLSearchParams(window.location.search).get('saved');
    if (saved === 'created') {
        toast('Material sent for review. It appears in the catalog after an admin approves it.', 'success');
    } else if (saved === 'updated') {
        toast('Changes saved.', 'success');
    }

    if (saved !== null) {
        history.replaceState(null, '', '/seller.html');
    }
}

async function loadMaterials() {
    try {
        const materials = await api('/api/seller/materials');
        renderSummary(materials);
        renderTable(materials);
    } catch (error) {
        tableBody.replaceChildren(createMessageRow('Your materials could not be loaded. Please refresh the page.'));
    }
}

function renderSummary(materials) {
    let activeCount = 0;
    let sales = 0;
    let revenue = 0;

    for (const material of materials) {
        if (!material.isDeleted) {
            activeCount++;
        }

        sales += material.sales;
        revenue += material.revenue;
    }

    document.getElementById('summary-materials').textContent = String(activeCount);
    document.getElementById('summary-sales').textContent = String(sales);
    document.getElementById('summary-revenue').textContent = formatPrice(revenue);
}

function renderTable(materials) {
    if (materials.length === 0) {
        document.getElementById('seller-table').replaceChildren(
            createEmptyState('You have not published any materials yet.', 'Publish your first material', '/seller-material.html'));
        return;
    }

    const rows = [];
    for (const material of materials) {
        rows.push(createRow(material));
    }

    tableBody.replaceChildren(...rows);
}

function createRow(material) {
    const statusText = material.isDeleted ? 'Deleted' : material.status;
    const statusClass = material.isDeleted ? 'status status-deleted' : 'status status-' + material.status.toLowerCase();

    const title = material.isDeleted
        ? el('span', {}, material.title)
        : el('a', { href: '/material.html?id=' + material.id }, material.title);

    return el('tr', {},
        el('td', {}, title, el('div', { class: 'card-meta' }, 'Added ' + formatDate(material.createdAt))),
        el('td', {}, el('span', { class: statusClass }, statusText)),
        el('td', {}, material.rejectionReason || '–'),
        el('td', {}, formatPrice(material.price)),
        el('td', {}, String(material.sales)),
        el('td', {}, formatPrice(material.revenue)),
        el('td', {}, material.isDeleted ? '–' : createActions(material)));
}

function createActions(material) {
    const deleteButton = el('button', { type: 'button', class: 'btn btn-danger btn-small' }, 'Delete');

    async function handleDeleteClick() {
        const confirmed = await confirmDialog(
            'Delete this material?',
            '"' + material.title + '" will disappear from the catalog. Buyers who already paid for it keep it in their library.',
            'Delete material');

        if (!confirmed) {
            return;
        }

        try {
            await api('/api/seller/materials/' + material.id, { method: 'DELETE' });
            toast('Material deleted.', 'success');
            await loadMaterials();
        } catch (error) {
            toast(error.message, 'error');
        }
    }

    deleteButton.addEventListener('click', handleDeleteClick);

    return el('div', { class: 'table-actions' },
        el('a', { class: 'btn btn-small', href: '/seller-material.html?id=' + material.id }, 'Edit'),
        deleteButton);
}

function createMessageRow(message) {
    return el('tr', {}, el('td', { colspan: 7 }, message));
}

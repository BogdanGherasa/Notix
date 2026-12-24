// Admin tab "Activity log": one day of the log file, filtered by user and action, plus a download link.

import { api } from '../api.js';
import { el } from '../ui.js';
import { createTable } from './admin-forms.js';

const ACTIONS = [
    'Register', 'Login', 'LoginFailed', 'Logout',
    'MaterialCreated', 'MaterialUpdated', 'MaterialDeleted', 'FileRejected',
    'MaterialApproved', 'MaterialRejected', 'UserBlocked', 'UserUnblocked', 'CatalogDataChanged',
    'OrderCreated', 'OrderPaid', 'Download', 'ReviewCreated'
];

let form = null;

export async function showLogs(container) {
    const actionOptions = [el('option', { value: '' }, 'All actions')];
    for (const action of ACTIONS) {
        actionOptions.push(el('option', { value: action }, action));
    }

    form = el('form', { id: 'log-filters', class: 'log-filters' },
        el('div', { class: 'form-field' },
            el('label', { for: 'log-date' }, 'Day'),
            el('input', { id: 'log-date', name: 'date', type: 'date', value: todayText(), max: todayText() })),
        el('div', { class: 'form-field' },
            el('label', { for: 'log-user' }, 'User ID'),
            el('input', { id: 'log-user', name: 'userId', type: 'number', min: 1 })),
        el('div', { class: 'form-field' },
            el('label', { for: 'log-action' }, 'Action'),
            el('select', { id: 'log-action', name: 'action' }, actionOptions)),
        el('button', { type: 'submit', class: 'btn btn-primary' }, 'Show'),
        el('a', { id: 'log-download', class: 'btn', href: '#' }, 'Download this day'));

    form.addEventListener('submit', handleSubmit);

    container.replaceChildren(form, el('div', { id: 'log-table' }));
    await loadLogs();
}

function handleSubmit(event) {
    event.preventDefault();
    loadLogs();
}

async function loadLogs() {
    const params = new URLSearchParams();
    params.set('date', form.elements.date.value || todayText());

    if (form.elements.userId.value !== '') {
        params.set('userId', form.elements.userId.value);
    }

    if (form.elements.action.value !== '') {
        params.set('action', form.elements.action.value);
    }

    document.getElementById('log-download').href = '/api/admin/logs/download?date=' + params.get('date');
    const target = document.getElementById('log-table');

    try {
        const entries = await api('/api/admin/logs?' + params.toString());
        const rows = [];
        for (const entry of entries) {
            rows.push(el('tr', {},
                el('td', {}, entry.time),
                el('td', {}, entry.action),
                el('td', {}, entry.userId === null ? '–' : String(entry.userId)),
                el('td', {}, entry.email || '–'),
                el('td', {}, entry.ip || '–'),
                el('td', {}, entry.details || '')));
        }

        target.replaceChildren(
            el('p', { class: 'card-meta' }, entries.length + ' entries'),
            createTable(['Time', 'Action', 'User ID', 'Email', 'IP', 'Details'], rows, 'No entries for this day and filter.'));
    } catch (error) {
        target.replaceChildren(el('p', { class: 'form-error' }, error.message));
    }
}

function todayText() {
    const now = new Date();
    const month = String(now.getMonth() + 1).padStart(2, '0');
    const day = String(now.getDate()).padStart(2, '0');
    return now.getFullYear() + '-' + month + '-' + day;
}

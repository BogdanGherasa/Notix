// Admin tab "Users": all accounts, with block and unblock buttons.

import { api } from '../api.js';
import { el, toast, formatDate, confirmDialog } from '../ui.js';
import { createTable, createButton } from './admin-forms.js';

let panel = null;

export async function showUsers(container) {
    panel = container;
    panel.replaceChildren(el('p', {}, 'Loading…'));
    await loadUsers();
}

async function loadUsers() {
    try {
        const users = await api('/api/admin/users');
        const rows = [];
        for (const user of users) {
            rows.push(createRow(user));
        }

        panel.replaceChildren(createTable(['Name', 'Email', 'Role', 'Status', 'Joined', 'Actions'], rows, 'No users yet.'));
    } catch (error) {
        panel.replaceChildren(el('p', { class: 'form-error' }, error.message));
    }
}

function createRow(user) {
    let action = '–';
    if (user.role !== 'Admin') {
        action = user.isBlocked
            ? createButton('Unblock', '', createUnblockHandler(user))
            : createButton('Block', 'btn-danger', createBlockHandler(user));
    }

    return el('tr', {},
        el('td', {}, user.displayName),
        el('td', {}, user.email),
        el('td', {}, user.role),
        el('td', {}, el('span', { class: user.isBlocked ? 'status status-rejected' : 'status status-approved' }, user.isBlocked ? 'Blocked' : 'Active')),
        el('td', {}, formatDate(user.createdAt)),
        el('td', {}, action));
}

function createBlockHandler(user) {
    return async function () {
        const confirmed = await confirmDialog('Block ' + user.displayName + '?', user.email + ' will not be able to log in until you unblock the account.', 'Block user');
        if (!confirmed) {
            return;
        }

        await changeBlockState(user, 'block', 'User blocked.');
    };
}

function createUnblockHandler(user) {
    return async function () {
        await changeBlockState(user, 'unblock', 'User unblocked.');
    };
}

async function changeBlockState(user, action, message) {
    try {
        await api('/api/admin/users/' + user.id + '/' + action, { method: 'POST' });
        toast(message, 'success');
        await loadUsers();
    } catch (error) {
        toast(error.message, 'error');
    }
}

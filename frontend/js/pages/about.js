// About page: fills the table of universities and faculties.

import { api } from '../api.js';
import { el } from '../ui.js';

loadUniversities();

async function loadUniversities() {
    const body = document.getElementById('universities-body');

    try {
        const universities = await api('/api/lookups/universities');
        if (universities.length === 0) {
            body.replaceChildren(createMessageRow('No universities have been added yet.'));
            return;
        }

        const rows = [];
        for (const university of universities) {
            rows.push(el('tr', {},
                el('th', { scope: 'row' }, university.name),
                el('td', {}, university.city),
                el('td', {}, listFacultyNames(university.faculties))));
        }

        body.replaceChildren(...rows);
    } catch (error) {
        body.replaceChildren(createMessageRow('The list of universities could not be loaded.'));
    }
}

function listFacultyNames(faculties) {
    if (faculties.length === 0) {
        return '–';
    }

    const names = [];
    for (const faculty of faculties) {
        names.push(faculty.name);
    }

    return names.join(', ');
}

function createMessageRow(message) {
    return el('tr', {}, el('td', { colspan: 3 }, message));
}

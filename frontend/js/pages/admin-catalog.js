// Admin tab "Catalog data": categories, universities, faculties and subjects (add, rename, delete).

import { api } from '../api.js';
import { el, toast, confirmDialog } from '../ui.js';
import { editInDialog, createTable, createButton, toNumber } from './admin-forms.js';

let panel = null;
let universities = [];
let faculties = [];

export async function showCatalogData(container) {
    panel = container;
    panel.replaceChildren(
        createSection('Categories', 'categories-area', 'Add category', addCategory),
        createSection('Universities', 'universities-area', 'Add university', addUniversity),
        createSection('Faculties', 'faculties-area', 'Add faculty', addFaculty),
        createSection('Subjects', 'subjects-area', 'Add subject', addSubject));

    await reloadAll();
}

function createSection(title, areaId, addText, onAdd) {
    return el('section', { class: 'admin-section' },
        el('div', { class: 'panel-toolbar' },
            el('h2', {}, title),
            createButton(addText, 'btn-primary', onAdd)),
        el('div', { id: areaId }, el('p', {}, 'Loading…')));
}

async function reloadAll() {
    try {
        const data = await Promise.all([
            api('/api/admin/categories'),
            api('/api/admin/universities'),
            api('/api/admin/faculties'),
            api('/api/admin/subjects')
        ]);

        universities = data[1];
        faculties = data[2];

        renderCategories(data[0]);
        renderUniversities(data[1]);
        renderFaculties(data[2]);
        renderSubjects(data[3]);
    } catch (error) {
        panel.prepend(el('p', { class: 'form-error' }, error.message));
    }
}

async function runAndReload(action, message) {
    try {
        await action();
        toast(message, 'success');
        await reloadAll();
    } catch (error) {
        toast(error.message, 'error');
    }
}

function createDeleteButton(name, path) {
    async function handleDelete() {
        const confirmed = await confirmDialog('Delete ' + name + '?', 'This cannot be undone. Items that are still in use cannot be deleted.', 'Delete');
        if (!confirmed) {
            return;
        }

        async function remove() {
            await api(path, { method: 'DELETE' });
        }

        await runAndReload(remove, 'Deleted.');
    }

    return createButton('Delete', 'btn-danger', handleDelete);
}

async function openEditor(title, fields, method, path, buildBody) {
    async function save(values) {
        await api(path, { method: method, body: buildBody(values) });
    }

    const saved = await editInDialog({ title: title, fields: fields, save: save });
    if (saved) {
        toast('Saved.', 'success');
        await reloadAll();
    }
}

function universityOptions() {
    const options = [];
    for (const university of universities) {
        options.push({ value: university.id, text: university.name });
    }

    return options;
}

function facultyOptions() {
    const options = [];
    for (const faculty of faculties) {
        options.push({ value: faculty.id, text: faculty.universityName + ' – ' + faculty.name });
    }

    return options;
}

/* Categories */

function buildCategoryBody(values) {
    return { name: values.name };
}

function categoryFields(category) {
    return [{ name: 'name', label: 'Name (2-50 characters)', value: category ? category.name : '' }];
}

async function addCategory() {
    await openEditor('Add category', categoryFields(null), 'POST', '/api/admin/categories', buildCategoryBody);
}

function renderCategories(categories) {
    const rows = [];
    for (const category of categories) {
        rows.push(el('tr', {},
            el('td', {}, category.name),
            el('td', {}, el('div', { class: 'table-actions' },
                createButton('Rename', '', createCategoryEditor(category)),
                createDeleteButton('"' + category.name + '"', '/api/admin/categories/' + category.id)))));
    }

    document.getElementById('categories-area').replaceChildren(createTable(['Name', 'Actions'], rows, 'No categories yet.'));
}

function createCategoryEditor(category) {
    return async function () {
        await openEditor('Rename category', categoryFields(category), 'PUT', '/api/admin/categories/' + category.id, buildCategoryBody);
    };
}

/* Universities */

function buildUniversityBody(values) {
    return { name: values.name, city: values.city };
}

function universityFields(university) {
    return [
        { name: 'name', label: 'Name', value: university ? university.name : '' },
        { name: 'city', label: 'City', value: university ? university.city : '' }
    ];
}

async function addUniversity() {
    await openEditor('Add university', universityFields(null), 'POST', '/api/admin/universities', buildUniversityBody);
}

function renderUniversities(items) {
    const rows = [];
    for (const university of items) {
        rows.push(el('tr', {},
            el('td', {}, university.name),
            el('td', {}, university.city),
            el('td', {}, el('div', { class: 'table-actions' },
                createButton('Rename', '', createUniversityEditor(university)),
                createDeleteButton('"' + university.name + '"', '/api/admin/universities/' + university.id)))));
    }

    document.getElementById('universities-area').replaceChildren(createTable(['Name', 'City', 'Actions'], rows, 'No universities yet.'));
}

function createUniversityEditor(university) {
    return async function () {
        await openEditor('Edit university', universityFields(university), 'PUT', '/api/admin/universities/' + university.id, buildUniversityBody);
    };
}

/* Faculties */

function buildFacultyBody(values) {
    return { universityId: toNumber(values.universityId), name: values.name };
}

function facultyFields(faculty) {
    return [
        { name: 'universityId', label: 'University', type: 'select', options: universityOptions(), value: faculty ? faculty.universityId : '' },
        { name: 'name', label: 'Name', value: faculty ? faculty.name : '' }
    ];
}

async function addFaculty() {
    await openEditor('Add faculty', facultyFields(null), 'POST', '/api/admin/faculties', buildFacultyBody);
}

function renderFaculties(items) {
    const rows = [];
    for (const faculty of items) {
        rows.push(el('tr', {},
            el('td', {}, faculty.name),
            el('td', {}, faculty.universityName),
            el('td', {}, el('div', { class: 'table-actions' },
                createButton('Rename', '', createFacultyEditor(faculty)),
                createDeleteButton('"' + faculty.name + '"', '/api/admin/faculties/' + faculty.id)))));
    }

    document.getElementById('faculties-area').replaceChildren(createTable(['Name', 'University', 'Actions'], rows, 'No faculties yet.'));
}

function createFacultyEditor(faculty) {
    return async function () {
        await openEditor('Edit faculty', facultyFields(faculty), 'PUT', '/api/admin/faculties/' + faculty.id, buildFacultyBody);
    };
}

/* Subjects */

function buildSubjectBody(values) {
    return { facultyId: toNumber(values.facultyId), name: values.name, studyYear: toNumber(values.studyYear) };
}

function subjectFields(subject) {
    return [
        { name: 'facultyId', label: 'Faculty', type: 'select', options: facultyOptions(), value: subject ? subject.facultyId : '' },
        { name: 'name', label: 'Name', value: subject ? subject.name : '' },
        { name: 'studyYear', label: 'Year of study (1-6)', type: 'number', value: subject ? subject.studyYear : '' }
    ];
}

async function addSubject() {
    await openEditor('Add subject', subjectFields(null), 'POST', '/api/admin/subjects', buildSubjectBody);
}

function renderSubjects(items) {
    const rows = [];
    for (const subject of items) {
        rows.push(el('tr', {},
            el('td', {}, subject.name),
            el('td', {}, String(subject.studyYear)),
            el('td', {}, subject.facultyName, el('div', { class: 'card-meta' }, subject.universityName)),
            el('td', {}, el('div', { class: 'table-actions' },
                createButton('Rename', '', createSubjectEditor(subject)),
                createDeleteButton('"' + subject.name + '"', '/api/admin/subjects/' + subject.id)))));
    }

    document.getElementById('subjects-area').replaceChildren(createTable(['Name', 'Year', 'Faculty', 'Actions'], rows, 'No subjects yet.'));
}

function createSubjectEditor(subject) {
    return async function () {
        await openEditor('Edit subject', subjectFields(subject), 'PUT', '/api/admin/subjects/' + subject.id, buildSubjectBody);
    };
}

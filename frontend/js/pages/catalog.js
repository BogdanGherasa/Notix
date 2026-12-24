// Catalog: search, cascading filters, sorting and pagination. The filters live in the URL.

import { api } from '../api.js';
import { createMaterialCard } from '../material-card.js';
import { el, createSkeletonCards, createEmptyState } from '../ui.js';

const SEARCH_DELAY_MS = 300;
const FILTER_NAMES = ['search', 'universityId', 'facultyId', 'categoryId', 'minPrice', 'maxPrice', 'sort'];

const form = document.getElementById('filters');
const universitySelect = document.getElementById('filter-university');
const facultySelect = document.getElementById('filter-faculty');
const results = document.getElementById('results');
const resultCount = document.getElementById('result-count');
const pagination = document.getElementById('pagination');

let universities = [];
let currentPage = 1;
let searchTimer = null;
let requestNumber = 0;

init();

async function init() {
    const params = new URLSearchParams(window.location.search);
    currentPage = readPage(params);

    await loadLookups();
    fillFormFromUrl(params);

    form.addEventListener('submit', handleSubmit);
    form.addEventListener('change', handleFilterChange);
    form.addEventListener('reset', handleReset);
    document.getElementById('filter-search').addEventListener('input', handleSearchInput);

    await loadResults();
}

async function loadLookups() {
    try {
        const lookups = await Promise.all([api('/api/lookups/universities'), api('/api/lookups/categories')]);
        universities = lookups[0];

        for (const university of universities) {
            universitySelect.append(el('option', { value: university.id }, university.name));
        }

        const categorySelect = document.getElementById('filter-category');
        for (const category of lookups[1]) {
            categorySelect.append(el('option', { value: category.id }, category.name));
        }
    } catch (error) {
        resultCount.textContent = 'The filters could not be loaded.';
    }
}

function fillFormFromUrl(params) {
    for (const name of FILTER_NAMES) {
        const value = params.get(name);
        if (value !== null && form.elements[name]) {
            form.elements[name].value = value;
        }
    }

    fillFaculties();
    const facultyId = params.get('facultyId');
    if (facultyId !== null) {
        facultySelect.value = facultyId;
    }
}

function fillFaculties() {
    const university = findUniversity(universitySelect.value);
    facultySelect.replaceChildren(el('option', { value: '' }, 'All faculties'));

    if (university === null) {
        facultySelect.disabled = true;
        return;
    }

    for (const faculty of university.faculties) {
        facultySelect.append(el('option', { value: faculty.id }, faculty.name));
    }

    facultySelect.disabled = false;
}

function findUniversity(id) {
    for (const university of universities) {
        if (String(university.id) === id) {
            return university;
        }
    }

    return null;
}

function handleSubmit(event) {
    event.preventDefault();
    clearTimeout(searchTimer);
    applyFilters();
}

function handleFilterChange(event) {
    if (event.target.name === 'search') {
        return;
    }

    if (event.target === universitySelect) {
        fillFaculties();
    }

    applyFilters();
}

function handleSearchInput() {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(applyFilters, SEARCH_DELAY_MS);
}

function handleReset() {
    setTimeout(afterReset, 0);
}

function afterReset() {
    fillFaculties();
    applyFilters();
}

function applyFilters() {
    currentPage = 1;
    loadResults();
}

function goToPage(page) {
    currentPage = page;
    loadResults();
    document.getElementById('results-title').scrollIntoView({ behavior: 'smooth' });
}

function buildQuery() {
    const params = new URLSearchParams();
    for (const name of FILTER_NAMES) {
        const value = form.elements[name].value.trim();
        if (value !== '') {
            params.set(name, value);
        }
    }

    if (currentPage > 1) {
        params.set('page', String(currentPage));
    }

    return params;
}

async function loadResults() {
    const params = buildQuery();
    const queryText = params.toString();
    history.replaceState(null, '', queryText === '' ? '/catalog.html' : '/catalog.html?' + queryText);

    requestNumber++;
    const thisRequest = requestNumber;

    results.setAttribute('aria-busy', 'true');
    results.replaceChildren(...createSkeletonCards(8));
    pagination.replaceChildren();

    try {
        const page = await api('/api/materials' + (queryText === '' ? '' : '?' + queryText));
        if (thisRequest !== requestNumber) {
            return;
        }

        renderResults(page);
    } catch (error) {
        if (thisRequest !== requestNumber) {
            return;
        }

        results.replaceChildren();
        resultCount.textContent = error.status === 400 ? error.message : 'The materials could not be loaded. Please try again.';
    } finally {
        if (thisRequest === requestNumber) {
            results.removeAttribute('aria-busy');
        }
    }
}

function renderResults(page) {
    if (page.items.length === 0) {
        resultCount.textContent = 'No materials found';
        results.replaceChildren(el('li', { class: 'card-grid-message' },
            createEmptyState('No materials match these filters. Try a shorter search or clear some filters.')));
        return;
    }

    resultCount.textContent = page.total === 1 ? '1 material found' : page.total + ' materials found';

    const cards = [];
    for (const material of page.items) {
        cards.push(createMaterialCard(material));
    }

    results.replaceChildren(...cards);
    renderPagination(page);
}

function renderPagination(page) {
    const pageCount = Math.ceil(page.total / page.pageSize);
    if (pageCount <= 1) {
        return;
    }

    pagination.append(createPageButton('‹', page.page - 1, 'Previous page', page.page === 1));
    for (let number = 1; number <= pageCount; number++) {
        const button = createPageButton(String(number), number, 'Page ' + number, false);
        if (number === page.page) {
            button.setAttribute('aria-current', 'page');
        }

        pagination.append(button);
    }

    pagination.append(createPageButton('›', page.page + 1, 'Next page', page.page === pageCount));
}

function createPageButton(text, page, label, disabled) {
    const button = el('button', { type: 'button', 'aria-label': label, disabled: disabled }, text);

    function handleClick() {
        goToPage(page);
    }

    button.addEventListener('click', handleClick);
    return button;
}

function readPage(params) {
    const page = parseInt(params.get('page') || '1', 10);
    if (isNaN(page) || page < 1) {
        return 1;
    }

    return page;
}

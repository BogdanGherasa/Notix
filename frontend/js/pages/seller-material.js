// Publish or edit a material: cascading selects, file checks, local image previews and an upload progress bar.

import { api, uploadForm } from '../api.js';
import { layoutReady } from '../layout.js';
import { el, showFieldErrors, clearFieldErrors, showFormError, hideFormError } from '../ui.js';

const MAX_FILE_BYTES = 12 * 1024 * 1024;
const MAX_PREVIEWS = 4;
const IMAGE_EXTENSIONS = ['.jpg', '.jpeg', '.png'];

const form = document.getElementById('material-form');
const universitySelect = form.elements.universityId;
const facultySelect = form.elements.facultyId;
const subjectSelect = form.elements.subjectId;

const materialId = readMaterialId();
let universities = [];

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    try {
        const lookups = await Promise.all([api('/api/lookups/universities'), api('/api/lookups/categories')]);
        universities = lookups[0];
        fillSelect(universitySelect, universities, 'Choose a university');
        fillSelect(form.elements.categoryId, lookups[1], 'Choose a category');
    } catch (error) {
        showFormError(form, 'The universities and categories could not be loaded. Please refresh the page.');
        return;
    }

    universitySelect.addEventListener('change', handleUniversityChange);
    facultySelect.addEventListener('change', handleFacultyChange);
    form.elements.cover.addEventListener('change', handleCoverChange);
    form.elements.previews.addEventListener('change', handlePreviewsChange);
    form.addEventListener('submit', handleSubmit);

    if (materialId !== null) {
        await loadMaterialForEdit();
    }
}

function readMaterialId() {
    const id = parseInt(new URLSearchParams(window.location.search).get('id'), 10);
    if (isNaN(id) || id < 1) {
        return null;
    }

    return id;
}

function fillSelect(select, items, placeholder) {
    const options = [el('option', { value: '' }, placeholder)];
    for (const item of items) {
        const text = item.studyYear ? item.name + ' (year ' + item.studyYear + ')' : item.name;
        options.push(el('option', { value: item.id }, text));
    }

    select.replaceChildren(...options);
    select.disabled = items.length === 0;
}

function findById(items, id) {
    for (const item of items) {
        if (String(item.id) === String(id)) {
            return item;
        }
    }

    return null;
}

function handleUniversityChange() {
    const university = findById(universities, universitySelect.value);
    fillSelect(facultySelect, university === null ? [] : university.faculties, 'Choose a faculty');
    fillSelect(subjectSelect, [], 'Choose a subject');
}

function handleFacultyChange() {
    const university = findById(universities, universitySelect.value);
    const faculty = university === null ? null : findById(university.faculties, facultySelect.value);
    fillSelect(subjectSelect, faculty === null ? [] : faculty.subjects, 'Choose a subject');
}

async function loadMaterialForEdit() {
    let material;
    try {
        material = await api('/api/seller/materials/' + materialId);
    } catch (error) {
        showFormError(form, error.message);
        form.querySelector('button[type="submit"]').disabled = true;
        return;
    }

    document.title = 'Edit material | Notix';
    document.getElementById('page-title').textContent = 'Edit material';
    document.getElementById('page-intro').textContent = 'Change the details of "' + material.title + '". Leave the file fields empty to keep the current files.';
    document.getElementById('edit-warning').hidden = false;
    form.querySelector('button[type="submit"]').textContent = 'Save changes';

    form.elements.title.value = material.title;
    form.elements.description.value = material.description;
    form.elements.price.value = (material.price / 100).toFixed(2);
    form.elements.tags.value = material.tags.join(', ');
    form.elements.categoryId.value = material.categoryId;

    universitySelect.value = material.universityId;
    handleUniversityChange();
    facultySelect.value = material.facultyId;
    handleFacultyChange();
    subjectSelect.value = material.subjectId;

    form.elements.pdf.required = false;
    form.elements.cover.required = false;
    document.getElementById('pdf-hint').textContent = 'Optional. A new PDF sends the material back to review.';
    document.getElementById('cover-hint').textContent = 'Optional. JPG or PNG, max 12 MB.';

    const currentImages = [el('img', { src: material.coverUrl, alt: 'Current cover', width: 90, height: 120 })];
    for (let i = 0; i < material.previewUrls.length; i++) {
        currentImages.push(el('img', { src: material.previewUrls[i], alt: 'Current preview ' + (i + 1), width: 90, height: 120 }));
    }

    document.getElementById('current-files').replaceChildren(
        el('p', { class: 'form-hint' }, 'Current cover and previews:'),
        el('div', { class: 'image-previews' }, currentImages));
}

function handleCoverChange() {
    showLocalPreviews(form.elements.cover.files, document.getElementById('cover-preview'));
}

function handlePreviewsChange() {
    showLocalPreviews(form.elements.previews.files, document.getElementById('previews-preview'));
}

function showLocalPreviews(files, container) {
    container.replaceChildren();

    for (const file of files) {
        if (!hasExtension(file.name, IMAGE_EXTENSIONS)) {
            continue;
        }

        const image = el('img', { alt: 'Selected image ' + file.name, width: 90, height: 120 });
        const reader = new FileReader();

        function handleLoad() {
            image.src = reader.result;
        }

        reader.addEventListener('load', handleLoad);
        reader.readAsDataURL(file);
        container.append(image);
    }
}

function hasExtension(fileName, extensions) {
    const lowerName = fileName.toLowerCase();
    for (const extension of extensions) {
        if (lowerName.endsWith(extension)) {
            return true;
        }
    }

    return false;
}

function validateForm() {
    const errors = {};
    const title = form.elements.title.value.trim();
    const description = form.elements.description.value.trim();
    const price = parseFloat(form.elements.price.value.trim().replace(',', '.'));
    const isNew = materialId === null;

    if (title.length < 5 || title.length > 120) {
        errors.title = 'The title must have 5-120 characters.';
    }

    if (description.length < 20 || description.length > 3000) {
        errors.description = 'The description must have 20-3000 characters.';
    }

    if (isNaN(price) || price < 2 || price > 500) {
        errors.price = 'The price must be between 2 and 500 RON.';
    }

    if (subjectSelect.value === '') {
        errors.subjectId = 'Choose a subject.';
    }

    if (form.elements.categoryId.value === '') {
        errors.categoryId = 'Choose a category.';
    }

    const tagError = validateTags(form.elements.tags.value);
    if (tagError !== null) {
        errors.tags = tagError;
    }

    const pdfFile = form.elements.pdf.files[0];
    if (isNew && !pdfFile) {
        errors.pdf = 'The PDF file is required.';
    } else if (pdfFile) {
        const pdfError = validateFile(pdfFile, ['.pdf'], 'PDF');
        if (pdfError !== null) {
            errors.pdf = pdfError;
        }
    }

    const coverFile = form.elements.cover.files[0];
    if (isNew && !coverFile) {
        errors.cover = 'The cover image is required.';
    } else if (coverFile) {
        const coverError = validateFile(coverFile, IMAGE_EXTENSIONS, 'JPG or PNG');
        if (coverError !== null) {
            errors.cover = coverError;
        }
    }

    const previewFiles = form.elements.previews.files;
    if (previewFiles.length > MAX_PREVIEWS) {
        errors.previews = 'Upload at most 4 preview images.';
    } else {
        for (const file of previewFiles) {
            const previewError = validateFile(file, IMAGE_EXTENSIONS, 'JPG or PNG');
            if (previewError !== null) {
                errors.previews = previewError;
                break;
            }
        }
    }

    return errors;
}

function validateTags(text) {
    const tags = [];
    for (const part of text.split(',')) {
        const tag = part.trim();
        if (tag.length > 0) {
            tags.push(tag);
        }
    }

    if (tags.length > 10) {
        return 'Use at most 10 tags.';
    }

    for (const tag of tags) {
        if (tag.length < 2 || tag.length > 30) {
            return 'Each tag must have 2-30 characters.';
        }
    }

    return null;
}

function validateFile(file, extensions, typeName) {
    if (!hasExtension(file.name, extensions)) {
        return file.name + ' is not a ' + typeName + ' file.';
    }

    if (file.size > MAX_FILE_BYTES) {
        return file.name + ' is larger than 12 MB.';
    }

    return null;
}

async function handleSubmit(event) {
    event.preventDefault();
    clearFieldErrors(form);
    hideFormError(form);

    const errors = validateForm();
    if (Object.keys(errors).length > 0) {
        showFieldErrors(form, errors);
        return;
    }

    const formData = new FormData();
    formData.append('title', form.elements.title.value.trim());
    formData.append('description', form.elements.description.value.trim());
    formData.append('price', form.elements.price.value.trim());
    formData.append('subjectId', subjectSelect.value);
    formData.append('categoryId', form.elements.categoryId.value);
    formData.append('tags', form.elements.tags.value);

    if (form.elements.pdf.files[0]) {
        formData.append('pdf', form.elements.pdf.files[0]);
    }

    if (form.elements.cover.files[0]) {
        formData.append('cover', form.elements.cover.files[0]);
    }

    for (const file of form.elements.previews.files) {
        formData.append('previews', file);
    }

    const submitButton = form.querySelector('button[type="submit"]');
    const progress = document.getElementById('upload-progress');
    const progressText = document.getElementById('upload-progress-text');

    function handleProgress(percent) {
        progress.value = percent;
        progressText.textContent = percent < 100 ? 'Uploading… ' + percent + '%' : 'Checking the files…';
    }

    submitButton.disabled = true;
    progress.value = 0;
    document.getElementById('upload-status').hidden = false;

    try {
        const isNew = materialId === null;
        const path = isNew ? '/api/seller/materials' : '/api/seller/materials/' + materialId;
        await uploadForm(path, isNew ? 'POST' : 'PUT', formData, handleProgress);

        window.location.href = isNew ? '/seller.html?saved=created' : '/seller.html?saved=updated';
    } catch (error) {
        document.getElementById('upload-status').hidden = true;
        submitButton.disabled = false;

        if (error.details) {
            showFieldErrors(form, error.details);
        } else {
            showFormError(form, error.message);
        }
    }
}

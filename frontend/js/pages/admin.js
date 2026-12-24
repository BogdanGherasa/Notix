// Admin panel: tab switching. Each tab loads its data the first time it is opened.

import { layoutReady } from '../layout.js';
import { showModeration } from './admin-moderation.js';
import { showUsers } from './admin-users.js';
import { showCatalogData } from './admin-catalog.js';
import { showLogs } from './admin-logs.js';

const TAB_LOADERS = {
    moderation: showModeration,
    users: showUsers,
    catalog: showCatalogData,
    logs: showLogs
};

const tabs = document.querySelectorAll('[role="tab"]');
const loadedTabs = [];

init();

async function init() {
    const page = await layoutReady;
    if (!page.allowed) {
        return;
    }

    for (const tab of tabs) {
        tab.addEventListener('click', handleTabClick);
        tab.addEventListener('keydown', handleTabKeyDown);
    }

    const requested = window.location.hash.substring(1);
    selectTab(TAB_LOADERS[requested] ? requested : 'moderation');
}

function handleTabClick(event) {
    selectTab(event.currentTarget.dataset.tab);
}

function handleTabKeyDown(event) {
    const list = Array.from(tabs);
    const index = list.indexOf(event.currentTarget);
    let next = null;

    if (event.key === 'ArrowRight') {
        next = list[(index + 1) % list.length];
    } else if (event.key === 'ArrowLeft') {
        next = list[(index - 1 + list.length) % list.length];
    }

    if (next !== null) {
        event.preventDefault();
        selectTab(next.dataset.tab);
        next.focus();
    }
}

function selectTab(name) {
    for (const tab of tabs) {
        const isSelected = tab.dataset.tab === name;
        tab.setAttribute('aria-selected', isSelected ? 'true' : 'false');
        tab.tabIndex = isSelected ? 0 : -1;
        document.getElementById('panel-' + tab.dataset.tab).hidden = !isSelected;
    }

    history.replaceState(null, '', '#' + name);

    if (!loadedTabs.includes(name)) {
        loadedTabs.push(name);
        TAB_LOADERS[name](document.getElementById('panel-' + name));
    }
}

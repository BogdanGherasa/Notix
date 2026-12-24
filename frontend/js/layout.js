// Loaded by every page: protects the page if needed, then builds the header menu and the footer.

import { api } from './api.js';
import { getCurrentUser, requireRole, logout } from './auth.js';
import { el, toast } from './ui.js';

const PUBLIC_LINKS = [
    { href: '/catalog.html', text: 'Catalog' },
    { href: '/about.html', text: 'About' },
    { href: '/faq.html', text: 'FAQ' },
    { href: '/contact.html', text: 'Contact' }
];

const FOOTER_LINKS = [
    { href: '/about.html', text: 'About' },
    { href: '/faq.html', text: 'FAQ' },
    { href: '/contact.html', text: 'Contact' },
    { href: '/terms.html', text: 'Terms of use' },
    { href: '/privacy.html', text: 'Privacy policy' }
];

export const layoutReady = initLayout();

async function initLayout() {
    const requiredRoles = readRequiredRoles();

    let user;
    if (requiredRoles !== null) {
        user = await requireRole(requiredRoles);
        if (user === null) {
            return { allowed: false, user: null };
        }
    } else {
        user = await getCurrentUser();
    }

    renderHeader(user);
    renderFooter();

    if (user !== null && canBuy(user)) {
        await refreshCartBadge();
    }

    return { allowed: true, user: user };
}

function readRequiredRoles() {
    const value = document.body.getAttribute('data-require-role');
    if (value === null) {
        return null;
    }

    const roles = [];
    for (const part of value.split(',')) {
        const role = part.trim();
        if (role.length > 0) {
            roles.push(role);
        }
    }

    return roles;
}

function canBuy(user) {
    return user.role === 'Buyer' || user.role === 'Seller';
}

function buildMenuLinks(user) {
    const links = PUBLIC_LINKS.slice();

    if (user === null) {
        links.push({ href: '/login.html', text: 'Log in' });
        links.push({ href: '/register.html', text: 'Sign up' });
        return links;
    }

    if (canBuy(user)) {
        links.push({ href: '/cart.html', text: 'Cart', badge: true });
        links.push({ href: '/library.html', text: 'My library' });
    }

    if (user.role === 'Seller') {
        links.push({ href: '/seller.html', text: 'Seller dashboard' });
    }

    if (user.role === 'Admin') {
        links.push({ href: '/admin.html', text: 'Admin panel' });
    }

    return links;
}

function renderHeader(user) {
    const header = document.getElementById('site-header');
    if (header === null) {
        return;
    }

    const list = el('ul', { class: 'nav-list' });
    for (const link of buildMenuLinks(user)) {
        list.append(el('li', {}, createMenuLink(link)));
    }

    if (user !== null) {
        const logoutButton = el('button', { type: 'button', class: 'nav-logout' }, 'Log out');
        logoutButton.addEventListener('click', handleLogoutClick);
        list.append(el('li', {}, logoutButton));
    }

    const nav = el('nav', { id: 'site-nav', class: 'site-nav', 'aria-label': 'Main menu' }, list);

    const toggle = el('button', {
        type: 'button',
        class: 'nav-toggle',
        'aria-expanded': 'false',
        'aria-controls': 'site-nav',
        'aria-label': 'Open the menu'
    }, '☰');

    function handleToggleClick() {
        const isOpen = toggle.getAttribute('aria-expanded') === 'true';
        toggle.setAttribute('aria-expanded', isOpen ? 'false' : 'true');
        toggle.setAttribute('aria-label', isOpen ? 'Open the menu' : 'Close the menu');
        nav.classList.toggle('is-open', !isOpen);
    }

    toggle.addEventListener('click', handleToggleClick);

    const logo = el('a', { href: '/', class: 'logo' }, 'Notix');
    header.replaceChildren(el('div', { class: 'container header-inner' }, logo, toggle, nav));
}

function createMenuLink(link) {
    const attributes = { href: link.href };
    if (isCurrentPage(link.href)) {
        attributes['aria-current'] = 'page';
    }

    const anchor = el('a', attributes, link.text);

    if (link.badge) {
        anchor.append(el('span', { id: 'cart-badge', class: 'badge', hidden: true }, '0'));
    }

    return anchor;
}

function isCurrentPage(href) {
    const path = window.location.pathname;
    if (href === '/') {
        return path === '/' || path === '/index.html';
    }

    return path === href;
}

async function handleLogoutClick() {
    try {
        await logout();
    } catch (error) {
        toast(error.message, 'error');
    }
}

function renderFooter() {
    const footer = document.getElementById('site-footer');
    if (footer === null) {
        return;
    }

    const list = el('ul', { class: 'footer-links' });
    for (const link of FOOTER_LINKS) {
        list.append(el('li', {}, el('a', { href: link.href }, link.text)));
    }

    const year = new Date().getFullYear();
    const copyright = el('p', { class: 'footer-copy' }, '© ' + year + ' Notix · Course notes marketplace for students');

    footer.replaceChildren(el('div', { class: 'container footer-inner' },
        el('nav', { 'aria-label': 'Footer' }, list),
        copyright));
}

async function refreshCartBadge() {
    try {
        const cart = await api('/api/cart');
        updateCartBadge(cart.count);
    } catch (error) {
        updateCartBadge(0);
    }
}

export function updateCartBadge(count) {
    const badge = document.getElementById('cart-badge');
    if (badge === null) {
        return;
    }

    badge.textContent = String(count);
    badge.hidden = count === 0;
}

export function bounceCartBadge() {
    const badge = document.getElementById('cart-badge');
    if (badge === null || badge.hidden) {
        return;
    }

    function handleAnimationEnd() {
        badge.classList.remove('badge-bounce');
    }

    badge.addEventListener('animationend', handleAnimationEnd, { once: true });
    badge.classList.add('badge-bounce');
}

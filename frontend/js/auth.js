// Who is logged in, and page protection by role.

import { api, redirectToLogin } from './api.js';

let currentUserPromise = null;

export function getCurrentUser() {
    if (currentUserPromise === null) {
        currentUserPromise = loadCurrentUser();
    }

    return currentUserPromise;
}

async function loadCurrentUser() {
    try {
        return await api('/api/auth/me', { redirectOn401: false });
    } catch (error) {
        console.warn('Could not load the current user:', error.message);
        return null;
    }
}

export function setCurrentUser(user) {
    currentUserPromise = Promise.resolve(user);
}

export async function requireRole(roles) {
    const user = await getCurrentUser();

    if (user === null) {
        redirectToLogin();
        return null;
    }

    if (roles.length > 0 && !roles.includes(user.role)) {
        window.location.href = '/403.html';
        return null;
    }

    return user;
}

export async function logout() {
    await api('/api/auth/logout', { method: 'POST' });
    setCurrentUser(null);
    window.location.href = '/';
}

// Browser-side checks with the same rules as the server, so the user sees mistakes before sending.

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function isValidEmail(email) {
    return email.length <= 254 && EMAIL_PATTERN.test(email);
}

export function isValidPassword(password) {
    const hasLetter = /[A-Za-z]/.test(password);
    const hasDigit = /[0-9]/.test(password);
    return password.length >= 8 && password.length <= 100 && hasLetter && hasDigit;
}

export function isSafeReturnUrl(url) {
    return typeof url === 'string' && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\');
}

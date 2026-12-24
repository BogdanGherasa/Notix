// Reusable carousel: previous/next buttons, dots, arrow keys, touch swipe and optional autoplay.

import { el } from './ui.js';

const AUTOPLAY_DELAY_MS = 5000;
const SWIPE_DISTANCE_PX = 50;

export function createCarousel(container, slides, options) {
    const settings = options || {};
    let currentIndex = 0;
    let autoplayTimer = null;

    const track = el('div', { class: 'carousel-track' });
    for (let i = 0; i < slides.length; i++) {
        track.append(el('div', {
            class: 'carousel-slide',
            role: 'group',
            'aria-roledescription': 'slide',
            'aria-label': (i + 1) + ' of ' + slides.length
        }, slides[i]));
    }

    const carousel = el('div', {
        class: 'carousel',
        role: 'region',
        'aria-roledescription': 'carousel',
        'aria-label': settings.label || 'Image carousel',
        tabindex: '0'
    }, track);

    const dots = [];

    if (slides.length > 1) {
        const previousButton = el('button', { type: 'button', class: 'carousel-button carousel-prev', 'aria-label': 'Previous slide' }, '‹');
        const nextButton = el('button', { type: 'button', class: 'carousel-button carousel-next', 'aria-label': 'Next slide' }, '›');
        previousButton.addEventListener('click', showPrevious);
        nextButton.addEventListener('click', showNext);

        const dotList = el('div', { class: 'carousel-dots' });
        for (let i = 0; i < slides.length; i++) {
            const dot = el('button', { type: 'button', class: 'carousel-dot', 'aria-label': 'Go to slide ' + (i + 1) });
            dot.addEventListener('click', createDotHandler(i));
            dots.push(dot);
            dotList.append(dot);
        }

        carousel.append(previousButton, nextButton, dotList);
        carousel.addEventListener('keydown', handleKeyDown);
        addSwipeSupport();

        if (settings.autoplay && !prefersReducedMotion()) {
            startAutoplay();
            carousel.addEventListener('mouseenter', stopAutoplay);
            carousel.addEventListener('mouseleave', startAutoplay);
            carousel.addEventListener('focusin', stopAutoplay);
            carousel.addEventListener('focusout', startAutoplay);
        }
    }

    container.replaceChildren(carousel);
    goTo(0);

    function goTo(index) {
        if (index < 0) {
            index = slides.length - 1;
        }

        if (index >= slides.length) {
            index = 0;
        }

        currentIndex = index;
        track.style.transform = 'translateX(-' + (index * 100) + '%)';

        const slideElements = track.children;
        for (let i = 0; i < slideElements.length; i++) {
            const isCurrent = i === index;
            slideElements[i].setAttribute('aria-hidden', isCurrent ? 'false' : 'true');
            slideElements[i].inert = !isCurrent;
        }

        for (let i = 0; i < dots.length; i++) {
            dots[i].setAttribute('aria-current', i === index ? 'true' : 'false');
        }
    }

    function showPrevious() {
        goTo(currentIndex - 1);
    }

    function showNext() {
        goTo(currentIndex + 1);
    }

    function createDotHandler(index) {
        return function () {
            goTo(index);
        };
    }

    function handleKeyDown(event) {
        if (event.key === 'ArrowLeft') {
            event.preventDefault();
            showPrevious();
        } else if (event.key === 'ArrowRight') {
            event.preventDefault();
            showNext();
        }
    }

    function addSwipeSupport() {
        let startX = null;

        function handleTouchStart(event) {
            startX = event.touches[0].clientX;
        }

        function handleTouchEnd(event) {
            if (startX === null) {
                return;
            }

            const distance = event.changedTouches[0].clientX - startX;
            startX = null;

            if (distance > SWIPE_DISTANCE_PX) {
                showPrevious();
            } else if (distance < -SWIPE_DISTANCE_PX) {
                showNext();
            }
        }

        carousel.addEventListener('touchstart', handleTouchStart, { passive: true });
        carousel.addEventListener('touchend', handleTouchEnd);
    }

    function startAutoplay() {
        stopAutoplay();
        autoplayTimer = setInterval(showNext, AUTOPLAY_DELAY_MS);
    }

    function stopAutoplay() {
        if (autoplayTimer !== null) {
            clearInterval(autoplayTimer);
            autoplayTimer = null;
        }
    }

    return carousel;
}

function prefersReducedMotion() {
    return window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

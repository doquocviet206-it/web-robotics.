const projectCarousel = document.querySelector('.project-carousel');
const projectControls = projectCarousel?.querySelector('.project-controls');

if (projectControls) {
    const slides = projectCarousel.querySelectorAll('.project-slide');
    const position = projectControls.querySelector('.project-position');
    let current = 0;

    function move(direction) {
        const focusOnSlide = slides[current].contains(document.activeElement);
        slides[current].inert = true;
        current = (current + direction + slides.length) % slides.length;
        slides[current].inert = false;
        position.textContent = (current + 1) + ' / ' + slides.length;
        if (focusOnSlide) slides[current].focus({ preventScroll: true });
    }

    for (const button of projectControls.querySelectorAll('[data-step]')) {
        button.addEventListener('click', () => move(Number(button.dataset.step)));
    }
    projectCarousel.addEventListener('keydown', event => {
        if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
        event.preventDefault();
        move(event.key === 'ArrowLeft' ? -1 : 1);
    });
    projectControls.hidden = false;
}

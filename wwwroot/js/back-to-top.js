(() => {
    const button = document.querySelector('.back-to-top');
    const page = document.scrollingElement;

    function updateVisibility() {
        const maxScroll = page.scrollHeight - page.clientHeight;
        button.hidden = maxScroll <= 0 || page.scrollTop <= 0 || maxScroll - page.scrollTop > 2;
    }

    window.addEventListener('scroll', updateVisibility, { passive: true });
    window.addEventListener('resize', updateVisibility);
    new ResizeObserver(updateVisibility).observe(document.body);
    updateVisibility();

    button.addEventListener('click', () => {
        document.body.focus({ preventScroll: true });
        const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        window.scrollTo({ top: 0, behavior: reduceMotion ? 'instant' : 'smooth' });
    });
})();

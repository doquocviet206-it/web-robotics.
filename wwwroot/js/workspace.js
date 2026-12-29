(() => {
    const toggle = document.querySelector('.workspace-toggle');
    const nav = document.getElementById('workspace-nav');
    if (!toggle || !nav) return;

    const compact = matchMedia('(max-width: 1079px)');
    function showMenu(open) {
        nav.toggleAttribute('data-collapsed', compact.matches && !open);
        toggle.setAttribute('aria-expanded', String(open));
        const label = open ? 'Đóng menu' : 'Mở menu điều hướng';
        toggle.setAttribute('aria-label', window.robolabTranslate?.(label) ?? label);
        toggle.querySelector('i').className = open ? 'bi bi-x-lg' : 'bi bi-list';
    }

    toggle.hidden = false;
    showMenu(false);
    compact.addEventListener('change', () => showMenu(false));
    toggle.addEventListener('click', () => {
        const open = toggle.getAttribute('aria-expanded') !== 'true';
        showMenu(open);
        if (open) {
            window.scrollTo(0, 0);
            nav.querySelector('a')?.focus({ preventScroll: true });
        }
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && toggle.getAttribute('aria-expanded') === 'true') {
            showMenu(false);
            toggle.focus({ preventScroll: true });
        }
    });
})();

(() => {
    const bar = document.querySelector('[data-lab-sitebar]');
    const menu = document.querySelector('[data-lab-menu]');
    const opener = bar?.querySelector('[data-lab-menu-open]');
    if (!bar || !menu || !opener) return;

    if (typeof menu.showModal !== 'function') return;
    const preferences = bar.querySelector('.header-preferences');
    const account = bar.querySelector('.header-account-controls');
    const closeForm = menu.querySelector('.lab-menu-header form');
    if (preferences && account && closeForm) {
        const compact = matchMedia('(max-width: 540px)');
        const placePreferences = () => {
            if (compact.matches) closeForm.before(preferences);
            else account.prepend(preferences);
        };
        placePreferences();
        compact.addEventListener('change', placePreferences);
    }

    opener.hidden = false;
    opener.addEventListener('click', () => {
        if (menu.open) return;
        menu.showModal();
        opener.setAttribute('aria-expanded', 'true');
    });
    menu.addEventListener('close', () => {
        opener.setAttribute('aria-expanded', 'false');
        opener.focus({ preventScroll: true });
    });
    menu.addEventListener('click', event => {
        if (event.target.closest('a[href]')) menu.close();
    });
    const image = menu.querySelector('[data-menu-preview]');
    for (const link of menu.querySelectorAll('[data-menu-image]')) {
        const preview = () => {
            if (matchMedia('(min-width: 768px)').matches && image.getAttribute('src') !== link.dataset.menuImage)
                image.src = link.dataset.menuImage;
        };
        link.addEventListener('pointerenter', preview);
        link.addEventListener('focus', preview);
    }
})();

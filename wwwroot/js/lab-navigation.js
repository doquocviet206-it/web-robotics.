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
        openPreview();
        opener.setAttribute('aria-expanded', 'true');
    });
    menu.addEventListener('close', () => {
        clearTimeout(timer);
        opener.setAttribute('aria-expanded', 'false');
        opener.focus({ preventScroll: true });
    });
    menu.addEventListener('click', event => {
        if (event.target.closest('a[href]')) menu.close();
    });
    const desktop = matchMedia('(min-width: 768px)');
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const links = [...menu.querySelectorAll('[data-menu-image]')];
    const placeholder = menu.querySelector('[data-menu-preview]');
    const frame = document.createElement('button');
    frame.type = 'button';
    frame.className = 'lab-menu-visual';
    frame.dataset.menuPreview = '';
    placeholder.replaceWith(frame);

    // The first scene is the homepage itself. Use the public featured covers in display order.
    const featured = [...document.querySelectorAll('.lab-feature-link img')].map(img => img.src);
    const linkImage = link => link.dataset.menuImage === links[0].dataset.menuImage ? '' : link.dataset.menuImage;
    const scenes = ['', ...new Set(featured.length ? featured : links.map(linkImage).filter(Boolean))];
    const photos = new Map();
    let timer, current, index = 0, paused = false;

    function initializePreview() {
        const hero = document.querySelector('.lab-hero [data-hero-image]');
        const artwork = hero?.cloneNode(true) ?? placeholder.content?.firstElementChild ?? document.createElement('div');
        // Reuse the existing SVG definitions when the homepage is behind the menu.
        if (hero) artwork.querySelector('defs')?.remove();
        artwork.querySelector('canvas')?.remove();
        if (!artwork.hasChildNodes()) {
            // A cached page can still contain the previous image-only menu.
            artwork.className = 'lab-hero-image';
            const figure = document.createElement('div');
            figure.className = 'robot-figure';
            const portrait = new Image();
            portrait.src = '/images/robot-showcase.jpg';
            portrait.alt = '';
            figure.append(portrait);
            artwork.append(figure);
        }
        frame.append(artwork);
    }

    // The preview itself accepts click, Enter and Space without covering the artwork.
    frame.addEventListener('click', () => {
        paused = !paused;
        updatePlayback();
        schedule();
    });

    function updatePlayback() {
        frame.disabled = reduced.matches || scenes.length < 2;
        frame.classList.toggle('is-paused', paused);
        const label = paused ? 'Tiếp tục trình chiếu' : 'Tạm dừng trình chiếu';
        frame.setAttribute('aria-label', window.robolabTranslate?.(label) ?? label);
    }

    function photo(src) {
        if (!photos.has(src)) {
            const image = new Image();
            image.alt = '';
            image.className = 'lab-menu-scene';
            image.onload = () => { if (current === src) image.classList.add('is-current'); };
            image.src = src;
            frame.append(image);
            photos.set(src, image);
        }
        return photos.get(src);
    }

    function show(src) {
        current = src;
        const next = src && photo(src);
        photos.forEach(image => image.classList.toggle('is-current', image === next && image.naturalWidth > 0));
    }

    function schedule() {
        clearTimeout(timer);
        if (!menu.open || !desktop.matches || document.hidden || reduced.matches || paused || scenes.length < 2 ||
            menu.querySelector('[data-menu-image]:is(:hover, :focus)')) return;
        const next = (index + 1) % scenes.length;
        if (scenes[next]) photo(scenes[next]);
        timer = setTimeout(() => {
            index = next;
            show(scenes[index]);
            schedule();
        }, 3000);
    }

    function openPreview() {
        if (!menu.open || !desktop.matches) return;
        if (!frame.firstChild) initializePreview();
        index = 0;
        show(scenes[index]);
        updatePlayback();
        schedule();
    }

    for (const link of links) {
        const preview = () => {
            if (!desktop.matches) return;
            clearTimeout(timer);
            show(linkImage(link));
        };
        link.addEventListener('pointerenter', preview);
        link.addEventListener('focus', preview);
        link.addEventListener('pointerleave', schedule);
        link.addEventListener('blur', schedule);
    }
    desktop.addEventListener('change', () => desktop.matches ? openPreview() : clearTimeout(timer));
    reduced.addEventListener('change', () => {
        updatePlayback();
        schedule();
    });
    document.addEventListener('visibilitychange', schedule);
})();

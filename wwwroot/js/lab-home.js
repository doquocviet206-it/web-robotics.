(() => {
    const hero = document.querySelector('.lab-hero');
    if (!hero) return;
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const pointer = matchMedia('(hover: hover) and (pointer: fine)');

    function initializeSlides(group) {
        const slides = Array.from(group.querySelectorAll('[data-slide]'));
        if (slides.length < 2) return;
        const dots = Array.from(group.querySelectorAll('[data-slide-to]'));
        let current = 0;

        function show(index) {
            current = (index + slides.length) % slides.length;
            slides.forEach((slide, i) => {
                slide.hidden = i !== current;
                slide.classList.toggle('is-entering', i === current);
            });
            dots.forEach((button, i) => button.setAttribute('aria-pressed', String(i === current)));
        }

        group.querySelector('[data-slide-tools]').hidden = false;
        dots.forEach(button => button.addEventListener('click', () => show(Number(button.dataset.slideTo))));
        group.querySelectorAll('[data-slide-step]').forEach(button =>
            button.addEventListener('click', () => show(current + Number(button.dataset.slideStep))));
    }

    function initializeGallery() {
        const dialog = document.querySelector('[data-gallery-dialog]');
        if (!dialog?.showModal) return;
        const anchors = Array.from(document.querySelectorAll('[data-gallery-image]'));
        const image = dialog.querySelector('[data-gallery-current]');
        const caption = dialog.querySelector('[data-gallery-caption]');
        let current = 0;
        let origin;
        function show(index) {
            current = (index + anchors.length) % anchors.length;
            const selected = anchors[current];
            caption.textContent = window.robolabTranslate?.(selected.dataset.caption) ?? selected.dataset.caption;
            image.alt = caption.textContent;
            image.src = selected.href;
        }
        anchors.forEach((anchor, i) => anchor.addEventListener('click', event => {
            if (event.metaKey || event.ctrlKey || event.altKey || event.shiftKey) return;
            event.preventDefault();
            origin = anchor;
            show(i);
            dialog.showModal();
        }));
        dialog.querySelectorAll('[data-gallery-step]').forEach(button =>
            button.addEventListener('click', () => show(current + Number(button.dataset.galleryStep))));
        dialog.addEventListener('keydown', event => {
            if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
                event.preventDefault();
                show(current + (event.key === 'ArrowLeft' ? -1 : 1));
            }
        });
        dialog.addEventListener('close', () => origin?.focus({ preventScroll: true }));
    }

    function initializeCounters() {
        if (!('IntersectionObserver' in window) || reduced.matches) return;
        const stats = document.querySelector('[data-lab-counter-group]');
        const counter = new IntersectionObserver(entries => {
            if (!entries[0].isIntersecting) return;
            counter.disconnect();
            const values = [...stats.querySelectorAll('[data-lab-count]')];
            const start = performance.now();
            function frame(now) {
                const p = reduced.matches ? 1 : Math.min(1, (now - start) / 800);
                values.forEach(el => { el.textContent = String(Math.round(Number(el.dataset.labCount) * (1 - (1 - p) ** 3))); });
                if (p < 1) requestAnimationFrame(frame);
            }
            requestAnimationFrame(frame);
        }, { threshold: .25 });
        counter.observe(stats);
    }

    function initializeDepth() {
        const picture = hero.querySelector('[data-hero-image]');
        const preview = document.querySelector('[data-field-preview]');
        let pointerFrame;
        hero.addEventListener('pointermove', event => {
            if (!pointer.matches || reduced.matches || event.pointerType === 'touch') return;
            const bounds = hero.getBoundingClientRect();
            const x = (event.clientX - bounds.left) / bounds.width;
            const y = (event.clientY - bounds.top) / bounds.height;
            picture.style.setProperty('--glint-x', (68 + x * 10) + '%');
            picture.style.setProperty('--glint-y', (8 + y * 64) + '%');
        });
        for (const link of document.querySelectorAll('.lab-field-row[href][data-field-image]')) {
            link.addEventListener('pointermove', event => {
                if (!pointer.matches || reduced.matches) return;
                if (preview.getAttribute('src') !== link.dataset.fieldImage) preview.src = link.dataset.fieldImage;
                preview.hidden = false;
                const px = event.clientX, py = event.clientY;
                cancelAnimationFrame(pointerFrame);
                pointerFrame = requestAnimationFrame(() => {
                    preview.style.setProperty('--field-x', Math.max(8, Math.min(innerWidth - preview.offsetWidth - 12, px + 22)) + 'px');
                    preview.style.setProperty('--field-y', Math.max(8, Math.min(innerHeight - preview.offsetHeight - 12, py + 18)) + 'px');
                });
            });
            link.addEventListener('pointerleave', () => { preview.hidden = true; });
        }
    }

    if (typeof window.Lenis === 'function' && pointer.matches && !reduced.matches) {
        const lenis = new window.Lenis({ autoRaf: true, anchors: { offset: -88 }, syncTouch: false,
            prevent: node => node instanceof Element && !!node.closest('dialog, .modal, [data-lenis-prevent]') });
        function synchronize() {
            if (document.querySelector('dialog[open], .modal.show')) lenis.stop();
            else lenis.start();
        }
        document.querySelectorAll('dialog').forEach(dialog =>
            new MutationObserver(synchronize).observe(dialog, { attributes: true, attributeFilter: ['open'] }));
        document.addEventListener('shown.bs.modal', synchronize);
        document.addEventListener('hidden.bs.modal', synchronize);
    }

    document.querySelectorAll('[data-lab-slides]').forEach(initializeSlides);
    initializeCounters();
    initializeGallery();
    initializeDepth();
})();

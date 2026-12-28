(() => {
    const list = document.querySelector('[data-review-list]');
    const url = new URL(window.location.href);
    url.searchParams.set('fragment', 'true');

    const loading = document.querySelector('[data-review-loading]');
    const error = document.querySelector('[data-review-error]');
    let lastHtml;
    let refreshing = false;
    let pending = false;

    async function refresh() {
        pending = true;
        if (refreshing) return;

        refreshing = true;
        list.setAttribute('aria-busy', 'true');
        const timer = setTimeout(() => { loading.hidden = false; }, 350);
        try {
            while (pending) {
                pending = false;
                const response = await fetch(url, { redirect: 'manual' });
                if (!response.ok) {
                    error.hidden = false;
                    continue;
                }
                error.hidden = true;

                const html = await response.text();
                if (html === lastHtml) continue;
                const focusedLink = document.activeElement.closest('a');
                const focusedHref = list.contains(focusedLink) ? focusedLink.href : null;

                list.innerHTML = html;
                lastHtml = html;
                if (focusedHref) {
                    Array.from(list.querySelectorAll('a'))
                        .find(link => link.href === focusedHref)?.focus({ preventScroll: true });
                }
            }
        } catch {
            error.hidden = false;
        } finally {
            clearTimeout(timer);
            loading.hidden = true;
            list.removeAttribute('aria-busy');
            refreshing = false;
        }
    }

    const updates = new EventSource(list.dataset.reviewUpdates);
    updates.addEventListener('message', refresh);
})();

for (const form of document.querySelectorAll('[data-catalog-search]')) {
    const scope = form.closest('[data-catalog-scope]') ?? document;
    const results = document.getElementById(form.dataset.searchResults);
    const error = scope.querySelector('[data-search-error]');
    const loading = scope.querySelector('[data-search-loading]');
    let timer;
    let activeRequest;

    async function refresh(destination = null) {
        const pageUrl = destination ?? new URL(form.action);
        if (!destination) pageUrl.search = new URLSearchParams(new FormData(form)).toString();
        const resultsUrl = new URL(pageUrl);
        resultsUrl.searchParams.set('resultsOnly', 'true');

        const request = new AbortController();
        activeRequest = request;
        loading.hidden = false;
        results.setAttribute('aria-busy', 'true');

        try {
            const response = await fetch(resultsUrl, { signal: request.signal });
            if (!response.ok || response.redirected) throw new Error('Search request failed');
            const html = await response.text();
            if (request.signal.aborted) return;

            results.innerHTML = html;
            if (!form.hasAttribute('data-search-static-url')) history.replaceState(history.state, '', pageUrl);
            if (destination) results.focus();
        } catch {
            if (!request.signal.aborted) error.hidden = false;
        } finally {
            if (activeRequest === request) {
                activeRequest = undefined;
                loading.hidden = true;
                results.removeAttribute('aria-busy');
            }
        }
    }

    function scheduleRefresh(delay, destination = null) {
        clearTimeout(timer);
        const previousRequest = activeRequest;
        activeRequest = undefined;
        previousRequest?.abort();
        loading.hidden = false;
        results.setAttribute('aria-busy', 'true');
        error.hidden = true;
        if (delay) timer = setTimeout(() => refresh(destination), delay);
        else refresh(destination);
    }

    form.elements.search.addEventListener('input', event => {
        if (!event.isComposing) scheduleRefresh(300);
    });
    form.elements.search.addEventListener('compositionend', () => scheduleRefresh(300));
    form.addEventListener('change', event => {
        if (event.target.matches('select, input[type="date"]')) scheduleRefresh(0);
    });
    error?.querySelector('[data-search-retry]')?.addEventListener('click', () => scheduleRefresh(0));
    results.addEventListener('click', event => {
        if (form.hasAttribute('data-search-static-url') && event.target.closest('[data-clear-projects]') &&
            !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) {
            event.preventDefault();
            form.reset();
            form.elements.search.focus();
            scheduleRefresh(0);
            return;
        }
        const link = event.target.closest('.pagination a[href]');
        if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || event.button !== 0) return;
        event.preventDefault();
        scheduleRefresh(0, new URL(link.href));
    });
    form.querySelector('[data-catalog-reset]')?.addEventListener('click', event => {
        event.preventDefault();
        form.reset();
        scheduleRefresh(0);
    });
    form.addEventListener('submit', event => {
        event.preventDefault();
        scheduleRefresh(0);
    });
}

(() => {
    const form = document.querySelector('[data-catalog-search]');
    if (!form) return;
    const results = document.getElementById(form.dataset.searchResults);
    const error = document.querySelector('[data-search-error]');
    const loading = document.querySelector('[data-search-loading]');
    let timer;
    let activeRequest;

    async function refresh() {
        const pageUrl = new URL(form.action);
        pageUrl.search = new URLSearchParams(new FormData(form)).toString();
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
            history.replaceState(history.state, '', pageUrl);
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

    function scheduleRefresh(delay) {
        clearTimeout(timer);
        const previousRequest = activeRequest;
        activeRequest = undefined;
        previousRequest?.abort();
        loading.hidden = false;
        results.setAttribute('aria-busy', 'true');
        error.hidden = true;
        if (delay) timer = setTimeout(refresh, delay);
        else refresh();
    }

    form.elements.search.addEventListener('input', event => {
        if (!event.isComposing) scheduleRefresh(300);
    });
    form.elements.search.addEventListener('compositionend', () => scheduleRefresh(300));
    form.addEventListener('change', event => {
        if (event.target.matches('select, input[type="date"]')) scheduleRefresh(0);
    });
    form.addEventListener('submit', event => {
        event.preventDefault();
        scheduleRefresh(0);
    });
})();

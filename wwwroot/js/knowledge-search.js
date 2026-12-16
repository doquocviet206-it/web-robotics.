(() => {
    const form = document.getElementById('knowledge-search');
    const results = document.getElementById('knowledge-search-results');
    const error = document.getElementById('knowledge-search-error');
    let timer;
    let activeRequest;

    async function refresh() {
        const pageUrl = new URL(form.action);
        pageUrl.search = new URLSearchParams(new FormData(form)).toString();
        const resultsUrl = new URL(pageUrl);
        resultsUrl.searchParams.set('resultsOnly', 'true');

        const request = new AbortController();
        activeRequest = request;
        results.setAttribute('aria-busy', 'true');

        try {
            const response = await fetch(resultsUrl, { signal: request.signal });
            if (!response.ok) throw new Error('Search request failed');
            const html = await response.text();
            if (request.signal.aborted) return;

            results.innerHTML = html;
            history.replaceState(history.state, '', pageUrl);
        } catch {
            if (!request.signal.aborted) error.hidden = false;
        } finally {
            if (activeRequest === request) {
                activeRequest = undefined;
                results.removeAttribute('aria-busy');
            }
        }
    }

    function scheduleRefresh(delay) {
        clearTimeout(timer);
        activeRequest?.abort();
        error.hidden = true;
        if (delay) timer = setTimeout(refresh, delay);
        else refresh();
    }

    form.elements.search.addEventListener('input', event => {
        if (!event.isComposing) scheduleRefresh(250);
    });
    form.elements.search.addEventListener('compositionend', () => scheduleRefresh(250));
    form.elements.level.addEventListener('change', () => scheduleRefresh(0));
    form.addEventListener('submit', event => {
        event.preventDefault();
        scheduleRefresh(0);
    });
})();

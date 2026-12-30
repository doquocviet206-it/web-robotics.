(() => {
    const filters = document.querySelector('.project-filters');
    const results = document.querySelector('#project-results');
    const error = document.querySelector('[data-list-error]');
    const dialog = document.querySelector('#project-preview');
    const preview = dialog.querySelector('.project-preview-content');
    const translate = text => window.robolabTranslate?.(text) ?? text;
    const toggle = filters.querySelector('.filter-toggle');
    const create = document.querySelector('.project-header [href*="edit=0"]');
    const advanced = filters.querySelector('.project-advanced');
    const tabs = document.querySelector('.project-tabs');
    const status = filters.elements.namedItem('status');
    const sort = filters.elements.namedItem('sort');
    const trash = filters.elements.namedItem('trash');
    const exportOptions = document.querySelector('.project-export');
    const headingText = dialog.querySelector('#preview-heading');
    let listRequest, previewRequest, timer;

    function filterCount() {
        const count = [...filters.querySelectorAll('.project-advanced select')].filter(field => field.value).length;
        toggle.querySelector('[data-filter-count]').textContent = count ? '(' + count + ')' : '';
    }
    advanced.hidden = true;
    toggle.hidden = false;
    toggle.addEventListener('click', () => {
        advanced.hidden = !advanced.hidden;
        toggle.setAttribute('aria-expanded', String(!advanced.hidden));
    });

    filterCount();

    function selection() {
        const bulk = results.querySelector('#project-bulk');
        if (!bulk) return;
        const all = results.querySelector('[data-all-projects]');
        all.closest('label').hidden = false;
        const boxes = results.querySelectorAll('[form="project-bulk"]');
        const operation = bulk.elements.namedItem('operation');
        operation.onchange = () => {
            const messages = {
                trash: 'Chuyển các dự án đã chọn vào thùng rác?',
                restore: 'Khôi phục các dự án đã chọn?',
                show: 'Công khai ngay các dự án đã chọn và hủy lịch cũ?',
                hide: 'Ẩn các dự án đã chọn và hủy lịch cũ?'
            };
            bulk.querySelector('button').dataset.confirm = messages[operation.value] || 'Áp dụng thay đổi cho các dự án đã chọn?';
            for (const field of bulk.querySelectorAll('[data-for]')) {
                field.disabled = field.hidden = field.dataset.for !== operation.value;
            }
        };
        operation.onchange();
        const update = () => {
            const count = [...boxes].filter(box => box.checked).length;
            all.checked = count === boxes.length;
            all.indeterminate = count > 0 && count < boxes.length;
            bulk.querySelector('[data-selected]').textContent = count;
            const button = bulk.querySelector('button');
            button.disabled = bulk.hidden = count === 0;
        };
        boxes.forEach(box => {
            box.closest('label').hidden = false;
            box.onchange = update;
        });
        all.onchange = () => {
            boxes.forEach(box => box.checked = all.checked);
            update();
        };
        update();
    }
    window.addEventListener('pageshow', selection);
    selection();

    async function fragment(url, signal, selector) {
        const response = await fetch(url, { signal, cache: 'no-store' });
        if (!response.ok || response.redirected) throw new Error();
        const template = document.createElement('template');
        template.innerHTML = await response.text();
        if (!template.content.querySelector(selector)) throw new Error();
        return template.content;
    }
    function syncLinks(url) {
        for (const link of exportOptions.querySelectorAll('[data-report]')) link.search = url.search;
        if (trash) return;
        const link = new URL(url);
        if (create) {
            link.searchParams.set('edit', '0');
            create.href = link.href;
            link.searchParams.delete('edit');
        }
        link.searchParams.delete('page');
        for (const tab of tabs.querySelectorAll('[data-status-tab]')) {
            const value = tab.dataset.statusTab;
            if (value) link.searchParams.set('status', value);
            else link.searchParams.delete('status');
            tab.href = link.href;
            if (value === status.value) tab.setAttribute('aria-current', 'page');
            else tab.removeAttribute('aria-current');
        }
        const clear = new URL(filters.action);
        clear.searchParams.set('tab', 'projects');
        if (status.value) clear.searchParams.set('status', status.value);
        filters.querySelector('.clear-projects').href = clear.href;
    }

    async function refresh(pageUrl) {
        filterCount();
        clearTimeout(timer);
        listRequest?.abort();
        const { signal } = listRequest = new AbortController();
        const url = new URL(pageUrl || filters.action);
        if (!pageUrl) {
            url.search = '';
            for (const [name, value] of new FormData(filters)) {
                if (value.trim()) url.searchParams.set(name, value.trim());
            }
        }
        url.searchParams.set('fragment', 'true');
        error.hidden = true;
        results.setAttribute('aria-busy', 'true');
        try {
            const rows = await fragment(url, signal, '[data-project-page]');
            if (signal.aborted) return;
            results.replaceChildren(rows);
            selection();
            url.searchParams.delete('fragment');
            url.searchParams.set('page', results.querySelector('[data-project-page]').dataset.projectPage);
            history.replaceState(null, '', url);
            syncLinks(url);
        } catch {
            if (!signal.aborted) error.hidden = false;
        } finally {
            if (!signal.aborted) results.removeAttribute('aria-busy');
        }
    }
    filters.addEventListener('submit', event => {
        event.preventDefault();
        refresh();
    });
    filters.addEventListener('input', event => {
        if (event.target.name !== 'q' || event.isComposing) return;
        listRequest?.abort();
        clearTimeout(timer);
        timer = setTimeout(refresh, 220);
    });
    filters.addEventListener('change', event => {
        if (event.target.matches('select')) refresh();
    });
    tabs.addEventListener('click', event => {
        const tab = event.target.closest('[data-status-tab]');
        if (trash || !tab || event.ctrlKey || event.metaKey || event.shiftKey) return;
        event.preventDefault();
        status.value = tab.dataset.statusTab;
        refresh();
    });

    // Keep the action list on screen for rows near the bottom of the viewport.
    results.addEventListener('toggle', event => {
        const menu = event.target;
        if (!menu.matches('.project-options[open]')) return;
        const rect = menu.getBoundingClientRect();
        const space = window.innerHeight - rect.bottom;
        const above = rect.top - 84;
        const up = space < menu.querySelector('.project-menu').offsetHeight + 8 && above > space;
        menu.classList.toggle('opens-up', up);
        menu.style.setProperty('--menu-space', Math.max(108, (up ? above : space) - 12) + 'px');
    }, true);
    function closeOutside(event) {
        if (!exportOptions.contains(event.target)) exportOptions.open = false;
        const open = results.querySelector('.project-options[open]');
        if (open && !open.contains(event.target) && !event.target.closest('#confirm-action')) open.open = false;
    }
    document.addEventListener('click', closeOutside);
    document.addEventListener('focusin', closeOutside);
    exportOptions.addEventListener('keydown', event => {
        if (event.key === 'Escape') {
            exportOptions.open = false;
            exportOptions.querySelector('summary').focus();
        }
    });
    exportOptions.addEventListener('click', event => {
        if (event.target.closest('a')) exportOptions.open = false;
    });
    results.addEventListener('change', async event => {
        const form = event.target.closest('.quick-status');
        if (!form) return;
        const body = new FormData(form);
        const id = body.get('ids');
        event.target.disabled = true;
        try {
            const response = await fetch(form.action, {
                method: 'POST', body, headers: { 'X-Project-Inline': '1' }
            });
            if (response.status !== 204) throw new Error();
            if (!form.isConnected) return;
            await refresh(location.href);
            results.querySelector('.quick-status input[name="ids"][value="' + id + '"]')?.form.querySelector('select').focus({ preventScroll: true });
        } catch {
            event.target.disabled = false;
            form.reset();
            error.hidden = false;
        }
    });
    results.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        const menu = event.target.closest('.project-options[open]');
        if (menu) {
            menu.open = false;
            menu.querySelector('summary').focus();
        }
    });
    results.addEventListener('click', async event => {
        const heading = event.target.closest('[data-sort]');
        if (heading) {
            const key = heading.dataset.sort;
            const descending = ['updated', 'progress', 'views'].includes(key);
            const initial = descending ? '-' + key : key;
            sort.value = sort.value === initial ? (descending ? key : '-' + key) : initial;
            await refresh();
            results.querySelector('[data-sort="' + key + '"]')?.focus({ preventScroll: true });
            return;
        }
        const page = event.target.closest('.project-pages a[href]');
        if (page && !event.ctrlKey && !event.metaKey && !event.shiftKey) {
            event.preventDefault();
            await refresh(page.href);
            filters.scrollIntoView({ block: 'start' });
            return;
        }
        const tool = event.target.closest('[data-tools-url]');
        if (tool) {
            const menu = tool.closest('details');
            menu.open = false;
            menu.querySelector('summary').focus({ preventScroll: true });
            return showPanel(tool.dataset.toolsUrl, tool.textContent, '.project-tools');
        }
        if (event.target.closest('.project-check, .managed-actions, .quick-status')) return;
        const row = event.target.closest('.managed-projects tbody tr');
        const button = row?.querySelector('[data-preview-url]');
        if (!button) return;
        const selection = window.getSelection();
        if (event.detail && selection && !selection.isCollapsed && row.contains(selection.anchorNode)) return;
        button.focus({ preventScroll: true });
        await showPanel(button.dataset.previewUrl, translate('Xem nhanh'), '.project-peek');
    });
    async function showPanel(url, title, selector) {
        previewRequest?.abort();
        const { signal } = previewRequest = new AbortController();
        headingText.textContent = title;
        preview.textContent = translate('Đang tải…');
        if (!dialog.open) dialog.showModal();
        try {
            const content = await fragment(url, signal, selector);
            if (signal.aborted) return;
            content.querySelectorAll('a').forEach(link => {
                link.target = '_blank';
                link.rel = 'noopener noreferrer';
            });
            preview.replaceChildren(content);
            preview.scrollTop = 0;
        } catch {
            if (!signal.aborted) preview.textContent = translate('Không thể tải dự án. Hãy thử lại.');
        }
    }
    function addPerson() {
        const input = preview.querySelector('#team-add');
        const members = preview.querySelector('#team-members');
        if (!input?.value.trim()) return;
        const names = members.value.split(/\r?\n/).map(s => s.trim()).filter(Boolean);
        if (!names.includes(input.value.trim())) names.push(input.value.trim());
        members.value = names.join('\n');
        input.value = '';
    }
    preview.addEventListener('click', event => {
        const tool = event.target.closest('[data-tools-url]');
        if (tool) showPanel(tool.dataset.toolsUrl, headingText.textContent, '.project-tools');
        if (event.target.closest('[data-add-person]')) addPerson();
    });
    preview.addEventListener('keydown', event => {
        if (event.key === 'Enter' && event.target.id === 'team-add') {
            event.preventDefault();
            addPerson();
        }
    });
    preview.addEventListener('submit', addPerson);
    dialog.addEventListener('close', () => {
        // A queued close event can arrive after the next preview has opened.
        if (!dialog.open) previewRequest?.abort();
    });
})();

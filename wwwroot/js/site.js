(() => {
    document.addEventListener('DOMContentLoaded', () => {
        initSearchSuggestions();
        document.querySelectorAll('.project-comments').forEach(initDiscussion);
        initProjectCommentScroll();
        window.renderLabMath(document.querySelector('main'));
    });

    // Articles, project descriptions and chat replies can contain equations.
    // Share the renderer and its stylesheet across all replies on the page.
    let mathReady;
    window.renderLabMath = async node => {
        if (!node || !/\\(?:\(|\[|begin\{)|\$\$/.test(node.textContent)) return;
        const base = 'https://cdn.jsdelivr.net/npm/katex@0.16.8/dist/';
        function script(path) {
            return new Promise((resolve, reject) => {
                const tag = document.createElement('script');
                tag.src = base + path;
                tag.onload = resolve;
                tag.onerror = reject;
                document.head.append(tag);
            });
        }
        try {
            mathReady ??= (async () => {
                const css = document.createElement('link');
                css.rel = 'stylesheet';
                css.href = base + 'katex.min.css';
                document.head.append(css);
                await script('katex.min.js');
                await script('contrib/auto-render.min.js');
            })();
            await mathReady;
            if (node.isConnected) window.renderMathInElement?.(node, { throwOnError: false, trust: false });
        } catch {
            // Keep plain text readable if the CDN is unavailable.
        }
    };

    function initDiscussion(section) {
        const composer = section.querySelector('.project-comment-composer');
        if (!composer) return;

        // Follow the normal POST redirect in the background, keeping the page and
        // its scroll position intact. Native submission still works without JS.
        section.addEventListener('submit', async event => {
            const form = event.target;
            if (!form.matches('.project-comment-composer, .project-comment-reply-form')) return;
            event.preventDefault();
            if (section.hasAttribute('aria-busy')) return;
            const input = form.elements.content;
            const data = new FormData(form);
            const parent = data.get('parentCommentId');
            const button = form.querySelector('button[type="submit"]');
            section.setAttribute('aria-busy', 'true');
            button.disabled = true;
            const notify = (text, error) => {
                const target = parent ? form.closest('details') : section;
                let status = target.querySelector(':scope > .alert');
                if (!status) {
                    status = document.createElement('p');
                    form.after(status);
                }
                status.className = error ? 'alert alert-danger' : 'alert alert-success';
                status.setAttribute('role', error ? 'alert' : 'status');
                status.textContent = text;
            };
            try {
                const response = await fetch(form.action, {
                    method: 'POST', body: data, mode: 'same-origin', cache: 'no-store'
                });
                if (!response.ok) throw new Error();
                const template = document.createElement('template');
                template.innerHTML = await response.text();
                const updated = template.content.getElementById(section.id);
                const error = updated?.querySelector(':scope > .alert-danger');
                if (error) return notify(error.textContent, true);
                const success = updated?.querySelector(':scope > .alert-success');
                if (!success) throw new Error();

                if (parent) {
                    const selector = 'input[name="parentCommentId"][value="' + CSS.escape(parent) + '"]';
                    const replies = updated.querySelector(selector)?.closest('[data-comment-item]')
                        ?.querySelector('.project-replies');
                    if (!replies) throw new Error();
                    const thread = form.closest('.project-comment-main');
                    replies.open = true;
                    thread.querySelector('.project-replies')?.remove();
                    thread.append(replies);
                    window.renderLabMath(replies);
                } else {
                    const list = updated.querySelector('[data-comment-list]');
                    if (!list) throw new Error();
                    // Retain existing threads, including expanded replies and unsent drafts.
                    const oldList = section.querySelector('[data-comment-list]');
                    for (const field of oldList?.querySelectorAll('[name="parentCommentId"]') || []) {
                        const match = list.querySelector('[name="parentCommentId"][value="' + CSS.escape(field.value) + '"]');
                        if (match) match.closest('[data-comment-item]').replaceWith(field.closest('[data-comment-item]'));
                    }
                    section.querySelector('h4').textContent = updated.querySelector('h4').textContent;
                    section.querySelector(':scope > .text-secondary')?.remove();
                    section.querySelector('[data-comment-scroll-hint]')?.remove();
                    oldList?.remove();
                    const hint = updated.querySelector('[data-comment-scroll-hint]');
                    if (hint) section.append(hint);
                    section.append(list);
                    initProjectCommentScroll();
                    window.renderLabMath(list);
                }
                if (input.value === data.get('content')) input.value = '';
                notify(success.textContent, false);
            } catch {
                notify(document.documentElement.lang.startsWith('en')
                    ? 'Could not confirm your post. Check the discussion before retrying.'
                    : 'Chưa xác nhận được bài gửi. Hãy kiểm tra bình luận trước khi gửi lại.', true);
            } finally {
                section.removeAttribute('aria-busy');
                button.disabled = false;
            }
        });
    }

    function initProjectCommentScroll() {
        const list = document.querySelector('[data-comment-list]');
        if (!(list instanceof HTMLElement)) return;

        const comments = Array.from(list.querySelectorAll(':scope > [data-comment-item]'));
        const initialCount = Number.parseInt(list.dataset.initialCount || '6', 10);
        const batchSize = Number.parseInt(list.dataset.loadCount || '6', 10);
        if (comments.length <= initialCount || initialCount < 1 || batchSize < 1) return;

        const hint = document.querySelector('[data-comment-scroll-hint]');
        let visibleCount = Math.min(initialCount, comments.length);
        comments.forEach((comment, index) => {
            comment.hidden = index >= visibleCount;
        });

        const getScrollMessage = (vietnamese, english) => {
            try {
                return localStorage.getItem('robolab-lang') === 'en' ? english : vietnamese;
            } catch {
                return vietnamese;
            }
        };

        const revealMore = () => {
            const nextVisibleCount = Math.min(visibleCount + batchSize, comments.length);
            comments.slice(visibleCount, nextVisibleCount).forEach(comment => {
                comment.hidden = false;
            });
            visibleCount = nextVisibleCount;
            if (hint) {
                hint.textContent = visibleCount < comments.length
                    ? getScrollMessage('Cuộn tiếp để xem thêm bình luận.', 'Keep scrolling to see more comments.')
                    : getScrollMessage('Đã hiển thị tất cả bình luận.', 'All comments are now displayed.');
            }
        };

        const isNearBottom = () =>
            list.scrollHeight <= list.clientHeight + 1 ||
            list.scrollTop + list.clientHeight >= list.scrollHeight - 80;

        list.addEventListener('scroll', () => {
            if (isNearBottom() && visibleCount < comments.length) revealMore();
        }, { passive: true });

        list.addEventListener('wheel', event => {
            if (event.deltaY > 0 && isNearBottom() && visibleCount < comments.length) revealMore();
        }, { passive: true });

        list.addEventListener('keydown', event => {
            if (['ArrowDown', 'PageDown', 'End', ' '].includes(event.key) &&
                isNearBottom() && visibleCount < comments.length) {
                revealMore();
            }
        });
    }

    function initSearchSuggestions() {
        const inputs = document.querySelectorAll('input[data-search-suggest="true"]');
        if (!inputs.length) return;

        inputs.forEach((input, index) => {
            const wrapper = input.closest('.search-suggest-wrapper') || input.parentElement;
            const form = input.form;
            if (!wrapper || !form) return;

            const menu = document.createElement('div');
            menu.className = 'search-suggest-menu';
            menu.id = 'search-options-' + index;
            menu.setAttribute('role', 'listbox');
            menu.setAttribute('aria-label', input.getAttribute('aria-label') || 'Tìm kiếm');
            input.setAttribute('role', 'combobox');
            input.setAttribute('aria-autocomplete', 'list');
            input.setAttribute('aria-controls', menu.id);
            input.setAttribute('aria-expanded', 'false');
            wrapper.appendChild(menu);

            let debounceTimer = null;
            let activeIndex = -1;
            let lastRequestId = 0;
            let request;

            const closeMenu = () => {
                clearTimeout(debounceTimer);
                lastRequestId++;
                request?.abort();
                menu.classList.remove('show');
                input.setAttribute('aria-expanded', 'false');
                input.removeAttribute('aria-activedescendant');
                activeIndex = -1;
            };

            const escapeText = (value) => {
                const div = document.createElement('div');
                div.textContent = value ?? '';
                return div.innerHTML;
            };

            const renderMenu = (items, query) => {
                menu.innerHTML = '';
                activeIndex = -1;

                if (!items.length && !query) {
                    closeMenu();
                    return;
                }

                const header = document.createElement('div');
                header.className = 'search-suggest-header';
                header.textContent = query ? 'Gợi ý phù hợp' : (input.dataset.searchSuggestLabel || 'Tìm kiếm phổ biến');
                menu.appendChild(header);

                if (items.length === 0) {
                    const empty = document.createElement('div');
                    empty.className = 'px-3 py-2 text-secondary fs-xs';
                    empty.textContent = 'Không có gợi ý nhanh phù hợp.';
                    menu.appendChild(empty);
                } else {
                    items.forEach((item) => {
                        const link = document.createElement('a');
                        link.className = 'search-suggest-item';
                        link.href = item.url;
                        link.setAttribute('role', 'option');
                        link.innerHTML = `
                            <span class="search-suggest-title">
                                <i class="bi ${escapeText(item.icon || 'bi-search')} text-cyan"></i>
                                <span>${escapeText(item.title)}</span>
                            </span>
                            <span class="search-suggest-badge">${escapeText(item.category)}</span>
                        `;
                        menu.appendChild(link);
                    });
                }

                if (query) {
                    const footer = document.createElement('a');
                    footer.className = 'search-suggest-footer';
                    const resultsUrl = new URL(form.action);
                    const filters = new URLSearchParams(new FormData(form));
                    filters.set(input.name, query);
                    resultsUrl.search = filters;
                    footer.href = resultsUrl.href;
                    footer.setAttribute('role', 'option');
                    footer.innerHTML = `<i class="bi bi-search"></i><span>Tìm tất cả kết quả cho "${escapeText(query)}"</span>`;
                    menu.appendChild(footer);
                }

                menu.querySelectorAll('[role="option"]').forEach((option, i) => {
                    option.id = menu.id + '-' + i;
                    option.setAttribute('aria-selected', 'false');
                    option.tabIndex = -1;
                });
                menu.classList.add('show');
                menu.scrollTop = 0;
                input.setAttribute('aria-expanded', 'true');
            };

            const fetchSuggestions = async () => {
                const query = input.value.trim();
                const requestId = ++lastRequestId;
                request?.abort();
                request = new AbortController();
                const url = new URL(input.dataset.searchSuggestUrl || '/Search/Suggest', document.baseURI);
                const filters = new URLSearchParams(new FormData(form));
                filters.delete(input.name);
                filters.set('q', query);
                url.search = filters;
                try {
                    const res = await fetch(url, { signal: request.signal });
                    if (!res.ok) throw new Error('Search suggestions unavailable');
                    const items = await res.json();
                    if (requestId !== lastRequestId) return;
                    renderMenu(Array.isArray(items) ? items : [], query);
                } catch {
                    if (requestId === lastRequestId) renderMenu([], query);
                }
            };

            input.addEventListener('focus', () => {
                fetchSuggestions();
            });

            input.addEventListener('input', (event) => {
                closeMenu();
                if (event.isComposing) return;
                debounceTimer = setTimeout(fetchSuggestions, 180);
            });
            input.addEventListener('compositionend', () => {
                closeMenu();
                debounceTimer = setTimeout(fetchSuggestions, 180);
            });

            input.addEventListener('keydown', (e) => {
                if (e.isComposing) return;
                if (e.key === 'Escape') {
                    if (menu.classList.contains('show')) e.preventDefault();
                    closeMenu();
                    return;
                }
                if (e.key === 'Tab') return closeMenu();
                if (e.key === 'ArrowDown' && !menu.classList.contains('show')) {
                    e.preventDefault();
                    clearTimeout(debounceTimer);
                    fetchSuggestions();
                    return;
                }
                if (!menu.classList.contains('show')) return;
                const options = menu.querySelectorAll('[role="option"]');
                if (!options.length) return;

                if (e.key === 'ArrowDown') {
                    e.preventDefault();
                    activeIndex = (activeIndex + 1) % options.length;
                } else if (e.key === 'ArrowUp') {
                    e.preventDefault();
                    activeIndex = activeIndex <= 0 ? options.length - 1 : activeIndex - 1;
                } else if (e.key === 'Enter' && activeIndex >= 0) {
                    e.preventDefault();
                    options[activeIndex].click();
                    return;
                } else {
                    return;
                }

                options.forEach((opt, idx) => {
                    opt.classList.toggle('active', idx === activeIndex);
                    opt.setAttribute('aria-selected', String(idx === activeIndex));
                });
                input.setAttribute('aria-activedescendant', options[activeIndex].id);
                options[activeIndex].scrollIntoView({ block: 'nearest' });
            });

            wrapper.addEventListener('focusout', (e) => {
                if (e.relatedTarget && !wrapper.contains(e.relatedTarget)) closeMenu();
            });

            document.addEventListener('click', (e) => {
                if (!wrapper.contains(e.target)) {
                    closeMenu();
                }
            });
        });
    }
})();

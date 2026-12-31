(() => {
    const modal = document.getElementById('aiAssistantModal');
    const panel = document.getElementById('chatMessagesContainer');
    const welcome = document.getElementById('chatWelcome');
    const log = document.getElementById('chatLog');
    const form = document.getElementById('chatForm');
    const input = document.getElementById('chatInput');
    const send = document.getElementById('chatSendBtn');
    const stop = document.getElementById('chatStop');
    const reset = document.getElementById('chatReset');
    let history = [];
    let pendingQuestion = null;
    let active = null;

    function element(tag, className, text = '') {
        const node = document.createElement(tag);
        node.className = className;
        node.textContent = text;
        return node;
    }

    function updateComposer() {
        send.disabled = !!active || !input.value.trim();
        send.hidden = !!active;
        stop.hidden = !active;
        reset.disabled = !welcome.hidden;
        log.setAttribute('aria-busy', String(!!active));
        input.style.height = 'auto';
        if (input.value) input.style.height = input.scrollHeight + 'px';
    }

    function updateReply(render, anchor) {
        const follow = panel.scrollHeight - panel.scrollTop - panel.clientHeight < 50;
        render();
        // Keep the start of a long instant answer visible. Follow the end of a live stream.
        if (follow) panel.scrollTop = anchor ? anchor.offsetTop - 8 : panel.scrollHeight;
    }

    // Only turn simple emphasis and code into elements. Links come from the vetted sources.
    function renderText(node, text) {
        const value = text.replace(/^[-*] /gm, '• ');
        let start = 0;
        node.replaceChildren();
        for (const match of value.matchAll(/\*\*([^*\n]+)\*\*|`([^`\n]+)`/g)) {
            node.append(value.slice(start, match.index), element(match[1] ? 'strong' : 'code', '', match[1] || match[2]));
            start = match.index + match[0].length;
        }
        node.append(value.slice(start));
        window.renderLabMath?.(node);
    }

    function addSources(bubble, data) {
        const labels = {
            '/Projects': 'Dự án', '/Knowledge': 'Kiến thức', '/Docs': 'Tài liệu phòng Lab',
            '/Research': 'Nghiên cứu', '/Search': 'Tìm kiếm'
        };
        const sources = data.sources?.length
            ? data.sources
            : (data.relatedLinks ?? []).map(url => ({ url, title: labels[url] || url }));
        const links = element('div', data.mode === 'browse' ? 'chat-sources chat-browse' : 'chat-sources');
        const linked = new Set();
        // A local list already names each project. Link those names directly
        // so readers on small screens can open a source without a second list.
        const headings = data.mode === 'browse' ? [...bubble.querySelectorAll('.chat-text strong')] : [];
        for (const { url, title } of sources) {
            if (typeof url !== 'string' || !url.startsWith('/') || url.startsWith('//') || linked.has(url)) continue;
            const link = element('a', '', title || labels[url] || url);
            link.href = url;
            if (link.origin !== location.origin) continue;
            linked.add(url);
            link.target = '_blank';
            link.rel = 'noopener noreferrer';
            const heading = headings.find(item => item.textContent === title && !item.querySelector('a'));
            if (heading && url.startsWith('/Projects/Detail/')) heading.replaceChildren(link);
            else links.append(link);
        }
        if (links.childElementCount) {
            if (data.mode !== 'browse') links.prepend(element('strong', '', 'Nguồn tham khảo'));
            bubble.append(links);
        }
    }

    function addSuggestions(answer, questions) {
        if (!questions?.length) return;
        const options = element('div', 'chat-options');
        for (const text of questions) {
            const button = element('button', 'quick-chip', text);
            button.type = 'button';
            button.addEventListener('click', () => ask(text, button.textContent));
            options.append(button);
        }
        answer.append(options);
    }

    async function receive(response, onText) {
        if (!response.headers.get('content-type')?.includes('text/event-stream')) return response.json();

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let pending = '';
        try {
            // A read can contain part of a UTF-8 character, part of an event, or multiple events.
            while (true) {
                const { value, done } = await reader.read();
                if (done) throw new Error('Incomplete chat stream');
                pending += decoder.decode(value, { stream: true });
                const events = pending.split(/\r?\n\r?\n/);
                pending = events.pop();
                for (const event of events) {
                    const json = event.split(/\r?\n/).filter(line => line.startsWith('data:'))
                        .map(line => line.slice(5)).join('\n');
                    if (!json) continue;
                    const data = JSON.parse(json);
                    if (data.type === 'done') return data;
                    if (data.type === 'delta' && data.text) onText(data.text);
                }
            }
        } finally {
            reader.releaseLock();
        }
    }

    function clip(text) {
        // Avoid ending a truncated history entry halfway through a surrogate pair.
        return text.trim().slice(0, input.maxLength).replace(/[\uD800-\uDBFF]$/, '');
    }

    async function ask(question, displayText = question) {
        const message = clip(question);
        if (!message || active) return;

        const controller = new AbortController();
        active = controller;
        welcome.hidden = true;
        log.querySelector('.chat-options')?.remove();
        const user = element('div', 'chat-message user');
        const questionText = element('div', 'ai-chat-bubble ai-chat-user', clip(displayText));
        questionText.translate = false;
        user.append(element('span', 'visually-hidden', 'Bạn'), questionText);
        const answer = element('div', 'chat-message bot');
        const label = element('div', 'chat-label', 'RoboLab AI');
        const bubble = element('div', 'ai-chat-bubble');
        const content = element('div', 'chat-text');
        content.translate = false;
        bubble.append(element('span', 'chat-loading', 'Đang tra cứu…'));
        answer.append(label, bubble);
        input.value = '';
        updateComposer();
        input.focus({ preventScroll: true });
        log.append(user, answer);
        panel.scrollTop = panel.scrollHeight;

        let errorMessage = 'Không thể nhận câu trả lời. Hãy kiểm tra kết nối và thử lại.';
        const timeout = setTimeout(() => controller.abort('timeout'), 100000);
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', Accept: 'text/event-stream' },
                body: JSON.stringify({ message, history, pendingQuestion, language: document.documentElement.lang === 'en' ? 'en' : 'vi' }),
                signal: controller.signal
            });
            if (response.status === 429) errorMessage = 'Bạn gửi câu hỏi quá nhanh. Hãy đợi một lát rồi thử lại.';
            if (!response.ok) throw new Error('Chat request failed');

            const data = await receive(response, text => updateReply(() => {
                if (!content.parentNode) bubble.replaceChildren(content);
                content.append(text);
            }));
            if (active !== controller) return;
            if (!data.reply?.trim()) throw new Error('Empty reply');

            updateReply(() => {
                if (data.mode === 'gemini') label.textContent = 'RoboLab AI · Gemini';
                else if (data.mode === 'local' || data.mode === 'browse') label.textContent = 'RoboLab · Tra cứu trực tiếp';
                renderText(content, data.reply);
                bubble.replaceChildren(content);
                addSources(bubble, data);
                addSuggestions(answer, data.suggestions);
            }, data.mode === 'gemini' && content.parentNode ? null : answer);
            pendingQuestion = data.mode === 'clarify' && data.suggestions?.length ? message : null;
            if (['fixed', 'out_of_scope', 'clarify'].includes(data.mode)) return;
            // Keep displayed order for "the second one", without keeping private
            // links, role-specific replies or contact details in the next prompt.
            const references = [...new Set((data.sources ?? []).map(source => source.url)
                .filter(url => typeof url === 'string' && url.length <= 320 &&
                    /^\/(?:Projects\/Detail\/|Knowledge\/Detail\/|Docs#doc-|Research#paper-|tap-chi\/\d+)/.test(url)))].slice(0, 4);
            const text = data.mode === 'browse' ? 'Đã hiển thị hướng dẫn hoặc danh sách.' : clip(data.reply);
            history.push({ role: 'user', text: message }, { role: 'model', text, references });
            history = history.slice(-8);
        } catch {
            if (active !== controller) return;
            if (controller.signal.aborted) {
                errorMessage = controller.signal.reason === 'timeout' ? 'Hết thời gian chờ phản hồi.' : 'Đã dừng trả lời.';
            }
            updateReply(() => {
                const retry = element('button', 'chat-retry', 'Thử lại');
                retry.type = 'button';
                retry.addEventListener('click', () => {
                    if (active) return;
                    user.remove();
                    answer.remove();
                    ask(message, displayText);
                });
                bubble.replaceChildren(element('span', '', errorMessage), retry);
            });
        } finally {
            clearTimeout(timeout);
            if (active === controller) {
                active = null;
                updateComposer();
            }
        }
    }

    reset.addEventListener('click', () => {
        const question = 'Xóa cuộc trò chuyện và bản nháp để bắt đầu lại?';
        if (!window.confirm(window.robolabTranslate?.(question) ?? question)) return;
        active?.abort();
        active = null;
        history = [];
        pendingQuestion = null;
        log.replaceChildren();
        input.value = '';
        welcome.hidden = false;
        updateComposer();
        panel.scrollTop = 0;
        input.focus();
    });
    stop.addEventListener('click', () => {
        active?.abort();
        input.focus();
    });
    input.addEventListener('input', updateComposer);
    input.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
            event.preventDefault();
            ask(input.value);
        }
    });
    form.addEventListener('submit', event => {
        event.preventDefault();
        ask(input.value);
    });

    modal.addEventListener('shown.bs.modal', () => {
        input.focus({ preventScroll: true });
        updateComposer();
    });
    welcome.querySelectorAll('button').forEach(button => {
        button.addEventListener('click', () => ask(button.textContent.trim()));
    });
    window.askPresetQuestion = text => {
        bootstrap.Modal.getOrCreateInstance(modal).show();
        ask(text);
    };
    document.querySelectorAll('button[data-chat-question]').forEach(button => {
        button.addEventListener('click', () => {
            modal.addEventListener('hidden.bs.modal', () => button.focus(), { once: true });
            const english = document.documentElement.lang === 'en' && button.dataset.chatQuestionEn;
            window.askPresetQuestion(english || button.dataset.chatQuestion);
        });
    });
})();

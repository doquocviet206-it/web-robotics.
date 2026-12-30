// Keep the Markdown field readable. Only the preview request and submitted form
// receive the position markers understood by MarkdownContentHelper.
window.createLayoutStudio = function (form, field, parse, serialize, showPreview) {
    const dialog = document.querySelector('[data-studio]');
    const open = document.querySelector('[data-layout-open]');
    if (!dialog || !open) return;
    const find = selector => dialog.querySelector(selector);
    const canvas = find('.studio-canvas');
    const viewport = find('.studio-viewport');
    const sheet = find('.studio-sheet');
    const feedback = find('[data-feedback]');
    const zoom = find('[data-zoom]');
    const font = find('[data-size]');
    const images = find('[data-images]');
    const buttons = Object.fromEntries([...dialog.querySelectorAll('[data-action]')].map(b => [b.dataset.action, b]));
    const aligns = ['left', 'center', 'right'];
    const clamp = (v, min, max) => Math.max(min, Math.min(max, Math.round(v)));
    const defaults = () => ({ x: 0, y: 0, w: 800, size: 20, align: 0, bold: 0 });
    const marker = /^<!--rl1:(\d{1,3}),(\d{1,6}),(\d{1,3}),(\d{2}),([012]),([01])-->\n/gm;
    const t = window.robolabTranslate ?? (s => s);
    const undo = [], redo = [];
    let blocks = [], selected = -1, drag, upload, grid = true;
    let saved = [], plain = field.value;

    function decode(text) {
        const matches = [...text.matchAll(marker)];
        if (!matches.length || matches[0].index !== 0) return [];
        return matches.map((match, i) => {
            const raw = text.slice(match.index + match[0].length, matches[i + 1]?.index ?? text.length).replace(/\n$/, '');
            const parsed = parse(raw);
            const block = parsed.length === 1 && parsed[0].type === 'image' ? parsed[0] : { type: 'text', value: raw };
            const [, x, y, w, size, align, bold] = match.map(Number);
            const width = clamp(w, 96, 800);
            return { ...block, x: clamp(x, 0, 800 - width), y: clamp(y, 0, 100000),
                w: width, size: clamp(size, 12, 64), align, bold };
        });
    }

    saved = decode(field.value);
    if (saved.length) plain = field.value = serialize(saved);

    function read() {
        if (saved.length && field.value === plain) return structuredClone(saved);
        // Direct edits keep the existing slots. Additional paragraphs follow the last row.
        let bottom = 0;
        return parse(field.value).map((block, i) => {
            if (block.type === 'text') block.value = block.value.replace(/^\n+|\n+$/g, '');
            const slot = saved[i];
            const box = slot ? { x: slot.x, y: slot.y, w: slot.w, size: slot.size, align: slot.align, bold: slot.bold }
                : { ...defaults(), y: Math.min(100000, bottom), align: block.type === 'image' ? 1 : 0 };
            bottom = Math.max(bottom, box.y + (block.type === 'image' ? 560 : 48 + Math.ceil(block.value.length / 65) * 32));
            return { ...block, ...box };
        });
    }

    function value() {
        if (!saved.length) return field.value;
        const current = field.value === plain ? saved : read();
        return current.map(b => '<!--rl1:' + [b.x, b.y, b.w, b.size, b.align, b.bold].join(',') +
            '-->\n' + serialize([b])).join('\n');
    }
    form.addEventListener('formdata', event => {
        if (saved.length) event.formData.set(field.name, value());
    });

    function fit() {
        const room = viewport.clientWidth - 2 * parseFloat(getComputedStyle(viewport).paddingLeft);
        const scale = zoom.value === '0' ? Math.min(1, room / 880) : Number(zoom.value) / 100;
        sheet.style.width = 880 * scale + 'px';
        sheet.style.setProperty('--edge', 40 * scale + 'px');
        sheet.style.setProperty('--sheet-height', 1164 * scale + 'px');
        sheet.style.setProperty('--grid-step', 16 * scale + 'px');
    }
    new ResizeObserver(() => { if (dialog.open) fit(); }).observe(viewport);
    zoom.addEventListener('change', fit);
    const scale = () => canvas.getBoundingClientRect().width / 800;
    const height = i => Math.ceil(canvas.children[i].getBoundingClientRect().height / scale());
    function paint(i) {
        const b = blocks[i], el = canvas.children[i];
        el.style.setProperty('--lx', b.x);
        el.style.setProperty('--ly', b.y);
        el.style.setProperty('--lw', b.w);
        el.style.setProperty('--ls', b.size);
        el.style.textAlign = aligns[b.align];
        el.style.fontWeight = b.bold ? 700 : 400;
    }
    function select(index) {
        if (selected !== index) canvas.children[selected]?.classList.remove('selected');
        selected = index;
        canvas.children[index]?.classList.add('selected');
        const block = blocks[index];
        font.disabled = !block;
        font.value = block?.size ?? 20;
        for (const name of ['delete', 'copy', 'front', 'back', 'bold', ...aligns]) buttons[name].disabled = !block;
        buttons.front.disabled = !block || index === blocks.length - 1;
        buttons.back.disabled = !block || index === 0;
        buttons.bold.setAttribute('aria-pressed', !!block?.bold);
        aligns.forEach((name, i) => buttons[name].setAttribute('aria-pressed', block?.align === i));
        buttons.undo.disabled = !undo.length;
        buttons.redo.disabled = !redo.length;
        buttons.flow.disabled = buttons.columns.disabled = !blocks.length;
        if (!upload) feedback.textContent = block
            ? 'X ' + block.x + ' · Y ' + block.y + ' · ' + t('Rộng') + ' ' + block.w + ' · ' + t('Nhấp đúp để sửa')
            : 'Kéo ô để di chuyển. Kéo góc dưới bên phải để đổi kích thước.';
    }

    function snapshot() { return { blocks: structuredClone(blocks), selected }; }
    function record(state = snapshot()) {
        undo.push(state);
        if (undo.length > 60) undo.shift();
        redo.length = 0;
    }
    function restore(from, to) {
        if (!from.length) return;
        to.push(snapshot());
        ({ blocks, selected } = from.pop());
        draw();
    }
    function edit(i) {
        const el = canvas.children[i];
        const target = el.querySelector('[data-edit]');
        if (target.isContentEditable) return;
        const key = target.dataset.edit;
        const before = snapshot();
        target.hidden = false;
        target.contentEditable = 'plaintext-only';
        target.focus();
        window.getSelection().selectAllChildren(target);
        target.onblur = () => {
            let next = target.innerText.replace(/\r/g, '').trimEnd();
            if (key === 'alt') next = next.replace(/\n/g, ' ');
            target.removeAttribute('contenteditable');
            target.textContent = next;
            target.hidden = key === 'alt' && !next;
            if (next !== blocks[i][key]) {
                record(before);
                blocks[i][key] = next;
                select(i);
            }
        };
    }
    function draw() {
        canvas.replaceChildren();
        blocks.forEach((block, i) => {
            const el = document.createElement('div');
            el.className = 'layout-object';
            el.tabIndex = 0;
            el.setAttribute('aria-label', t(block.type === 'image' ? 'Ảnh' : 'Văn bản') + ' ' + (i + 1));
            const isImage = block.type === 'image';
            const text = document.createElement(isImage ? 'figcaption' : 'div');
            text.dataset.edit = isImage ? 'alt' : 'value';
            text.dataset.placeholder = isImage ? 'Chú thích ảnh' : 'Nhập văn bản';
            text.textContent = block[text.dataset.edit];
            if (isImage) {
                const figure = document.createElement('figure');
                const img = document.createElement('img');
                if (/^(?:https?:\/\/|\/(?!\/))[^\s\\]+$/i.test(block.url)) img.src = block.url;
                img.alt = block.alt || 'Ảnh minh họa';
                img.draggable = false;
                text.hidden = !block.alt;
                figure.append(img, text);
                el.append(figure);
                if (block.content) {
                    const note = document.createElement('p');
                    note.textContent = block.content;
                    el.append(note);
                }
            } else el.append(text);
            for (const corner of ['nw', 'ne', 'sw', 'se']) {
                const handle = document.createElement('span');
                handle.className = 'studio-handle';
                handle.dataset.corner = corner;
                handle.title = t('Kéo để đổi kích thước');
                el.append(handle);
            }
            el.onfocus = () => select(i);
            el.ondblclick = event => { if (!event.target.dataset.corner) edit(i); };
            el.onpointerdown = event => start(event, i, event.target.dataset.corner);
            canvas.append(el);
            paint(i);
        });
        select(selected);
    }

    function flow(columns = 1) {
        blocks.forEach((b, i) => {
            b.x = (i % columns) * 416;
            b.w = columns === 1 ? 800 : 384;
            paint(i);
        });
        const heights = blocks.map((_, i) => height(i));
        let y = 0;
        blocks.forEach((b, i) => {
            if (i && i % columns === 0)
                y = Math.min(100000, y + Math.max(...heights.slice(i - columns, i)) + 24);
            b.y = y;
            paint(i);
        });
        select(selected);
    }
    function start(event, i, resize) {
        if (!event.isPrimary || event.button !== 0 || event.target.isContentEditable || drag) return;
        const el = canvas.children[i];
        el.focus({ preventScroll: true });
        select(i);
        const rect = canvas.getBoundingClientRect();
        drag = { before: snapshot(), resize, h: height(i), id: event.pointerId, x: event.clientX - rect.left, y: event.clientY - rect.top };
        el.setPointerCapture(event.pointerId);
    }
    canvas.addEventListener('pointermove', event => {
        if (!drag || drag.id !== event.pointerId) return;
        const rect = canvas.getBoundingClientRect();
        const dx = (event.clientX - rect.left - drag.x) / scale();
        const dy = (event.clientY - rect.top - drag.y) / scale();
        if (!drag.moved && Math.hypot(dx, dy) < 3) return;
        drag.moved = true;
        const original = drag.before.blocks[selected], b = blocks[selected];
        const snap = n => grid && !event.altKey ? Math.round(n / 8) * 8 : Math.round(n);
        if (drag.resize) {
            if (drag.resize.endsWith('w')) {
                const right = original.x + original.w;
                b.x = clamp(snap(original.x + dx), 0, right - 96);
                b.w = right - b.x;
            } else b.w = clamp(snap(original.w + dx), 96, 800 - b.x);
            if (drag.resize.startsWith('n')) {
                paint(selected);
                b.y = clamp(original.y + drag.h - height(selected), 0, 100000);
            }
        } else {
            b.x = clamp(snap(original.x + dx), 0, 800 - b.w);
            b.y = clamp(snap(original.y + dy), 0, 100000);
        }
        paint(selected);
        select(selected);
        const view = viewport.getBoundingClientRect();
        if (event.clientY > view.bottom - 32) viewport.scrollTop += 14;
        if (event.clientY < view.top + 32) viewport.scrollTop -= 14;
    });
    function finish(event) {
        if (!drag || drag.id !== event.pointerId) return;
        if (drag.moved) {
            if (event.type === 'pointerup') record(drag.before);
            else {
                blocks = drag.before.blocks;
                paint(selected);
            }
        }
        drag = null;
        select(selected);
    }
    for (const type of ['pointerup', 'pointercancel', 'lostpointercapture']) canvas.addEventListener(type, finish);
    viewport.addEventListener('pointerdown', event => {
        if (!drag && !event.target.closest('.layout-object')) select(-1);
    });

    function append(block) {
        const last = blocks.reduce((bottom, b, i) => Math.max(bottom, b.y + height(i)), -24);
        selected = blocks.push({ ...defaults(), w: 384, y: clamp(last + 24, 0, 100000), ...block }) - 1;
        draw();
        canvas.children[selected].scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
    images.addEventListener('change', async () => {
        if (!images.files.length || upload) return;
        const data = new FormData();
        for (const file of images.files) data.append('files', file);
        images.value = '';
        const request = upload = new AbortController();
        buttons.apply.disabled = buttons.image.disabled = true;
        feedback.textContent = 'Đang tải ảnh…';
        try {
            const res = await fetch(form.querySelector('[data-upload-url]').dataset.uploadUrl, {
                method: 'POST', body: data, signal: request.signal,
                headers: { RequestVerificationToken: form.elements.namedItem('__RequestVerificationToken').value }
            });
            const result = await res.json();
            if (request.signal.aborted) return;
            if (!res.ok || !result.urls?.length) throw new Error();
            record();
            for (const url of result.urls) {
                if (request.signal.aborted) return;
                append({ type: 'image', url, alt: '', content: '', align: 1 });
                await canvas.children[selected].querySelector('img').decode().catch(() => {});
            }
            feedback.textContent = 'Đã thêm ảnh. Nhấp đúp để sửa chú thích.';
        } catch {
            if (!request.signal.aborted) feedback.textContent = 'Không tải được ảnh. Kiểm tra định dạng, dung lượng rồi thử lại.';
        } finally {
            if (upload === request) {
                upload = null;
                buttons.apply.disabled = buttons.image.disabled = false;
            }
        }
    });

    function action(name) {
        if (drag || buttons[name]?.disabled) return;
        if (name === 'cancel') return dialog.close();
        if (name === 'apply') {
            // On browsers where a button click does not take focus, commit the
            // active editable before serializing the page.
            if (document.activeElement?.isContentEditable) document.activeElement.blur();
            saved = blocks.filter(b => b.type === 'image' || b.value.trim());
            plain = field.value = serialize(saved);
            dialog.close();
            field.dispatchEvent(new Event('input', { bubbles: true }));
            showPreview();
            return;
        }
        if (name === 'image') return images.click();
        if (name === 'undo') return restore(undo, redo);
        if (name === 'redo') return restore(redo, undo);
        if (name === 'grid') {
            grid = !grid;
            sheet.classList.toggle('grid-on', grid);
            buttons.grid.setAttribute('aria-pressed', grid);
            return;
        }
        record();
        if (name === 'text') {
            append({ type: 'text', value: '' });
            edit(selected);
            return;
        }
        if (name === 'flow' || name === 'columns') return flow(name === 'columns' ? 2 : 1);
        const b = blocks[selected];
        if (name === 'delete') {
            blocks.splice(selected, 1);
            selected = Math.min(selected, blocks.length - 1);
        } else if (name === 'copy') {
            selected = blocks.push({ ...b, x: Math.min(800 - b.w, b.x + 24), y: Math.min(100000, b.y + 32) }) - 1;
        } else if (name === 'front' || name === 'back') {
            blocks.splice(selected, 1);
            selected = name === 'front' ? blocks.length : 0;
            blocks.splice(selected, 0, b);
        } else if (name === 'bold') b.bold = b.bold ? 0 : 1;
        else if (name === 'size') b.size = Number(font.value);
        else if (aligns.includes(name)) b.align = aligns.indexOf(name);
        draw();
        canvas.children[selected]?.focus({ preventScroll: true });
    }
    for (const [name, button] of Object.entries(buttons)) button.onclick = () => action(name);
    font.onchange = () => action('size');
    dialog.addEventListener('keydown', event => {
        if (event.target.isContentEditable) {
            if (event.key === 'Escape' || (event.key === 'Enter' && event.ctrlKey)) {
                event.preventDefault();
                canvas.children[selected].focus();
            }
            return;
        }
        if (drag || event.target.tagName === 'SELECT') return;
        if (event.ctrlKey || event.metaKey) {
            const key = event.key.toLowerCase();
            if (!['z', 'y', 'd'].includes(key)) return;
            event.preventDefault();
            action(key === 'd' ? 'copy' : key === 'y' || event.shiftKey ? 'redo' : 'undo');
            return;
        }
        if (!event.target.classList.contains('layout-object')) return;
        if (event.key === 'Enter') { event.preventDefault(); edit(selected); return; }
        if (event.key === 'Delete' || event.key === 'Backspace') { event.preventDefault(); action('delete'); return; }
        if (!event.key.startsWith('Arrow')) return;
        event.preventDefault();
        if (!event.repeat) record();
        const b = blocks[selected];
        const delta = (event.shiftKey ? 8 : 1) * (['ArrowUp', 'ArrowLeft'].includes(event.key) ? -1 : 1);
        if (event.altKey) b.w = clamp(b.w + delta, 96, 800 - b.x);
        else if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') b.x = clamp(b.x + delta, 0, 800 - b.w);
        else b.y = clamp(b.y + delta, 0, 100000);
        paint(selected);
        select(selected);
    });

    open.hidden = false;
    open.onclick = async () => {
        undo.length = redo.length = 0;
        blocks = read();
        selected = blocks.length ? 0 : -1;
        sheet.classList.toggle('grid-on', grid);
        dialog.showModal();
        fit();
        draw();
        viewport.scrollTo(0, 0);
        if (!saved.length) {
            flow();
            const original = blocks;
            await Promise.allSettled([document.fonts.ready, ...[...canvas.querySelectorAll('img')].map(img => img.decode())]);
            if (dialog.open && blocks === original && !undo.length && !drag) flow();
        }
    };
    dialog.onclose = () => {
        upload?.abort();
        drag = null;
        canvas.replaceChildren();
    };
    return { value, reset() { saved = []; } };
};

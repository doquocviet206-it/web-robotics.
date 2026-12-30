(() => {
    const editor = document.querySelector('[data-issue-cover]');
    if (!editor || !window.DataTransfer) return;

    const find = selector => editor.querySelector(selector);
    const input = find('input[type=file]');
    const remove = find('input[type=checkbox]');
    const preview = find('[data-cover-preview]');
    const savedUrl = preview.getAttribute('src');
    const status = find('[data-cover-status]');
    const crop = find('[data-crop]');
    const undo = find('[data-undo]');
    const canvas = find('canvas');
    const zoom = find('input[type=range]');
    const link = find('input[type=text]');
    const limit = 5 * 1024 * 1024;
    const formats = ['image/jpeg', 'image/png', 'image/webp'];
    const translate = window.robolabTranslate ?? (text => text);
    let file = null;
    let originalFile = null;
    let objectUrl;
    let busy = false;

    function notify(message, error = false) {
        status.classList.toggle('is-error', error);
        status.textContent = translate(message);
    }

    function setUpload(value) {
        const transfer = new DataTransfer();
        if (value) transfer.items.add(value);
        input.files = transfer.files;
    }

    function display(value) {
        file = value;
        setUpload(file);
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = file ? URL.createObjectURL(file) : null;
        const src = objectUrl || savedUrl;
        if (src) preview.src = src;
        else preview.removeAttribute('src');
        preview.hidden = !src || !!remove?.checked;
        crop.hidden = preview.hidden;
        undo.hidden = !file;
        if (remove) remove.closest('label').hidden = !!file;
        find('.attachment-add').textContent = translate(preview.hidden ? 'Chọn ảnh bìa' : 'Thay ảnh bìa');
        notify(file ? 'Ảnh bìa mới chưa lưu.' : '');
    }

    async function selectFile(getFile, cropping = false) {
        if (busy) return;
        busy = true;
        editor.disabled = true;
        editor.setAttribute('aria-busy', 'true');
        notify('Đang xử lý ảnh…');
        try {
            const next = await getFile();
            if (!next || !formats.includes(next.type) || next.size > limit) {
                notify('Chọn ảnh JPEG, PNG hoặc WebP tối đa 5 MB.', true);
                return;
            }
            const test = new Image();
            test.src = URL.createObjectURL(next);
            try {
                await test.decode();
            } finally {
                URL.revokeObjectURL(test.src);
            }
            if (remove) remove.checked = false;
            link.value = '';
            find('details').open = false;
            if (!cropping) originalFile = next;
            display(next);
            if (cropping) toggleCrop(false);
        } catch {
            notify('Không đọc được ảnh. Hãy chọn tệp JPG, PNG hoặc WebP từ máy.', true);
        } finally {
            busy = false;
            editor.disabled = false;
            editor.removeAttribute('aria-busy');
            if (cropping && canvas.hidden) crop.focus();
        }
    }

    find('[data-import]').hidden = false;
    input.addEventListener('change', () => {
        const next = input.files[0];
        setUpload(file);
        if (next) selectFile(() => next);
    });
    undo.addEventListener('click', () => {
        if (file === originalFile) originalFile = null;
        display(originalFile);
        input.focus();
    });
    remove?.addEventListener('change', () => display(null));
    preview.addEventListener('error', () => {
        crop.hidden = true;
        notify('Không thể xem trước ảnh này', true);
    });
    editor.addEventListener('dragover', event => {
        if (!event.dataTransfer.types.includes('Files')) return;
        event.preventDefault();
        if (canvas.hidden) editor.classList.add('is-dragging');
    });
    editor.addEventListener('dragleave', event => {
        if (!editor.contains(event.relatedTarget)) editor.classList.remove('is-dragging');
    });
    editor.addEventListener('drop', event => {
        event.preventDefault();
        editor.classList.remove('is-dragging');
        if (canvas.hidden) selectFile(() => event.dataTransfer.files[0]);
    });
    editor.addEventListener('paste', event => {
        const image = event.clipboardData?.files[0];
        if (!image || !canvas.hidden) return;
        event.preventDefault();
        selectFile(() => image);
    });

    // Import in the browser, keeping the same file upload and validation as a local image.
    const load = find('[data-load]');
    load.addEventListener('click', () => selectFile(async () => {
        const address = link.value.trim();
        if (!address) throw new Error();
        const url = new URL(address, location.href);
        if (url.protocol !== 'https:' && url.origin !== location.origin) throw new Error();
        const response = await fetch(url, {
            credentials: 'omit', referrerPolicy: 'no-referrer', signal: AbortSignal.timeout(15000)
        });
        const type = response.headers.get('Content-Type')?.split(';')[0].trim().toLowerCase();
        if (!response.ok || !formats.includes(type)) {
            await response.body?.cancel();
            throw new Error();
        }
        // Content-Length can be missing or describe the compressed response.
        const reader = response.body.getReader();
        const chunks = [];
        let size = 0;
        while (true) {
            const { done, value } = await reader.read();
            if (done) break;
            size += value.length;
            if (size > limit) { await reader.cancel(); return null; }
            chunks.push(value);
        }
        return new File(chunks, 'cover.' + type.split('/')[1], { type });
    }));
    link.addEventListener('keydown', event => {
        if (event.key === 'Enter') { event.preventDefault(); load.click(); }
    });

    // Work in source pixels so the crop is independent of the preview's CSS size.
    let x, y, width, height, drag;
    function draw(left, top) {
        x = Math.max(0, Math.min(preview.naturalWidth - width, left));
        y = Math.max(0, Math.min(preview.naturalHeight - height, top));
        const context = canvas.getContext('2d');
        context.clearRect(0, 0, canvas.width, canvas.height);
        context.drawImage(preview, x, y, width, height, 0, 0, canvas.width, canvas.height);
    }
    function resize(cx, cy) {
        width = Math.min(preview.naturalWidth, preview.naturalHeight * .75) * 100 / zoom.value;
        height = width * 4 / 3;
        draw(cx - width / 2, cy - height / 2);
    }
    function toggleCrop(active) {
        find('[data-cover-actions]').hidden = active;
        find('[data-crop-actions]').hidden = !active;
        preview.hidden = active;
        canvas.hidden = !active;
        drag = null;
        (active ? canvas : crop).focus();
    }
    crop.addEventListener('click', () => {
        if (busy || !preview.naturalWidth) return;
        const unit = Math.max(1, Math.floor(Math.min(preview.naturalWidth / 3, preview.naturalHeight / 4, 500)));
        canvas.width = unit * 3;
        canvas.height = unit * 4;
        zoom.value = 100;
        resize(preview.naturalWidth / 2, preview.naturalHeight / 2);
        notify('');
        toggleCrop(true);
    });
    zoom.addEventListener('input', () => resize(x + width / 2, y + height / 2));
    canvas.addEventListener('pointerdown', event => {
        if (!event.isPrimary || event.button !== 0) return;
        canvas.setPointerCapture(event.pointerId);
        drag = { left: event.clientX, top: event.clientY, x, y };
    });
    canvas.addEventListener('pointermove', event => {
        if (!drag || !canvas.hasPointerCapture(event.pointerId)) return;
        draw(drag.x - (event.clientX - drag.left) * width / canvas.clientWidth,
            drag.y - (event.clientY - drag.top) * height / canvas.clientHeight);
    });
    canvas.addEventListener('lostpointercapture', () => { drag = null; });
    canvas.addEventListener('keydown', event => {
        const step = event.shiftKey ? 1 : width / 50;
        const delta = { ArrowLeft: [step, 0], ArrowRight: [-step, 0], ArrowUp: [0, step], ArrowDown: [0, -step] }[event.key];
        if (!delta) return;
        event.preventDefault();
        draw(x + delta[0], y + delta[1]);
    });
    find('[data-cancel]').addEventListener('click', () => {
        notify('');
        toggleCrop(false);
    });
    find('[data-apply]').addEventListener('click', () => selectFile(async () => {
        const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/webp', .94));
        if (!blob) throw new Error();
        return new File([blob], blob.type === 'image/webp' ? 'cover.webp' : 'cover.png', { type: blob.type });
    }, true));
    input.form.addEventListener('submit', event => {
        if (!busy && canvas.hidden) return;
        event.preventDefault();
        if (!busy) notify('Hãy áp dụng hoặc hủy phần cắt ảnh trước khi lưu.', true);
        status.scrollIntoView({ block: 'nearest' });
    });
    originalFile = input.files[0] || null;
    display(originalFile);
})();

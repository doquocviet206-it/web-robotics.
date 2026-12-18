(() => {
    const dialog = document.getElementById('avatar-editor');
    if (!dialog?.showModal || typeof DataTransfer !== 'function') return;

    const openButton = document.getElementById('openAvatarEditor');
    const sourceFile = document.getElementById('avatarSourceFile');
    const avatarFile = document.getElementById('avatarFile');
    const removeAvatar = avatarFile.form.elements.namedItem('removeAvatar');
    const savedAvatar = document.getElementById('savedAvatar');
    const pendingAvatar = document.getElementById('pendingAvatar');
    const pendingNotice = document.getElementById('avatarPendingNotice');
    const chooseButton = document.getElementById('chooseAvatarFile');
    const replaceButton = document.getElementById('replaceAvatarFile');
    const controls = document.getElementById('avatarCropControls');
    const sizeField = document.getElementById('avatarCropSize');
    const applyButton = document.getElementById('applyAvatarCrop');
    const error = document.getElementById('avatarEditorError');
    const canvas = document.getElementById('avatarCropCanvas');
    const preview = document.getElementById('avatarCropPreview');
    const placeholder = document.getElementById('avatarPreviewPlaceholder');
    const stage = canvas.getContext('2d');
    const previewContext = preview.getContext('2d');
    if (!stage || !previewContext) return;

    const corners = [[-1, -1], [1, -1], [-1, 1], [1, 1]];
    const clamp = (value, min, max) => Math.max(min, Math.min(max, value));
    let image, bounds, crop, drag, pendingUrl;
    let operation = 0;
    let busy = false;

    function showError(message = '') {
        error.textContent = message;
        error.hidden = !message;
    }

    function refreshControls() {
        canvas.hidden = controls.hidden = preview.hidden = !image;
        chooseButton.hidden = placeholder.hidden = Boolean(image);
        applyButton.disabled = busy || !image;
        chooseButton.disabled = replaceButton.disabled = sizeField.disabled = busy;
    }

    function draw() {
        const { x, y, size } = crop;
        stage.clearRect(0, 0, canvas.width, canvas.height);
        stage.drawImage(image, bounds.x, bounds.y, bounds.width, bounds.height);
        stage.fillStyle = 'rgba(4, 24, 42, .57)';
        stage.fillRect(bounds.x, bounds.y, bounds.width, y - bounds.y);
        stage.fillRect(bounds.x, y + size, bounds.width, bounds.y + bounds.height - y - size);
        stage.fillRect(bounds.x, y, x - bounds.x, size);
        stage.fillRect(x + size, y, bounds.x + bounds.width - x - size, size);
        stage.strokeStyle = '#fff';
        stage.lineWidth = 2;
        stage.strokeRect(x, y, size, size);
        stage.fillStyle = '#fff';
        for (const [horizontal, vertical] of corners) {
            stage.fillRect(x + (horizontal > 0 ? size : 0) - 5, y + (vertical > 0 ? size : 0) - 5, 10, 10);
        }

        const scale = image.naturalWidth / bounds.width;
        const pixels = size * scale;
        previewContext.clearRect(0, 0, preview.width, preview.height);
        previewContext.drawImage(image, (x - bounds.x) * scale, (y - bounds.y) * scale, pixels, pixels,
            0, 0, preview.width, preview.height);
        sizeField.value = Math.round(size / bounds.maxSize * 100);
    }

    function setCrop(x, y, size) {
        crop = {
            x: clamp(x, bounds.x, bounds.x + bounds.width - size),
            y: clamp(y, bounds.y, bounds.y + bounds.height - size),
            size
        };
        draw();
    }

    openButton.addEventListener('click', () => dialog.showModal());
    dialog.querySelectorAll('[data-avatar-close]').forEach(button => {
        button.addEventListener('click', () => dialog.close());
    });
    dialog.addEventListener('close', () => {
        operation++;
        image = bounds = crop = drag = undefined;
        sourceFile.value = '';
        busy = false;
        refreshControls();
        showError();
    });
    chooseButton.addEventListener('click', () => sourceFile.click());
    replaceButton.addEventListener('click', () => sourceFile.click());

    sourceFile.addEventListener('change', async () => {
        const file = sourceFile.files[0];
        sourceFile.value = '';
        if (!file) return;
        if (!/\.(png|jpe?g)$/i.test(file.name) || !file.size || file.size > 5 * 1024 * 1024) {
            showError('Chọn ảnh PNG hoặc JPEG có dung lượng tối đa 5 MB.');
            return;
        }

        const request = ++operation;
        const url = URL.createObjectURL(file);
        const candidate = new Image();
        busy = true;
        refreshControls();
        showError();
        try {
            candidate.src = url;
            await candidate.decode();
            if (request !== operation || !dialog.open) return;
            const scale = Math.min((canvas.width - 24) / candidate.naturalWidth, (canvas.height - 24) / candidate.naturalHeight);
            const width = candidate.naturalWidth * scale;
            const height = candidate.naturalHeight * scale;
            bounds = { x: (canvas.width - width) / 2, y: (canvas.height - height) / 2, width, height, maxSize: Math.min(width, height) };
            image = candidate;
            const size = bounds.maxSize * .9;
            setCrop((canvas.width - size) / 2, (canvas.height - size) / 2, size);
        } catch {
            if (request === operation && dialog.open) showError('Không mở được ảnh này. Hãy chọn một tệp khác.');
        } finally {
            URL.revokeObjectURL(url);
            if (request === operation && dialog.open) {
                busy = false;
                refreshControls();
                if (image === candidate) canvas.focus();
            }
        }
    });

    function canvasPoint(event) {
        const rect = canvas.getBoundingClientRect();
        return {
            x: (event.clientX - rect.left) * canvas.width / rect.width,
            y: (event.clientY - rect.top) * canvas.height / rect.height,
            handleRadius: 14 * canvas.width / rect.width
        };
    }

    canvas.addEventListener('pointerdown', event => {
        if (busy || drag || event.button !== 0 || !crop) return;
        const point = canvasPoint(event);
        const corner = corners.find(([horizontal, vertical]) =>
            Math.hypot(point.x - crop.x - (horizontal > 0 ? crop.size : 0),
                point.y - crop.y - (vertical > 0 ? crop.size : 0)) <= point.handleRadius);
        if (!corner && (point.x < crop.x || point.x > crop.x + crop.size || point.y < crop.y || point.y > crop.y + crop.size)) return;
        drag = { pointerId: event.pointerId, point, crop, corner };
        canvas.setPointerCapture(event.pointerId);
    });

    canvas.addEventListener('pointermove', event => {
        if (event.pointerId !== drag?.pointerId) return;
        const point = canvasPoint(event);
        const dx = point.x - drag.point.x;
        const dy = point.y - drag.point.y;
        const start = drag.crop;
        if (!drag.corner) {
            setCrop(start.x + dx, start.y + dy, start.size);
            return;
        }

        const [horizontal, vertical] = drag.corner;
        const anchorX = start.x + (horizontal < 0 ? start.size : 0);
        const anchorY = start.y + (vertical < 0 ? start.size : 0);
        const limitX = horizontal < 0 ? anchorX - bounds.x : bounds.x + bounds.width - anchorX;
        const limitY = vertical < 0 ? anchorY - bounds.y : bounds.y + bounds.height - anchorY;
        const size = clamp(start.size + (horizontal * dx + vertical * dy) / 2, bounds.maxSize * .2, Math.min(limitX, limitY));
        setCrop(anchorX - (horizontal < 0 ? size : 0), anchorY - (vertical < 0 ? size : 0), size);
    });

    canvas.addEventListener('lostpointercapture', () => { drag = undefined; });
    canvas.addEventListener('keydown', event => {
        if (busy || !crop) return;
        const directions = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };
        const direction = directions[event.key];
        if (!direction) return;
        event.preventDefault();
        const step = event.shiftKey ? 12 : 3;
        setCrop(crop.x + direction[0] * step, crop.y + direction[1] * step, crop.size);
    });
    sizeField.addEventListener('input', () => {
        const size = bounds.maxSize * Number(sizeField.value) / 100;
        const offset = (crop.size - size) / 2;
        setCrop(crop.x + offset, crop.y + offset, size);
    });

    applyButton.addEventListener('click', () => {
        const request = ++operation;
        busy = true;
        refreshControls();
        preview.toBlob(blob => {
            if (request !== operation || !dialog.open) return;
            if (!blob || blob.size > 2 * 1024 * 1024) {
                busy = false;
                refreshControls();
                showError('Không tạo được ảnh đại diện. Hãy thử chọn ảnh khác.');
                return;
            }

            const transfer = new DataTransfer();
            transfer.items.add(new File([blob], 'avatar.png', { type: 'image/png' }));
            avatarFile.files = transfer.files;
            if (removeAvatar) removeAvatar.checked = false;
            if (pendingUrl) URL.revokeObjectURL(pendingUrl);
            pendingUrl = URL.createObjectURL(blob);
            pendingAvatar.src = pendingUrl;
            savedAvatar.hidden = true;
            pendingAvatar.hidden = pendingNotice.hidden = false;
            dialog.close();
            openButton.focus();
        }, 'image/png');
    });

    removeAvatar?.addEventListener('change', () => {
        if (!removeAvatar.checked || !pendingUrl) return;
        URL.revokeObjectURL(pendingUrl);
        pendingUrl = undefined;
        avatarFile.value = '';
        pendingAvatar.removeAttribute('src');
        pendingAvatar.hidden = pendingNotice.hidden = true;
        savedAvatar.hidden = false;
    });

    document.getElementById('avatarFileFallback').hidden = true;
    openButton.hidden = false;
    refreshControls();
    if (location.hash === '#avatar-editor') openButton.click();
})();

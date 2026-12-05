const dialog = document.querySelector('#delete-dialog');
const deleteItem = document.querySelector('#delete-item');
let deleteForm;

document.querySelectorAll('[data-delete-title] button').forEach(button => { button.disabled = false; });

document.addEventListener('submit', event => {
    const form = event.target;
    if (form.matches('[data-delete-title]')) {
        event.preventDefault();
        deleteForm = form;
        deleteItem.textContent = form.dataset.deleteTitle;
        dialog.showModal();
    }
});

document.querySelector('#delete-confirm')?.addEventListener('click', () => {
    if (!deleteForm) return;
    const form = deleteForm;
    dialog.close();
    HTMLFormElement.prototype.submit.call(form);
});

dialog?.addEventListener('close', () => { deleteForm = null; });

const editor = document.querySelector('[data-editor]');
if (editor) {
    const initial = new URLSearchParams(new FormData(editor)).toString();
    const warnOnLeave = event => {
        if (!editor.querySelector('[name="imageFile"]')?.files.length &&
            new URLSearchParams(new FormData(editor)).toString() === initial) return;
        event.preventDefault();
        event.returnValue = '';
    };
    window.addEventListener('beforeunload', warnOnLeave);
    editor.addEventListener('submit', () => window.removeEventListener('beforeunload', warnOnLeave));

    const reviewModes = document.querySelector('[data-review-modes]');
    if (reviewModes) {
        const workspace = editor.closest('.article-workspace');
        const buttons = reviewModes.querySelectorAll('[data-review-mode]');
        function showMode(mode) {
            workspace.dataset.mode = mode;
            for (const button of buttons) {
                button.setAttribute('aria-pressed', String(button.dataset.reviewMode === mode));
            }
        }
        for (const button of buttons) {
            button.addEventListener('click', () => showMode(button.dataset.reviewMode));
        }
        editor.addEventListener('invalid', () => showMode('edit'), true);
        showMode(Number(editor.elements.namedItem('draftRevision')?.value) > 0 ? 'preview' : 'edit');
        reviewModes.hidden = false;
    }

    document.querySelectorAll('[data-live-edit]').forEach(control => {
        const field = editor.elements.namedItem(control.dataset.liveEdit);
        field.addEventListener('input', () => {
            if (control.value !== field.value) control.value = field.value;
        });
        control.addEventListener('input', () => {
            field.value = control.dataset.liveEdit === 'Title' ? control.value.replace(/[\r\n]+/g, ' ') : control.value;
            field.dispatchEvent(new Event('input', { bubbles: true }));
        });
        control.value = field.value;
    });

    document.querySelectorAll('[data-preview-field]').forEach(output => {
        const field = editor.elements.namedItem(output.dataset.previewField);
        if (!field) return;
        const refresh = () => {
            const hasValue = field.value.trim().length > 0;
            output.textContent = field.value;
            output.hidden = !hasValue;
        };
        field.addEventListener('input', refresh);
        refresh();
    });

    const reviewPanel = document.querySelector('[data-review-panel]');
    const reviewLabel = window.robolabTranslate ?? (text => text);
    const reviewBlocksEl = reviewPanel?.querySelector('[data-review-blocks]');
    const bodyFieldName = reviewPanel?.dataset.bodyField;
    const bodyField = bodyFieldName ? editor.elements.namedItem(bodyFieldName) : null;
    const imgLinePattern = /^!\[([^\]]*)\]\(([^)\s]+)\)$/;

    function parseBlocks(text) {
        const lines = (text || '').replace(/\r\n/g, '\n').split('\n');
        const blocks = [];
        let textBuf = [];
        const flushText = () => {
            if (textBuf.length) {
                blocks.push({ type: 'text', value: textBuf.join('\n') });
                textBuf = [];
            }
        };
        lines.forEach(line => {
            const m = line.trim().match(imgLinePattern);
            if (m) {
                flushText();
                blocks.push({ type: 'image', alt: m[1], url: m[2] });
            } else {
                textBuf.push(line);
            }
        });
        flushText();
        return blocks;
    }

    function serializeBlocks(blocks) {
        return blocks.map(b => b.type === 'image' ? `![${b.alt}](${b.url})` : b.value).join('\n');
    }

    function renderReviewBlocks(focusImageIndex) {
        if (!reviewBlocksEl || !bodyField) return;
        const blocks = parseBlocks(bodyField.value);
        reviewBlocksEl.innerHTML = '';

        blocks.forEach((block, index) => {
            if (block.type === 'image') {
                function moveImage(offset) {
                    const target = index + offset;
                    [blocks[target], blocks[index]] = [blocks[index], blocks[target]];
                    bodyField.value = serializeBlocks(blocks);
                    const imageIndex = blocks.slice(0, target).filter(b => b.type === 'image').length;
                    renderReviewBlocks(imageIndex);
                }
                const card = document.createElement('div');
                card.className = 'review-image-block';

                const img = document.createElement('img');
                img.src = block.url;
                img.alt = block.alt || 'Ảnh minh họa';
                card.appendChild(img);

                const bar = document.createElement('div');
                bar.className = 'review-image-bar';

                const caption = document.createElement('input');
                caption.type = 'text';
                caption.value = block.alt;
                caption.placeholder = reviewLabel('Chú thích ảnh');
                caption.setAttribute('aria-label', caption.placeholder);
                caption.addEventListener('input', () => {
                    blocks[index].alt = caption.value.trim();
                    bodyField.value = serializeBlocks(blocks);
                });
                bar.appendChild(caption);

                const upBtn = document.createElement('button');
                upBtn.type = 'button';
                upBtn.className = 'button';
                upBtn.textContent = reviewLabel('↑ Lên');
                upBtn.title = reviewLabel('Đưa ảnh lên');
                upBtn.disabled = index === 0;
                upBtn.addEventListener('click', () => moveImage(-1));

                const downBtn = document.createElement('button');
                downBtn.type = 'button';
                downBtn.className = 'button';
                downBtn.textContent = reviewLabel('↓ Xuống');
                downBtn.title = reviewLabel('Đưa ảnh xuống');
                downBtn.disabled = index === blocks.length - 1;
                downBtn.addEventListener('click', () => moveImage(1));

                const delBtn = document.createElement('button');
                delBtn.type = 'button';
                delBtn.className = 'button action-delete';
                delBtn.textContent = reviewLabel('Gỡ ảnh');
                delBtn.title = reviewLabel('Xóa ảnh khỏi bài');
                delBtn.addEventListener('click', () => {
                    blocks.splice(index, 1);
                    bodyField.value = serializeBlocks(blocks);
                    renderReviewBlocks();
                });

                bar.append(upBtn, downBtn, delBtn);
                card.appendChild(bar);
                reviewBlocksEl.appendChild(card);
            } else {
                const textEl = document.createElement('div');
                textEl.className = 'review-text-block';
                textEl.contentEditable = 'plaintext-only';
                textEl.setAttribute('role', 'textbox');
                textEl.setAttribute('aria-label', reviewLabel('Nội dung'));
                textEl.setAttribute('aria-multiline', 'true');
                textEl.dataset.placeholder = reviewLabel('Nhập nội dung…');
                textEl.textContent = block.value;
                textEl.addEventListener('input', () => {
                    blocks[index].value = textEl.innerText.replace(/\r\n/g, '\n');
                    bodyField.value = serializeBlocks(blocks);
                });
                reviewBlocksEl.appendChild(textEl);
            }
        });
        if (Number.isInteger(focusImageIndex)) {
            reviewBlocksEl.querySelectorAll('.review-image-bar input')[focusImageIndex]?.focus();
        }
    }

    if (bodyField && reviewBlocksEl) {
        bodyField.addEventListener('input', () => {
            if (!reviewBlocksEl.contains(document.activeElement)) {
                renderReviewBlocks();
            }
        });
        renderReviewBlocks();
    }

    const multiBox = document.querySelector('[data-multi-image-editor]');
    if (multiBox && bodyField) {
        const picker = multiBox.querySelector('#multi-image-picker');
        const tray = multiBox.querySelector('[data-multi-image-tray]');
        const feedback = multiBox.querySelector('[data-multi-image-feedback]');
        const token = editor.querySelector('[name="__RequestVerificationToken"]')?.value ?? '';
        const uploadUrl = multiBox.dataset.uploadUrl;
        const coverInput = editor.elements.namedItem('ImageUrl');

        const insertImageAtCursor = (url) => {
            const snippet = `\n![Mô tả ảnh](${url})\n`;
            const start = bodyField.selectionStart ?? bodyField.value.length;
            const end = bodyField.selectionEnd ?? bodyField.value.length;
            bodyField.value = bodyField.value.slice(0, start) + snippet + bodyField.value.slice(end);
            renderReviewBlocks();
        };

        const addTrayTile = (url) => {
            const tile = document.createElement('div');
            tile.className = 'multi-image-tile';
            tile.innerHTML = `<img src="${url}" alt="Ảnh đã tải" />`;
            const removeBtn = document.createElement('button');
            removeBtn.type = 'button';
            removeBtn.className = 'multi-image-remove';
            removeBtn.textContent = '×';
            removeBtn.title = 'Xóa ảnh này';
            removeBtn.addEventListener('click', () => {
                tile.remove();
                const escaped = url.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
                bodyField.value = bodyField.value
                    .replace(new RegExp(`\\n?!\\[[^\\]]*\\]\\(${escaped}\\)\\n?`, 'g'), '\n')
                    .trim();
                renderReviewBlocks();
            });
            tile.appendChild(removeBtn);
            const actions = document.createElement('div');
            actions.className = 'multi-image-tile-actions';

            const insertBtn = document.createElement('button');
            insertBtn.type = 'button';
            insertBtn.className = 'button';
            insertBtn.textContent = '+ Chèn';
            insertBtn.addEventListener('click', () => insertImageAtCursor(url));
            actions.appendChild(insertBtn);

            if (coverInput) {
                const coverBtn = document.createElement('button');
                coverBtn.type = 'button';
                coverBtn.className = 'button';
                coverBtn.textContent = 'Ảnh bìa';
                coverBtn.addEventListener('click', () => {
                    coverInput.value = url;
                    coverInput.dispatchEvent(new Event('change', { bubbles: true }));
                });
                actions.appendChild(coverBtn);
            }

            tile.appendChild(actions);
            tray.appendChild(tile);
        };

        picker?.addEventListener('change', async () => {
            if (!picker.files?.length) return;
            feedback.hidden = true;
            const fd = new FormData();
            Array.from(picker.files).forEach(f => fd.append('files', f));
            try {
                const res = await fetch(uploadUrl, {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': token },
                    body: fd
                });
                const data = await res.json();
                if (!res.ok) {
                    feedback.textContent = data.error || 'Không thể tải ảnh lên.';
                    feedback.hidden = false;
                } else {
                    (data.urls || []).forEach(u => {
                        addTrayTile(u);
                        insertImageAtCursor(u);
                    });
                }
            } catch {
                feedback.textContent = 'Lỗi kết nối khi tải ảnh.';
                feedback.hidden = false;
            } finally {
                picker.value = '';
            }
        });
    }

    const wordImport = document.querySelector('[data-word-import]');
    if (wordImport) {
        const wordInput = wordImport.querySelector('#word-import-file');
        const wordFeedback = wordImport.querySelector('[data-word-feedback]');
        const importUrl = wordImport.dataset.importUrl;
        const wBodyField = editor.elements.namedItem(wordImport.dataset.bodyField);
        const wSummaryField = editor.elements.namedItem(wordImport.dataset.summaryField);
        const wTitleField = editor.elements.namedItem('Title');
        const wCoverField = editor.elements.namedItem('ImageUrl');
        const token = editor.querySelector('[name="__RequestVerificationToken"]')?.value ?? '';

        wordInput?.addEventListener('change', async () => {
            const file = wordInput.files?.[0];
            if (!file) return;
            wordFeedback.hidden = true;
            const fd = new FormData();
            fd.append('file', file);
            try {
                const res = await fetch(importUrl, {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': token },
                    body: fd
                });
                const data = await res.json();
                if (!res.ok) {
                    wordFeedback.textContent = data.error || 'Không thể nhập file Word.';
                    wordFeedback.hidden = false;
                    return;
                }
                if (data.title && wTitleField && !wTitleField.value.trim()) {
                    wTitleField.value = data.title;
                    wTitleField.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (data.summary && wSummaryField && !wSummaryField.value.trim()) {
                    wSummaryField.value = data.summary;
                    wSummaryField.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (data.body && wBodyField) {
                    wBodyField.value = data.body;
                    wBodyField.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (data.coverImageUrl && wCoverField && !wCoverField.value.trim()) {
                    wCoverField.value = data.coverImageUrl;
                    wCoverField.dispatchEvent(new Event('change', { bubbles: true }));
                }
                wordFeedback.textContent = `Đã nhập nội dung từ "${file.name}" (${(data.imageUrls || []).length} ảnh).`;
                wordFeedback.style.color = 'var(--accent)';
                wordFeedback.hidden = false;
            } catch {
                wordFeedback.textContent = 'Lỗi kết nối khi đọc file Word.';
                wordFeedback.style.color = 'var(--danger)';
                wordFeedback.hidden = false;
            } finally {
                wordInput.value = '';
            }
        });
    }
}

const imageEditor = document.querySelector('[data-image-editor]');
if (imageEditor) {
    const projectForm = imageEditor.closest('form');
    const source = projectForm.querySelector('[name="ImageUrl"]');
    const file = imageEditor.querySelector('[type="file"]');
    const preview = imageEditor.querySelector('[data-image-preview]');
    const tile = imageEditor.querySelector('[data-attachment-tile]');
    const placeholder = imageEditor.querySelector('[data-image-placeholder]');
    const clear = imageEditor.querySelector('[data-image-clear]');
    const feedback = imageEditor.querySelector('[data-image-feedback]');
    const card = imageEditor.querySelector('[data-file-card]');
    const fileType = imageEditor.querySelector('[data-file-type]');
    const fileName = imageEditor.querySelector('[data-file-name]');
    const reviewCoverWrap = document.querySelector('[data-review-cover-wrap]');
    const reviewCoverImg = document.querySelector('[data-review-cover-img]');
    reviewCoverImg?.addEventListener('error', () => { reviewCoverWrap.hidden = true; });
    let objectUrl;

    function refreshPreview() {
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = undefined;

        const selected = file.files[0];
        const invalid = selected && selected.size > 5 * 1024 * 1024;
        const supported = !selected || /\.(jpe?g|png|webp|pdf|docx)$/i.test(selected.name);
        const error = invalid ? 'Tệp không được vượt quá 5 MB.'
            : supported ? '' : 'Chọn tệp JPG, PNG, WebP, PDF hoặc DOCX.';
        file.setCustomValidity(error);
        feedback.textContent = error;
        feedback.hidden = !error;
        clear.hidden = !selected;

        const url = source.value.trim();
        const remote = /^https?:\/\//i.test(url);
        const local = /^\/(?!\/)/.test(url) && !url.includes('\\');
        if (selected && !error) objectUrl = URL.createObjectURL(selected);

        const attachment = (objectUrl ? selected.name : local && url.startsWith('/uploads/projects/') ? url : '')
            .match(/\.(pdf|docx)$/i);
        const mediaSource = objectUrl || ((remote || local) ? url : '');
        const nextSource = attachment ? '' : mediaSource;
        card.hidden = !attachment;
        if (attachment) {
            card.href = mediaSource;
            const inlinePdf = attachment[1].toLowerCase() === 'pdf';
            if (inlinePdf) {
                card.removeAttribute('download');
                card.target = '_blank';
            } else {
                card.download = objectUrl ? selected.name : '';
                card.removeAttribute('target');
            }
            fileType.textContent = attachment[1].toUpperCase();
            fileName.textContent = objectUrl ? selected.name : inlinePdf ? 'Mở PDF' : 'Tải tệp đã lưu';
        } else {
            card.removeAttribute('href');
        }
        preview.hidden = !nextSource;
        if (tile) tile.hidden = !(nextSource || attachment);
        placeholder.hidden = Boolean(nextSource || attachment);
        placeholder.textContent = 'Thả nhiều ảnh hoặc dán bằng Ctrl + V';
        if (nextSource) preview.src = nextSource;
        else preview.removeAttribute('src');

        if (reviewCoverWrap && reviewCoverImg) {
            reviewCoverWrap.hidden = !nextSource;
            if (nextSource) reviewCoverImg.src = nextSource;
            else reviewCoverImg.removeAttribute('src');
        }
    }

    preview.addEventListener('error', () => {
        preview.hidden = true;
        placeholder.hidden = false;
        placeholder.textContent = 'Không thể xem trước ảnh này';
    });

    async function handleSelectedFiles(fileList) {
        const files = Array.from(fileList || []);
        if (!files.length) return;

        const isImageOnly = files.every(f => /\.(jpe?g|png|webp|gif)$/i.test(f.name));
        const uploadUrl = imageEditor.dataset.uploadUrl;
        const targetFieldName = imageEditor.dataset.targetField;
        const targetField = targetFieldName ? projectForm.elements.namedItem(targetFieldName) : null;
        const tray = imageEditor.querySelector('[data-multi-image-tray]');
        const token = projectForm.querySelector('[name="__RequestVerificationToken"]')?.value ?? '';

        if (isImageOnly && uploadUrl && targetField) {
            feedback.hidden = true;
            const fd = new FormData();
            files.forEach(f => fd.append('files', f));
            try {
                const res = await fetch(uploadUrl, {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': token },
                    body: fd
                });
                const data = await res.json();
                if (!res.ok) {
                    feedback.textContent = data.error || 'Không thể tải ảnh lên.';
                    feedback.hidden = false;
                    return;
                }
                const urls = data.urls || [];
                if (urls.length) {
                    if (!source.value.trim()) {
                        source.value = urls[0];
                    }
                    urls.forEach(u => {
                        if (tray) {
                            const item = document.createElement('div');
                            item.className = 'multi-image-tile';
                            item.innerHTML = `<img src="${u}" alt="Ảnh dự án" />`;
                            const removeBtn = document.createElement('button');
                            removeBtn.type = 'button';
                            removeBtn.className = 'multi-image-remove';
                            removeBtn.textContent = '×';
                            removeBtn.title = 'Xóa ảnh này';
                            removeBtn.addEventListener('click', () => {
                                item.remove();
                                const escaped = u.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
                                targetField.value = targetField.value
                                    .replace(new RegExp(`\\n?!\\[[^\\]]*\\]\\(${escaped}\\)\\n?`, 'g'), '\n')
                                    .trim();
                                if (source.value.trim() === u) {
                                    source.value = '';
                                }
                                targetField.dispatchEvent(new Event('input', { bubbles: true }));
                                refreshPreview();
                            });
                            item.appendChild(removeBtn);
                            const actions = document.createElement('div');
                            actions.className = 'multi-image-tile-actions';
                            const ins = document.createElement('button');
                            ins.type = 'button';
                            ins.className = 'button';
                            ins.textContent = '+ Chèn';
                            ins.addEventListener('click', () => {
                                targetField.value = (targetField.value ? targetField.value + '\n' : '') + `![Ảnh minh họa](${u})`;
                                targetField.dispatchEvent(new Event('input', { bubbles: true }));
                            });
                            const cov = document.createElement('button');
                            cov.type = 'button';
                            cov.className = 'button';
                            cov.textContent = 'Ảnh bìa';
                            cov.addEventListener('click', () => {
                                source.value = u;
                                refreshPreview();
                            });
                            actions.append(ins, cov);
                            item.appendChild(actions);
                            tray.appendChild(item);
                        }
                        targetField.value = (targetField.value ? targetField.value + '\n' : '') + `![Ảnh minh họa](${u})`;
                    });
                    targetField.dispatchEvent(new Event('input', { bubbles: true }));
                    file.value = '';
                    refreshPreview();
                }
            } catch {
                feedback.textContent = 'Lỗi kết nối khi tải ảnh.';
                feedback.hidden = false;
            }
            return;
        }

        if (files.length > 1) {
            feedback.textContent = 'Tài liệu PDF/DOCX chỉ đính kèm 1 tệp mỗi lần.';
            feedback.hidden = false;
            return;
        }
        refreshPreview();
    }

    file.addEventListener('change', () => handleSelectedFiles(file.files));
    source.addEventListener('input', refreshPreview);
    source.addEventListener('change', refreshPreview);
    clear.addEventListener('click', () => {
        file.value = '';
        source.value = '';
        refreshPreview();
        file.focus();
    });
    projectForm.addEventListener('dragover', event => {
        const transfer = event.dataTransfer;
        if (!transfer || (transfer.types.length && !Array.from(transfer.types).includes('Files'))) return;
        event.preventDefault();
        transfer.dropEffect = 'copy';
        imageEditor.classList.add('is-dragging');
    }, true);
    projectForm.addEventListener('dragleave', event => {
        if (!projectForm.contains(event.relatedTarget)) imageEditor.classList.remove('is-dragging');
    });
    function attachFiles(files) {
        const dt = new DataTransfer();
        Array.from(files).forEach(f => dt.items.add(f));
        file.files = dt.files;
        handleSelectedFiles(file.files);
    }

    projectForm.addEventListener('paste', event => {
        const files = event.clipboardData?.files;
        if (!files?.length) return;
        event.preventDefault();
        attachFiles(files);
    });

    projectForm.addEventListener('drop', event => {
        imageEditor.classList.remove('is-dragging');
        const files = event.dataTransfer?.files;
        if (!files?.length && !imageEditor.contains(event.target)) return;
        event.preventDefault();
        if (!files?.length) {
            feedback.textContent = 'Hãy kéo tệp từ File Explorer hoặc bấm Chọn tệp.';
            feedback.hidden = false;
            return;
        }
        attachFiles(files);
    }, true);

    refreshPreview();
}

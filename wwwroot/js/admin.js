const editor = document.querySelector('[data-editor]');
let chooseReviewCover;
let removeEditorImage;
if (editor) {
    const progress = editor.querySelector('#field-Progress');
    const status = editor.querySelector('#field-Status');
    if (progress && status) {
        status.addEventListener('change', () => {
            if (status.value === 'Đã hoàn thành') progress.value = 100;
            else if (progress.valueAsNumber === 100) progress.value = 0;
        });
        progress.addEventListener('input', () => {
            if (!progress.validity.valid) return;
            status.value = progress.valueAsNumber === 100 ? 'Đã hoàn thành' : 'Đang nghiên cứu';
            status.dispatchEvent(new Event('change', { bubbles: true }));
        });
    }
    const initial = new URLSearchParams(new FormData(editor)).toString();
    const warnOnLeave = event => {
        if (!editor.querySelector('[name="imageFile"]')?.files.length &&
            new URLSearchParams(new FormData(editor)).toString() === initial) return;
        event.preventDefault();
        event.returnValue = '';
    };
    window.addEventListener('beforeunload', warnOnLeave);
    editor.addEventListener('submit', () => window.removeEventListener('beforeunload', warnOnLeave));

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
        const other = editor.elements.namedItem(output.dataset.previewField + 'Other');
        const refresh = () => {
            const value = field.value === '__other__' && other ? other.value.trim() : field.value.trim();
            const hasValue = value.length > 0;
            output.textContent = hasValue ? value : output.dataset.previewPlaceholder ?? '';
            output.hidden = !hasValue && !output.dataset.previewPlaceholder;
        };
        field.addEventListener('input', refresh);
        other?.addEventListener('input', refresh);
        refresh();
    });

    const reviewPanel = document.querySelector('[data-review-panel]');
    const reviewLabel = window.robolabTranslate ?? (text => text);
    const reviewBlocksEl = reviewPanel?.querySelector('[data-review-blocks]');
    const bodyFieldName = reviewPanel?.dataset.bodyField;
    const bodyField = bodyFieldName ? editor.elements.namedItem(bodyFieldName) : null;
    const coverField = editor.elements.namedItem('ImageUrl');
    const coverCaption = editor.elements.namedItem('ImageCaption');
    const coverContent = editor.elements.namedItem('ImageContent');
    const coverWrap = reviewPanel?.querySelector('[data-review-cover-wrap]');
    const coverImage = reviewPanel?.querySelector('[data-review-cover-img]');
    const imgLinePattern = /^!\[(.*)\]\(([^)\s]+)\)$/;
    let studio;

    if (reviewPanel && bodyField) {
        const workspace = editor.closest('.article-workspace');
        const paper = reviewPanel.querySelector('[data-review-paper]');
        const a4Width = 210 * 96 / 25.4;
        let panelVisible = false;
        new ResizeObserver(([entry]) => {
            const width = entry.contentRect.width;
            if (width > 0) paper.style.zoom = Math.min(1, width * 0.93 / a4Width);
            if (width > 0 && !panelVisible && !paper.hidden && currentBody() !== renderedBody) refreshPaper();
            panelVisible = width > 0;
        }).observe(reviewPanel);
        const inlineEditor = reviewPanel.querySelector('[data-review-inline-editor]');
        const editHint = reviewPanel.querySelector('[data-review-edit-hint]');
        const editToggle = reviewPanel.querySelector('[data-review-edit-toggle]');
        const openLabel = editToggle.querySelector('[data-open-review-editor]');
        const closeLabel = editToggle.querySelector('[data-close-review-editor]');
        const paperContent = paper.querySelector('[data-paper-content]');
        const status = paper.querySelector('[data-paper-status]');
        const loading = status.querySelector('[data-paper-loading]');
        const error = status.querySelector('[data-paper-error]');
        const retry = status.querySelector('[data-paper-retry]');
        const documentSection = paper.querySelector('[data-preview-documents]');
        const documentLink = documentSection.querySelector('[data-preview-document]');
        const documentField = editor.elements.namedItem('RelatedDocumentUrl');
        const articleCover = paper.querySelector('[data-article-cover]');
        const articleCoverImage = articleCover?.querySelector('img');
        const articleCoverField = editor.elements.namedItem('CoverImageUrl');

        function safeContentUrl(value) {
            const url = value?.trim() ?? '';
            return /^(?:https?:\/\/[^/\s]|\/(?!\/))[^\s\\\u0000-\u001f\u007f]*$/i.test(url) ? url : '';
        }

        function refreshDocuments() {
            const url = safeContentUrl(documentField?.value);
            if (url) documentLink.href = url;
            else documentLink.removeAttribute('href');
            documentLink.hidden = !url;
            documentSection.hidden = !documentSection.querySelector('a[href]:not([hidden])');
        }

        function refreshArticleCover() {
            if (!articleCoverImage) return;
            const url = safeContentUrl(articleCoverField?.value);
            articleCover.hidden = !url;
            if (url) articleCoverImage.src = url;
            else articleCoverImage.removeAttribute('src');
        }

        articleCoverImage?.addEventListener('error', () => { articleCover.hidden = true; });
        articleCoverField?.addEventListener('input', refreshArticleCover);
        documentField?.addEventListener('input', refreshDocuments);

        const currentBody = () => studio?.value() ?? bodyField.value;
        let renderedBody = bodyField.value;
        studio = window.createLayoutStudio?.(editor, bodyField, parseBlocks, serializeBlocks, () => {
            setPreviewEditing(false);
            reviewPanel.querySelector('[data-layout-applied]').hidden = false;
            const contentTop = paperContent.getBoundingClientRect().top - reviewPanel.getBoundingClientRect().top;
            reviewPanel.scrollTop += contentTop - reviewPanel.querySelector('header').offsetHeight - 16;
        });
        let pendingRender;
        let renderTimer;

        async function refreshPaper() {
            clearTimeout(renderTimer);
            const body = currentBody();
            pendingRender?.abort();
            status.hidden = body === renderedBody;
            paperContent.hidden = false;
            if (status.hidden) return;

            const request = new AbortController();
            pendingRender = request;
            loading.hidden = false;
            error.hidden = retry.hidden = true;
            const form = new FormData();
            form.set('body', body);
            form.set('__RequestVerificationToken', editor.elements.namedItem('__RequestVerificationToken').value);
            try {
                const response = await fetch(paperContent.dataset.renderUrl, { method: 'POST', body: form, signal: request.signal });
                if (!response.ok || response.redirected) throw new Error('Preview request failed');
                const html = await response.text();
                if (request.signal.aborted) return;
                paperContent.innerHTML = html;
                renderedBody = body;
                paperContent.hidden = false;
                status.hidden = true;
            } catch {
                if (request.signal.aborted) return;
                loading.hidden = true;
                error.hidden = retry.hidden = false;
            }
        }

        paper.querySelectorAll('[data-preview-list]').forEach(section => {
            const name = section.dataset.previewList;
            const list = section.querySelector('ul');
            function refresh() {
                const form = new FormData(editor);
                const values = name === 'selectedFeatures'
                    ? [...form.getAll(name), ...(form.get('featureOther') || '').split(/\r?\n/)]
                    : (form.get(name) || '').split(',');
                const items = [...new Set(values.map(value => value.trim()).filter(Boolean))];
                list.replaceChildren(...items.map(value => {
                    const item = document.createElement('li');
                    item.textContent = value;
                    return item;
                }));
                section.hidden = items.length === 0;
            }
            editor.addEventListener('input', event => {
                if (event.target.name === name || event.target.name === 'featureOther') refresh();
            });
            refresh();
        });

        function setPreviewEditing(editing = false) {
            workspace.dataset.mode = 'edit';
            const reading = !editing;
            paper.hidden = !reading;
            inlineEditor.hidden = editHint.hidden = reading;
            editToggle.hidden = reading;
            openLabel.hidden = !reading;
            closeLabel.hidden = reading;
            if (reading) {
                refreshPaper();
                refreshDocuments();
                refreshArticleCover();
            }
        }

        editToggle.addEventListener('click', () => setPreviewEditing(!paper.hidden));
        retry.addEventListener('click', refreshPaper);
        bodyField.addEventListener('input', () => {
            if (paper.hidden || !reviewPanel.clientWidth) return;
            pendingRender?.abort();
            clearTimeout(renderTimer);
            renderTimer = setTimeout(refreshPaper, 300);
        });
        setPreviewEditing(false);
    }

    function parseBlocks(text) {
        const lines = (text || '').replace(/\r\n/g, '\n').split('\n');
        const blocks = [];
        let textBuf = [];
        const flushText = () => {
            if (textBuf.length) {
                for (const value of textBuf.join('\n').split(/\n[ \t]*\n(?:[ \t]*\n)*/)) {
                    if (value.trim()) blocks.push({ type: 'text', value });
                }
                textBuf = [];
            }
        };
        for (let i = 0; i < lines.length; i++) {
            const line = lines[i];
            const m = line.trim().match(imgLinePattern);
            if (m) {
                flushText();
                const content = [];
                while (coverContent && lines[i + 1]?.startsWith('> ')) {
                    content.push(lines[++i].slice(2));
                }
                blocks.push({ type: 'image', alt: m[1], url: m[2], content: content.join('\n') });
            } else {
                textBuf.push(line);
            }
        }
        flushText();
        return blocks;
    }

    function serializeBlocks(blocks) {
        return blocks.map((block, index) => {
            if (block.type === 'text') {
                const separator = blocks[index - 1]?.type === 'text' ? '\n' : '';
                return separator + block.value;
            }
            const image = `![${block.alt}](${block.url})`;
            return block.content ? image + '\n> ' + block.content.replaceAll('\n', '\n> ') : image;
        }).join('\n');
    }

    function promoteImage(url, bodyIndex) {
        const blocks = parseBlocks(bodyField.value);
        const index = bodyIndex ?? blocks.findIndex(block => block.type === 'image' && block.url === url);
        const previous = coverField.value.trim();
        const nextCaption = index >= 0 ? blocks[index].alt : previous === url ? coverCaption.value : '';
        const nextContent = index >= 0 ? blocks[index].content : previous === url ? coverContent.value : '';
        if (index >= 0) {
            const previousIsImage = /^(?:https?:\/\/|\/(?!\/))[^\s)]+$/i.test(previous)
                && !/\.(?:pdf|docx)(?:[?#]|$)/i.test(previous);
            if (previousIsImage && previous !== url) {
                blocks[index] = { type: 'image', url: previous, alt: coverCaption.value, content: coverContent.value };
            } else {
                blocks.splice(index, 1);
            }
            bodyField.value = serializeBlocks(blocks);
        }

        const pendingFile = editor.elements.namedItem('imageFile');
        if (pendingFile) pendingFile.value = '';
        coverField.value = url;
        coverField.dispatchEvent(new Event('change', { bubbles: true }));
        coverCaption.value = nextCaption;
        coverContent.value = nextContent;
        coverCaption.dispatchEvent(new Event('input', { bubbles: true }));
        coverContent.dispatchEvent(new Event('input', { bubbles: true }));
        renderReviewBlocks();
    }

    if (coverWrap && coverField && bodyField) chooseReviewCover = promoteImage;

    if (bodyField) {
        removeEditorImage = url => {
            const articleCover = editor.elements.namedItem('CoverImageUrl');
            if (articleCover?.value.trim() === url) {
                articleCover.value = '';
                articleCover.dispatchEvent(new Event('input', { bubbles: true }));
            }
            if (coverWrap && coverField.value.trim() === url) {
                editor.elements.namedItem('imageFile').value = '';
                coverField.value = '';
                coverField.dispatchEvent(new Event('change', { bubbles: true }));
            }

            editor.querySelectorAll('[data-image-url]').forEach(tile => {
                if (tile.dataset.imageUrl === url) tile.remove();
            });

            const blocks = parseBlocks(bodyField.value);
            const remaining = blocks.filter(block => block.type !== 'image' || block.url !== url);
            if (remaining.length !== blocks.length) {
                bodyField.value = serializeBlocks(remaining);
                bodyField.dispatchEvent(new Event('input', { bubbles: true }));
            }
        };
    }

    function renderReviewBlocks(focusIndex, addText = false) {
        if (!reviewBlocksEl || !bodyField) return;
        const blocks = parseBlocks(bodyField.value);
        if (addText) blocks.push({ type: 'text', value: '' });
        reviewBlocksEl.innerHTML = '';
        let dropTarget;

        function clearDropTarget() {
            dropTarget?.classList.remove('drop-before', 'drop-after', 'drop-on');
            dropTarget = null;
        }

        function moveBlock(from, to, restoreFocus = false) {
            if (from === to) return;
            const [block] = blocks.splice(from, 1);
            blocks.splice(to, 0, block);
            bodyField.value = serializeBlocks(blocks);
            renderReviewBlocks(restoreFocus ? to : undefined);
        }

        function startBlockDrag(event, index, card, image) {
            if (event.button !== 0 || !event.isPrimary) return;
            event.preventDefault();
            const handle = event.currentTarget;
            const pointerId = event.pointerId;
            const listeners = new AbortController();
            const { signal } = listeners;
            const startX = event.clientX;
            const startY = event.clientY;
            let x = startX;
            let y = startY;
            let moving = false;
            let frame;
            let destination;
            let thumbnail;
            let lastFrameTime;
            let needsUpdate = false;
            const rows = Array.from(reviewBlocksEl.children);
            const scrollsWithinPanel = getComputedStyle(reviewPanel).overflowY === 'auto';

            handle.setPointerCapture(pointerId);

            function updateDropTarget() {
                let next;
                let marker;
                let target;
                const hovered = document.elementFromPoint(x, y);
                const row = hovered?.closest('.review-cell');
                if (blocks[index]?.type === 'image' && coverWrap?.contains(hovered)) {
                    next = -1;
                    target = coverWrap;
                    marker = 'drop-on';
                } else if (row?.parentElement === reviewBlocksEl && (index !== -1 || row.classList.contains('review-image-block'))) {
                    next = rows.indexOf(row);
                    target = row;
                    marker = 'drop-on';
                }
                destination = next;
                if (target === dropTarget && target?.classList.contains(marker)) return;
                clearDropTarget();
                if (next === undefined || next === index) return;
                dropTarget = target;
                dropTarget.classList.add(marker);
            }

            function scrollPreview(delta) {
                if (scrollsWithinPanel && reviewPanel.scrollHeight > reviewPanel.clientHeight) {
                    reviewPanel.scrollTop += delta;
                } else {
                    window.scrollBy({ top: delta, behavior: 'instant' });
                }
            }

            function drawDrag(time) {
                const elapsed = Math.min(time - (lastFrameTime ?? time - 16), 32);
                lastFrameTime = time;
                const bounds = reviewPanel.getBoundingClientRect();
                const top = Math.max(0, bounds.top);
                const bottom = Math.min(window.innerHeight, bounds.bottom);
                const edge = Math.min(72, (bottom - top) / 3);
                if (edge > 0 && x >= bounds.left && x <= bounds.right && y >= top && y <= bottom) {
                    const proximity = y < top + edge ? (y - top - edge) / edge
                        : y > bottom - edge ? (y - bottom + edge) / edge : 0;
                    if (proximity) {
                        scrollPreview(elapsed * proximity);
                        needsUpdate = true;
                    }
                }
                if (needsUpdate) {
                    updateDropTarget();
                    thumbnail.style.transform = `translate3d(${x + 14}px, ${y + 14}px, 0)`;
                    needsUpdate = false;
                }
                frame = requestAnimationFrame(drawDrag);
            }

            handle.addEventListener('pointermove', event => {
                if (event.pointerId !== pointerId) return;
                x = event.clientX;
                y = event.clientY;
                if (!moving && Math.hypot(x - startX, y - startY) >= 5) {
                    moving = true;
                    card.classList.add('is-moving');
                    thumbnail = document.createElement(image ? 'img' : 'div');
                    thumbnail.className = 'review-drag-thumbnail';
                    if (image) {
                        thumbnail.src = image.currentSrc || image.src;
                        thumbnail.alt = '';
                    } else {
                        thumbnail.textContent = blocks[index].value.slice(0, 100);
                    }
                    thumbnail.setAttribute('aria-hidden', 'true');
                    thumbnail.style.transform = `translate3d(${x + 14}px, ${y + 14}px, 0)`;
                    document.body.appendChild(thumbnail);
                    frame = requestAnimationFrame(drawDrag);
                }
                needsUpdate = true;
            }, { signal });

            window.addEventListener('wheel', event => {
                if (!moving) return;
                event.preventDefault();
                const unit = event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? reviewPanel.clientHeight : 1;
                scrollPreview(event.deltaY * unit);
                needsUpdate = true;
            }, { passive: false, capture: true, signal });

            function finish(event) {
                if (event.pointerId !== pointerId) return;
                if (moving && event.type === 'pointerup') {
                    x = event.clientX;
                    y = event.clientY;
                    updateDropTarget();
                }
                listeners.abort();
                cancelAnimationFrame(frame);
                thumbnail?.remove();
                card.classList.remove('is-moving');
                clearDropTarget();
                if (!moving || event.type !== 'pointerup' || destination === undefined || destination === index) return;
                if (destination === -1) promoteImage(blocks[index].url, index);
                else if (index === -1) promoteImage(blocks[destination].url, destination);
                else moveBlock(index, destination);
            }

            handle.addEventListener('pointerup', finish, { signal });
            handle.addEventListener('pointercancel', finish, { signal });
            handle.addEventListener('lostpointercapture', finish, { signal });
        }

        if (coverImage) {
            coverImage.draggable = false;
            coverImage.onpointerdown = event => {
                const url = coverField.value.trim();
                if (url && !coverImage.getAttribute('src')?.startsWith('blob:')) {
                    startBlockDrag(event, -1, coverWrap, coverImage);
                }
            };
        }

        blocks.forEach((block, index) => {
            const card = document.createElement('div');
            card.className = 'review-cell';
            if (block.type === 'image') {
                card.classList.add('review-image-block');

                const img = document.createElement('img');
                img.src = block.url;
                img.alt = block.alt || 'Ảnh minh họa';
                img.draggable = false;
                img.title = reviewLabel('Kéo ảnh để đổi vị trí');
                img.addEventListener('pointerdown', event => startBlockDrag(event, index, card, img));
                card.appendChild(img);

                const description = document.createElement('p');
                description.className = 'review-cover-caption';
                description.textContent = block.alt;
                description.hidden = !block.alt.trim();
                card.appendChild(description);

                const bar = document.createElement('div');
                bar.className = 'review-image-bar';

                const caption = document.createElement('input');
                caption.type = 'text';
                caption.value = block.alt;
                caption.id = 'review-block-caption-' + index;
                caption.placeholder = reviewLabel('Nhập mô tả ảnh hoặc nguồn ảnh');
                const label = document.createElement('label');
                label.htmlFor = caption.id;
                label.textContent = reviewLabel('Mô tả ảnh / nguồn ảnh');
                caption.addEventListener('input', () => {
                    blocks[index].alt = caption.value.trim();
                    description.textContent = caption.value;
                    description.hidden = !blocks[index].alt;
                    img.alt = blocks[index].alt || 'Ảnh minh họa';
                    bodyField.value = serializeBlocks(blocks);
                });
                bar.append(label, caption);
                if (coverContent) {
                    const content = document.createElement('textarea');
                    content.id = 'review-block-content-' + index;
                    content.rows = 3;
                    content.placeholder = reviewLabel('Nhập nội dung…');
                    content.value = block.content;
                    const contentLabel = document.createElement('label');
                    contentLabel.htmlFor = content.id;
                    contentLabel.textContent = reviewLabel('Nhập nội dung');
                    content.addEventListener('input', () => {
                        block.content = content.value;
                        bodyField.value = serializeBlocks(blocks);
                    });
                    bar.append(contentLabel, content);
                }

                const delBtn = document.createElement('button');
                delBtn.type = 'button';
                delBtn.className = 'button action-delete';
                delBtn.textContent = reviewLabel('Gỡ ảnh');
                delBtn.title = reviewLabel('Xóa ảnh khỏi bài');
                delBtn.addEventListener('click', () => removeEditorImage(block.url));

                bar.appendChild(delBtn);
                card.appendChild(bar);
            } else {
                const toolbar = document.createElement('div');
                toolbar.className = 'review-cell-toolbar';
                const handle = document.createElement('button');
                handle.type = 'button';
                handle.className = 'button review-cell-handle';
                handle.textContent = 'Kéo đoạn văn';
                handle.setAttribute('aria-label', `${handle.textContent} ${index + 1}. Dùng phím mũi tên để đổi vị trí.`);
                const move = delta => {
                    const next = index + delta;
                    if (next >= 0 && next < blocks.length) moveBlock(index, next, true);
                };
                handle.addEventListener('keydown', event => {
                    if (!['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(event.key)) return;
                    event.preventDefault();
                    move(['ArrowUp', 'ArrowLeft'].includes(event.key) ? -1 : 1);
                });
                handle.addEventListener('pointerdown', event => startBlockDrag(event, index, card));
                toolbar.appendChild(handle);
                for (const [delta, label, title] of [[-1, '←', 'Về ô trước'], [1, '→', 'Sang ô sau']]) {
                    const button = document.createElement('button');
                    button.type = 'button';
                    button.className = 'button';
                    button.textContent = label;
                    button.title = title;
                    button.setAttribute('aria-label', title);
                    button.disabled = !blocks[index + delta];
                    button.addEventListener('click', () => move(delta));
                    toolbar.appendChild(button);
                }
                card.appendChild(toolbar);

                const textEl = document.createElement('textarea');
                textEl.className = 'review-text-block';
                textEl.rows = 4;
                textEl.setAttribute('aria-label', `Nội dung ô ${index + 1}`);
                textEl.placeholder = reviewLabel('Nhập nội dung…');
                textEl.value = block.value;
                textEl.addEventListener('input', () => {
                    block.value = textEl.value;
                    bodyField.value = serializeBlocks(blocks);
                });
                card.appendChild(textEl);
            }
            reviewBlocksEl.appendChild(card);
        });
        if (Number.isInteger(focusIndex)) {
            reviewBlocksEl.children[focusIndex]?.querySelector('.review-cell-handle')?.focus();
        }
        if (addText) reviewBlocksEl.lastElementChild?.querySelector('textarea')?.focus();
    }

    if (bodyField && reviewBlocksEl) {
        reviewPanel.querySelector('[data-review-add-text]')?.addEventListener('click', () => renderReviewBlocks(undefined, true));
        bodyField.addEventListener('input', () => renderReviewBlocks());
        renderReviewBlocks();
    }

    const multiBox = document.querySelector('[data-multi-image-editor]');
    if (multiBox && bodyField) {
        const picker = multiBox.querySelector('#multi-image-picker');
        const tray = multiBox.querySelector('[data-multi-image-tray]');
        const feedback = multiBox.querySelector('[data-multi-image-feedback]');
        const token = editor.querySelector('[name="__RequestVerificationToken"]')?.value ?? '';
        const uploadUrl = multiBox.dataset.uploadUrl;
        const coverInput = editor.elements.namedItem('CoverImageUrl');

        const insertImageAtCursor = (url) => {
            const snippet = `\n![Mô tả ảnh](${url})\n`;
            const start = bodyField.selectionStart ?? bodyField.value.length;
            const end = bodyField.selectionEnd ?? bodyField.value.length;
            bodyField.value = bodyField.value.slice(0, start) + snippet + bodyField.value.slice(end);
            bodyField.dispatchEvent(new Event('input', { bubbles: true }));
        };

        const addTrayTile = (url) => {
            const tile = document.createElement('div');
            tile.className = 'multi-image-tile';
            tile.dataset.imageUrl = url;
            tile.innerHTML = `<img src="${url}" alt="Ảnh đã tải" />`;
            const removeBtn = document.createElement('button');
            removeBtn.type = 'button';
            removeBtn.className = 'multi-image-remove';
            removeBtn.textContent = '×';
            removeBtn.title = 'Xóa ảnh này';
            removeBtn.addEventListener('click', () => removeEditorImage(url));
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
                    coverInput.dispatchEvent(new Event('input', { bubbles: true }));
                    feedback.textContent = reviewLabel('Đã chọn ảnh bìa bài viết.');
                    feedback.hidden = false;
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
                    studio?.reset();
                    wBodyField.value = data.body;
                    wBodyField.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (data.coverImageUrl && wCoverField && !wCoverField.value.trim()) {
                    chooseReviewCover?.(data.coverImageUrl);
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
    const reviewCoverEmpty = reviewCoverWrap?.querySelector('[data-review-cover-empty]');
    const reviewCoverRemove = reviewCoverWrap?.querySelector('[data-review-cover-remove]');
    const paperCover = document.querySelector('[data-paper-cover]');
    const paperCoverImg = paperCover?.querySelector('[data-paper-cover-img]');
    const paperAttachment = document.querySelector('[data-paper-attachment]');
    reviewCoverImg?.addEventListener('error', () => {
        reviewCoverImg.hidden = true;
        reviewCoverEmpty.hidden = false;
    });
    paperCoverImg?.addEventListener('error', () => { paperCover.hidden = true; });
    let objectUrl;
    let captionSource = source.value.trim();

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

        const url = source.value.trim();
        const remote = /^https?:\/\//i.test(url);
        const local = /^\/(?!\/)/.test(url) && !url.includes('\\');
        if (selected && !error) objectUrl = URL.createObjectURL(selected);

        const attachment = (objectUrl ? selected.name : local && url.startsWith('/uploads/projects/') ? url : '')
            .match(/\.(pdf|docx)$/i);
        const mediaSource = objectUrl || ((remote || local) ? url : '');
        const nextSource = attachment ? '' : mediaSource;
        clear.hidden = !(selected || nextSource);
        const currentCaptionSource = nextSource ? selected || url : '';
        if (currentCaptionSource !== captionSource) {
            const caption = projectForm.elements.namedItem('ImageCaption');
            if (caption) {
                const content = projectForm.elements.namedItem('ImageContent');
                caption.value = '';
                content.value = '';
                caption.dispatchEvent(new Event('input', { bubbles: true }));
                content.dispatchEvent(new Event('input', { bubbles: true }));
            }
            captionSource = currentCaptionSource;
        }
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
            reviewCoverImg.hidden = !nextSource;
            reviewCoverEmpty.hidden = Boolean(nextSource);
            if (nextSource) reviewCoverImg.src = nextSource;
            else reviewCoverImg.removeAttribute('src');
        }
        if (paperCoverImg && paperAttachment) {
            const paperImage = attachment ? '/images/robolab-favicon.png' : nextSource;
            paperCover.hidden = !paperImage;
            if (paperImage) paperCoverImg.src = paperImage;
            else paperCoverImg.removeAttribute('src');
            paperAttachment.hidden = card.hidden;
            if (attachment) {
                paperAttachment.href = card.href;
                paperAttachment.toggleAttribute('download', card.hasAttribute('download'));
                if (card.target) paperAttachment.target = card.target;
                else paperAttachment.removeAttribute('target');
                paperAttachment.rel = 'noopener';
                paperAttachment.textContent = card.target ? 'Mở PDF' : 'Tải Word (.docx)';
            } else {
                paperAttachment.removeAttribute('href');
            }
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
                    const initialCover = source.value.trim() ? null : urls[0];
                    if (initialCover) source.value = initialCover;
                    urls.forEach(u => {
                        if (tray) {
                            const item = document.createElement('div');
                            item.className = 'multi-image-tile';
                            item.dataset.imageUrl = u;
                            item.innerHTML = `<img src="${u}" alt="Ảnh dự án" />`;
                            const removeBtn = document.createElement('button');
                            removeBtn.type = 'button';
                            removeBtn.className = 'multi-image-remove';
                            removeBtn.textContent = '×';
                            removeBtn.title = 'Xóa ảnh này';
                            removeBtn.addEventListener('click', () => removeEditorImage(u));
                            item.appendChild(removeBtn);
                            const actions = document.createElement('div');
                            actions.className = 'multi-image-tile-actions';
                            const ins = document.createElement('button');
                            ins.type = 'button';
                            ins.className = 'button';
                            ins.textContent = '+ Chèn';
                            ins.addEventListener('click', () => {
                                targetField.value = (targetField.value ? targetField.value + '\n' : '') + `![](${u})`;
                                targetField.dispatchEvent(new Event('input', { bubbles: true }));
                            });
                            const cov = document.createElement('button');
                            cov.type = 'button';
                            cov.className = 'button';
                            cov.textContent = 'Ảnh bìa';
                            cov.addEventListener('click', () => {
                                chooseReviewCover?.(u);
                            });
                            actions.append(ins, cov);
                            item.appendChild(actions);
                            tray.appendChild(item);
                        }
                        if (u !== initialCover) {
                            targetField.value = (targetField.value ? targetField.value + '\n' : '') + `![](${u})`;
                        }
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
    function removeCover() {
        removeEditorImage(source.value.trim());
        file.focus();
    }
    clear.addEventListener('click', removeCover);
    reviewCoverRemove?.addEventListener('click', removeCover);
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

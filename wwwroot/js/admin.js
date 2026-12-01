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

    document.querySelectorAll('[data-preview-field]').forEach(output => {
        const field = editor.elements.namedItem(output.dataset.previewField);
        const refresh = () => {
            const hasValue = field.value.trim().length > 0;
            output.textContent = hasValue ? field.value : output.dataset.placeholder ?? '';
            output.hidden = !hasValue && !output.dataset.placeholder;
        };
        field.addEventListener('input', refresh);
        refresh();
    });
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
        placeholder.textContent = 'Thả tệp hoặc dán bằng Ctrl + V';
        if (nextSource) preview.src = nextSource;
        else preview.removeAttribute('src');
    }

    preview.addEventListener('error', () => {
        preview.hidden = true;
        placeholder.hidden = false;
        placeholder.textContent = 'Không thể xem trước ảnh này';
    });
    file.addEventListener('change', refreshPreview);
    source.addEventListener('change', refreshPreview);
    clear.addEventListener('click', () => {
        file.value = '';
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
        if (files.length > 1) {
            feedback.textContent = 'Đính kèm một tệp mỗi lần.';
            feedback.hidden = false;
            return;
        }
        file.files = files;
        refreshPreview();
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

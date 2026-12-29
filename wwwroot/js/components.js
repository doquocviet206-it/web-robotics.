(() => {
    // Update the period before the catalog form serializes the change.
    document.addEventListener('change', event => {
        const field = event.target;
        const filter = field.closest?.('.time-filter');
        if (!filter) return;
        const period = filter.querySelector('select[name="period"]');
        if (field.matches('input[type="date"]') && field.value) {
            period.value = 'custom';
        } else if (field === period && period.value !== 'custom') {
            for (const date of filter.querySelectorAll('input[type="date"]')) date.value = '';
        }
    }, true);

    // Broken remote URLs cannot be checked by ProjectCoverTagHelper.
    function checkCover(image) {
        const placeholder = image.dataset.projectCover;
        if (image.getAttribute('src') === placeholder) {
            image.classList.add('cover-placeholder');
        } else if (image.complete && !image.naturalWidth) {
            image.classList.add('cover-placeholder');
            image.src = placeholder;
        }
    }

    document.addEventListener('error', event => {
        if (event.target.matches?.('img[data-project-cover]')) checkCover(event.target);
    }, true);
    document.querySelectorAll('img[data-project-cover]').forEach(checkCover);

    const dialog = document.getElementById('confirm-action');
    const accept = dialog.querySelector('[data-accept]');
    let pending;
    let confirmed;
    dialog.querySelector('[data-cancel]').addEventListener('click', () => dialog.close());
    dialog.addEventListener('close', () => {
        pending?.submitter?.focus({ preventScroll: true });
        pending = null;
    });
    accept.addEventListener('click', () => {
        if (!pending) return;
        const { form, submitter } = pending;
        dialog.close();
        // Re-run native validation and preserve the submitter's name/value.
        confirmed = form;
        try { form.requestSubmit(submitter ?? undefined); }
        finally { confirmed = null; }
    });

    document.addEventListener('submit', event => {
        const form = event.target;
        if (event.defaultPrevented || form.method !== 'post') return;
        const submitter = event.submitter;
        const source = submitter?.hasAttribute('data-confirm') ? submitter : form;
        if (source.dataset.confirm && confirmed !== form) {
            event.preventDefault();
            pending = { form, submitter };
            dialog.querySelector('#confirm-message').textContent = source.dataset.confirm;
            accept.textContent = source.dataset.confirmLabel || 'Xác nhận';
            dialog.showModal();
            return;
        }
        if (form.getAttribute('aria-busy') === 'true') {
            event.preventDefault();
            return;
        }
        // Never disable the submitter. It may select a specific workflow or endpoint.
        if (submitter && !form.target && !submitter.formTarget) {
            queueMicrotask(() => {
                if (event.defaultPrevented) return;
                form.setAttribute('aria-busy', 'true');
                submitter.setAttribute('aria-busy', 'true');
                submitter.dataset.submitting = '';
            });
        }
    });
    document.querySelectorAll('form[data-confirm] button.action-delete:disabled')
        .forEach(button => { button.disabled = false; });
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('[data-submitting]').forEach(button => {
            button.form?.removeAttribute('aria-busy');
            button.removeAttribute('aria-busy');
            delete button.dataset.submitting;
        });
    });

    document.querySelectorAll('[data-copy-doi]').forEach(button => {
        const status = document.createElement('div');
        status.setAttribute('role', 'status');
        button.after(status);
        button.addEventListener('click', async () => {
            try {
                await navigator.clipboard.writeText(button.dataset.copyDoi);
                status.textContent = 'Đã sao chép mã DOI!';
            } catch {
                status.textContent = 'Không thể sao chép. Hãy chọn mã DOI phía trên.';
            }
        });
    });
})();

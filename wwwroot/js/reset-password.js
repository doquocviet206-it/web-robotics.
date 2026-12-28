(async () => {
    // The URL fragment never goes to the server or into access logs.
    const code = new URLSearchParams(location.hash.slice(1)).get('code');
    if (location.hash) history.replaceState(null, '', location.pathname);
    const form = document.getElementById('reset-password');
    if (!form) return;

    const field = form.elements.namedItem('code');
    const invalid = document.getElementById('invalid-link');
    if (code) field.value = code;
    if (!field.value) {
        invalid.hidden = false;
        return;
    }

    const status = document.getElementById('checking-link');
    status.hidden = false;
    try {
        // Never send autofilled password fields as part of this check.
        const body = new URLSearchParams({
            code: field.value,
            __RequestVerificationToken: form.elements.namedItem('__RequestVerificationToken').value
        });
        const response = await fetch(form.dataset.checkUrl, { method: 'POST', body });
        if (!response.ok) throw new Error('Link check failed');
        const result = await response.json();
        if (!result.valid) invalid.hidden = false;
        else if (result.otherAccount) document.getElementById('other-account').hidden = false;
        else form.hidden = false;
    } catch {
        document.getElementById('check-failed').hidden = false;
    } finally {
        status.hidden = true;
    }
})();

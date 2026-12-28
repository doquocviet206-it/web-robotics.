for (const group of document.querySelectorAll('[data-choice-field]')) {
    const select = group.querySelector('[data-choice-select]');
    const custom = group.querySelector('[data-choice-custom]');
    const input = custom.querySelector('input');
    function sync() {
        const active = select.value === '__other__';
        custom.hidden = !active;
        input.disabled = !active;
        input.required = active;
    }
    select.addEventListener('change', sync);
    sync();
}

(() => {
    const form = document.getElementById('bulk-delete');
    if (!form) return;

    const selectPage = document.getElementById('select-page');
    const count = document.getElementById('selection-count');
    const rows = Array.from(form.elements).filter(field => field.name === 'ids');
    const submit = form.querySelector('button[type="submit"]');

    function update() {
        const selected = rows.filter(row => row.checked).length;
        selectPage.checked = selected === rows.length;
        selectPage.indeterminate = selected > 0 && selected < rows.length;
        count.textContent = String(selected);
        submit.disabled = selected === 0;
    }

    for (const row of rows) {
        row.disabled = false;
        row.addEventListener('change', update);
    }
    selectPage.addEventListener('change', () => {
        for (const row of rows) row.checked = selectPage.checked;
        update();
    });
    window.addEventListener('pageshow', update);
    update();
    form.hidden = false;
})();

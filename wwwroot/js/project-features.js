(() => {
    const picker = document.querySelector('[data-feature-picker]');
    if (!picker) return;
    const search = picker.querySelector('[data-feature-search]');
    const options = picker.querySelector('.feature-option-list');
    const custom = picker.querySelector('#feature-other');
    const add = picker.querySelector('[data-add-feature]');
    const message = picker.querySelector('[data-feature-message]');
    const status = picker.querySelector('[data-feature-status]');
    const tags = picker.querySelector('[data-feature-tags]');
    const count = picker.querySelector('[data-feature-count]');
    const empty = picker.querySelector('[data-feature-empty]');
    const translate = text => window.robolabTranslate?.(text) ?? text;
    const key = value => value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()
        .replaceAll('đ', 'd').trim().replace(/\s+/g, ' ');
    const boxes = () => Array.from(options.querySelectorAll('input[name="selectedFeatures"]'));

    function filter() {
        const query = key(search.value);
        let found = false;
        for (const row of options.querySelectorAll('[data-feature-option]')) {
            row.hidden = !key(row.querySelector('input').value).includes(query);
            found ||= !row.hidden;
        }
        empty.hidden = found;
    }

    function render(focusIndex) {
        const picked = boxes().filter(box => box.checked);
        count.textContent = String(picked.length);
        tags.hidden = picked.length === 0;
        tags.replaceChildren(...picked.map((box, index) => {
            const tag = document.createElement('li');
            const label = document.createElement('span');
            label.textContent = box.value;
            label.setAttribute('translate', 'no');
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = '×';
            remove.setAttribute('aria-label', translate('Bỏ tính năng') + ' ' + box.value);
            remove.addEventListener('click', () => {
                box.checked = false;
                box.dispatchEvent(new Event('input', { bubbles: true }));
                render(index);
            });
            tag.append(label, remove);
            return tag;
        }));
        if (focusIndex != null)
            (tags.querySelectorAll('button')[Math.min(focusIndex, picked.length - 1)] ||
                picker.querySelector('summary')).focus();
    }

    add.addEventListener('click', () => {
        const names = custom.value.split(/\r?\n/).map(value => value.trim().replace(/\s+/g, ' ')).filter(Boolean);
        if (!names.length) {
            message.textContent = translate('Hãy nhập tên tính năng.');
            message.hidden = false;
            custom.focus();
            return;
        }
        if (names.some(name => name.length > 120)) {
            message.textContent = translate('Mỗi tên tính năng tối đa 120 ký tự.');
            message.hidden = false;
            custom.focus();
            return;
        }
        const existing = new Map(boxes().map(box => [key(box.value), box]));
        const selected = new Set(boxes().filter(box => box.checked).map(box => key(box.value)));
        for (const name of names) selected.add(key(name));
        if (selected.size > 50) {
            message.textContent = translate('Chọn tối đa 50 tính năng.');
            message.hidden = false;
            return;
        }
        for (const name of names) {
            const id = key(name);
            let box = existing.get(id);
            if (!box) {
                const row = document.createElement('label');
                row.dataset.featureOption = '';
                box = document.createElement('input');
                box.type = 'checkbox';
                box.name = 'selectedFeatures';
                box.value = name;
                const label = document.createElement('span');
                label.textContent = name;
                label.setAttribute('translate', 'no');
                row.append(box, label);
                options.append(row);
                existing.set(id, box);
            }
            box.checked = true;
        }
        custom.value = '';
        message.hidden = true;
        filter();
        render();
        custom.dispatchEvent(new Event('input', { bubbles: true }));
        custom.focus();
    });

    picker.addEventListener('change', event => {
        if (event.target.name === 'selectedFeatures') render();
    });
    search.addEventListener('input', filter);
    search.addEventListener('keydown', event => {
        if (event.key === 'Enter') event.preventDefault();
    });
    search.hidden = picker.querySelector('[data-feature-search-label]').hidden = false;
    add.hidden = status.hidden = false;
    render();
})();

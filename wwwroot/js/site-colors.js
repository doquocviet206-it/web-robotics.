(() => {
    const editor = document.querySelector('.site-colors');
    const preview = editor.querySelector('.preview-page');
    const modes = editor.querySelectorAll('[data-preview]');
    const color = id => document.getElementById(id).value;
    const override = name => editor.querySelector(`input[name="${name}"]`).value;

    function luminance(hex) {
        const [r, g, b] = hex.slice(1).match(/../g).map(pair => {
            const c = parseInt(pair, 16) / 255;
            return c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4;
        });
        return .2126 * r + .7152 * g + .0722 * b;
    }

    function render(mode) {
        const light = mode === 'light';
        const surface = light ? 'LightBackgroundColor' : 'DarkBackgroundColor';
        const background = color(surface);
        const card = light ? '#ffffff' : override('DarkCardColor') || '#03162c';
        const accent = color('AccentColor');
        const brightness = luminance(accent);
        const link = light && brightness > .14 ? 'color-mix(in srgb, var(--preview-accent) 43%, black)'
            : !light && brightness < .25 ? 'color-mix(in srgb, var(--preview-accent) 42%, white)' : accent;
        const text = light ? '#102940' : '#f1f5fc';
        preview.dataset.mode = mode;
        modes.forEach(button => button.setAttribute('aria-pressed', button.dataset.preview === mode));
        preview.style.setProperty('--preview-bg', background);
        preview.style.setProperty('--site-background', override(surface));
        preview.style.setProperty('--preview-card', card);
        preview.style.setProperty('--preview-text', text);
        preview.style.setProperty('--preview-accent', accent);
        preview.style.setProperty('--preview-ink', brightness > .179 ? '#000' : '#fff');
        preview.style.setProperty('--preview-link', override('AccentColor') ? link : light ? '#0961db' : '#49e7ff');
        editor.querySelector('.color-warning').hidden = [background, card].every(surface => {
            const ratio = (luminance(text) + .05) / (luminance(surface) + .05);
            return Math.max(ratio, 1 / ratio) >= 4.5;
        });
    }

    editor.querySelectorAll('.color-field').forEach(field => {
        const picker = field.querySelector('input[type=color]');
        const saved = field.querySelector('input[type=hidden]');
        const reset = field.querySelector('.color-reset');
        const choices = field.querySelectorAll('[data-color]');
        function select(value) {
            saved.value = value;
            picker.value = value || choices[0].dataset.color;
            reset.disabled = !value;
            choices.forEach(choice => choice.setAttribute('aria-pressed', choice.dataset.color === picker.value));
            render(field.dataset.mode || preview.dataset.mode);
        }
        choices.forEach(choice => choice.addEventListener('click', () => select(choice.dataset.color)));
        picker.addEventListener('input', () => select(picker.value));
        picker.addEventListener('change', () => select(picker.value));
        reset.addEventListener('click', () => {
            select('');
            choices[0].focus();
        });
    });
    modes.forEach(button => button.addEventListener('click', () => render(button.dataset.preview)));
    preview.querySelectorAll('[data-copy]').forEach(copy => {
        const field = document.getElementById(copy.dataset.copy);
        field.addEventListener('input', () => {
            copy.textContent = field.value.trim() || copy.dataset.default;
        });
    });
    render(document.documentElement.dataset.bsTheme);
})();

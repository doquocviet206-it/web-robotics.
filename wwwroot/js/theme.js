// Apply before first paint, including when navigating between public and account pages.
(() => {
    const root = document.documentElement;
    const attribute = root.hasAttribute('data-admin') ? 'adminTheme' : 'bsTheme';
    const key = 'robolab-theme';
    function apply(theme) {
        root.dataset[attribute] = theme === 'light' ? 'light' : 'dark';
        if (root.hasAttribute('data-workspace')) root.dataset.bsTheme = root.dataset[attribute];
    }

    try { apply(localStorage.getItem(key)); } catch { /* Use the layout default. */ }
    window.addEventListener('storage', event => {
        if (event.key === key) apply(event.newValue);
    });
    document.addEventListener('DOMContentLoaded', () => {
        document.getElementById('theme-toggle')?.addEventListener('click', () => {
            apply(root.dataset[attribute] === 'dark' ? 'light' : 'dark');
            try { localStorage.setItem(key, root.dataset[attribute]); } catch { /* Session only. */ }
        });
    });
})();

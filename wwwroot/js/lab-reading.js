(() => {
    const reader = document.querySelector('[data-reading-area]');
    if (!reader) return;
    const progress = document.createElement('div');
    progress.className = 'lab-reading-progress';
    progress.setAttribute('aria-hidden', 'true');
    const bar = document.createElement('span');
    progress.append(bar);
    document.body.append(progress);
    const expand = reader.querySelector('[data-reading-fullscreen]');
    const translate = text => window.robolabTranslate?.(text) ?? text;
    let pending = 0;

    function measure() {
        pending = 0;
        const rect = reader.getBoundingClientRect();
        const fullscreen = document.fullscreenElement === reader;
        const distance = fullscreen ? reader.scrollHeight - reader.clientHeight : reader.offsetHeight - innerHeight;
        const traveled = fullscreen ? reader.scrollTop : -rect.top;
        const fraction = distance > 0 ? Math.min(1, Math.max(0, traveled / distance)) : rect.top < 0 ? 1 : 0;
        bar.style.transform = 'scaleX(' + fraction + ')';
    }

    function schedule() { if (!pending) pending = requestAnimationFrame(measure); }
    window.addEventListener('scroll', schedule, { passive: true });
    window.addEventListener('resize', schedule);
    reader.addEventListener('scroll', schedule, { passive: true });
    if ('ResizeObserver' in window) new ResizeObserver(schedule).observe(reader);
    if (expand && document.fullscreenEnabled && reader.requestFullscreen) {
        expand.hidden = false;
        expand.addEventListener('click', async () => {
            try {
                if (document.fullscreenElement === reader) await document.exitFullscreen();
                else await reader.requestFullscreen();
            } catch {
                // Keep the normal reader usable when browser policy blocks fullscreen.
            }
        });
        document.addEventListener('fullscreenchange', () => {
            const active = document.fullscreenElement === reader;
            expand.setAttribute('aria-pressed', String(active));
            expand.textContent = translate(active ? 'Thoát toàn màn hình' : 'Đọc toàn màn hình');
            (active ? reader : document.body).append(progress);
            schedule();
        });
    }
    schedule();
})();

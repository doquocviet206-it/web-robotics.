const dialog = document.querySelector('.doc-reader');
const pages = dialog.querySelector('.reader-pages');
const tools = dialog.querySelector('.reader-tools');
const status = dialog.querySelector('.reader-status');
const select = tools.querySelector('select');
const prev = tools.querySelector('[data-prev]');
const next = tools.querySelector('[data-next]');
const minus = tools.querySelector('[data-minus]');
const plus = tools.querySelector('[data-plus]');
const fit = tools.querySelector('[data-fit]');
let session;
let zoom = 1;

function updatePage() {
    if (!pages.childElementCount) return;
    // Count the page occupying the top part of the reading area.
    let index = 0;
    while (index + 1 < pages.childElementCount &&
        pages.children[index + 1].offsetTop <= pages.scrollTop + 24) index++;
    select.selectedIndex = index;
    prev.disabled = index === 0;
    next.disabled = index === pages.childElementCount - 1;
}

function goTo(index) {
    const page = pages.children[index];
    if (page) pages.scrollTop = page.offsetTop - 12;
}

function resize(scale = zoom) {
    const current = pages.children[select.selectedIndex];
    if (!current) return;
    const position = (pages.scrollTop + 12 - current.offsetTop) / current.offsetHeight;
    zoom = scale;
    pages.style.setProperty('--zoom', zoom);
    const available = pages.clientWidth - 16;
    const height = pages.clientHeight - 24;
    for (const page of pages.children) {
        const ratio = Number(page.style.getPropertyValue('--ratio'));
        const width = Math.min(available, ratio > 1 ? height * ratio : 850);
        page.style.setProperty('--fit', Math.max(1, width) + 'px');
    }
    // Even on narrow screens the last slide can be scrolled to the top.
    pages.lastElementChild.style.marginBottom = Math.max(12, pages.clientHeight - pages.lastElementChild.offsetHeight - 12) + 'px';
    pages.scrollTop = current.offsetTop - 12 + position * current.offsetHeight;
    fit.textContent = Math.round(zoom * 100) + '%';
    minus.disabled = zoom <= .75;
    plus.disabled = zoom >= 3;
    updatePage();
}

pages.addEventListener('scroll', updatePage);
new ResizeObserver(() => { if (dialog.open) resize(); }).observe(pages);
prev.onclick = () => goTo(select.selectedIndex - 1);
next.onclick = () => goTo(select.selectedIndex + 1);
select.onchange = () => goTo(select.selectedIndex);
minus.onclick = () => resize(zoom - .25);
plus.onclick = () => resize(zoom + .25);
fit.onclick = () => resize(1);
dialog.addEventListener('keydown', event => {
    if (event.target === select || event.altKey || event.ctrlKey || event.metaKey) return;
    if (event.target === pages && pages.scrollWidth > pages.clientWidth) return;
    if (event.key === 'ArrowRight') goTo(select.selectedIndex + 1);
    if (event.key === 'ArrowLeft') goTo(select.selectedIndex - 1);
});

function showError() {
    status.textContent = 'Không thể hiển thị tài liệu. Hãy mở PDF trong thẻ mới.';
}

function addPage(page) {
    const canvas = document.createElement('canvas');
    const { width, height } = page.getViewport({ scale: 1 });
    canvas.style.setProperty('--ratio', width / height);
    canvas.setAttribute('role', 'img');
    canvas.setAttribute('aria-label', page.pageNumber);
    pages.append(canvas);
    select.add(new Option(page.pageNumber));
    return canvas;
}

// Keep high-resolution bitmaps only around the viewport, including when jumping pages.
function watchPages(pdfPages) {
    const pageStates = new Map();
    const observer = new IntersectionObserver(entries => {
        for (const { target: canvas, isIntersecting } of entries) {
            if (!canvas.isConnected) continue;
            const entry = pageStates.get(canvas);
            const { page } = entry;
            if (!isIntersecting) {
                entry.render?.cancel();
                entry.render = null;
                canvas.width = canvas.height = 1;
                page.cleanup();
                continue;
            }
            const base = page.getViewport({ scale: 1 });
            const viewport = page.getViewport({ scale: Math.min(2000 / base.width, 2800 / base.height) });
            canvas.width = Math.ceil(viewport.width);
            canvas.height = Math.ceil(viewport.height);
            const render = page.render({ canvas, viewport });
            entry.render = render;
            render.promise.catch(error => {
                if (canvas.isConnected && error.name !== 'RenderingCancelledException') showError();
            });
            // The accessible text is retained even when the bitmap is released.
            entry.text ??= page.getTextContent().then(({ items }) => {
                canvas.setAttribute('aria-label', items.map(item => item.str).join(' ') || page.pageNumber);
            }).catch(() => {});
        }
    }, { root: pages, rootMargin: '300px 0px' });
    for (const page of pdfPages) {
        const canvas = addPage(page);
        pageStates.set(canvas, { page });
        observer.observe(canvas);
    }
    return observer;
}

async function openReader(link) {
    const active = {};
    session = active;
    dialog.querySelector('#reader-title').textContent = link.closest('article').querySelector('h2').textContent
        .replace(/^Tải báo cáo /, 'Báo cáo ').replace(/^Tải slide /, 'Slide ').split(' · ')[0];
    dialog.querySelector('.reader-pdf').href = link.href;
    status.textContent = 'Đang mở tài liệu…';
    dialog.showModal();
    try {
        const pdfjs = await import('../lib/pdfjs/pdf.min.mjs');
        if (active !== session) return;
        pdfjs.GlobalWorkerOptions.workerSrc = new URL('../lib/pdfjs/pdf.worker.min.mjs', import.meta.url).href;
        active.task = pdfjs.getDocument({ url: link.href, useWasm: false });
        const pdf = await active.task.promise;
        const pdfPages = await Promise.all(Array.from({ length: pdf.numPages }, (_, i) => pdf.getPage(i + 1)));
        if (active !== session) return;
        active.observer = watchPages(pdfPages);
        tools.querySelector('[data-count]').textContent = '/ ' + pdf.numPages;
        status.textContent = '';
        tools.hidden = false;
        resize(1);
        pages.scrollTo(0, 0);
    } catch {
        if (active === session) showError();
    }
}

dialog.addEventListener('close', () => {
    if (dialog.open || !session) return;
    session.observer?.disconnect();
    session.task?.destroy();
    session = null;
    pages.replaceChildren();
    select.replaceChildren();
    tools.hidden = true;
});

for (const link of document.querySelectorAll('.doc-more')) {
    link.addEventListener('click', event => {
        if (!dialog.showModal || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        openReader(link);
    });
}

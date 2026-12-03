const projectList = document.querySelector('#home-projects');
if (projectList && projectList.children.length > 3) {
    const panel = projectList.parentElement;
    const motion = matchMedia('(prefers-reduced-motion: reduce)');
    let timer;
    let visible = false;

    function move(direction) {
        const stride = projectList.children[1].offsetTop - projectList.children[0].offsetTop;
        if (!stride) return;
        const last = projectList.children.length - 3;
        const current = Math.round(projectList.scrollTop / stride);
        const next = (current + direction + last + 1) % (last + 1);
        projectList.scrollTo({
            top: next * stride,
            behavior: motion.matches || Math.abs(next - current) > 1 ? 'instant' : 'smooth'
        });
    }

    function schedule(delay = 4000) {
        clearTimeout(timer);
        if (!visible || document.hidden || motion.matches ||
            projectList.matches(':hover, :focus-within')) return;
        timer = setTimeout(() => {
            move(1);
            schedule();
        }, delay);
    }

    for (const button of panel.querySelectorAll('[data-step]')) {
        button.hidden = false;
        button.addEventListener('click', () => {
            move(Number(button.dataset.step));
            schedule(3000);
        });
    }
    const refresh = () => schedule();
    projectList.addEventListener('pointerenter', refresh);
    projectList.addEventListener('pointerleave', refresh);
    projectList.addEventListener('focusin', refresh);
    projectList.addEventListener('focusout', () => queueMicrotask(refresh));
    document.addEventListener('visibilitychange', refresh);
    motion.addEventListener('change', refresh);
    new IntersectionObserver(([entry]) => {
        visible = entry.isIntersecting;
        refresh();
    }).observe(projectList);
}
// Electrical contacts in the portrait's native 620 × 670 coordinate space.
const lightningCanvas = document.querySelector('.robot-current');
if (lightningCanvas) {
    const ctx = lightningCanvas.getContext('2d');
    // Short gaps between the shoulder bearing and shell, neck cable and collar,
    // and lower chest fastener and exposed actuator (native image coordinates).
    const contacts = [
        [[170,408],[163,418],[169,436]],
        [[403,280],[398,297],[408,317]],
        [[556,474],[567,483],[577,495]],
        [[352,606],[332,617],[294,630]]
    ];
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const jitter = scale => (Math.random() - .5) * scale;
    function filament(points, roughness) {
        for (let pass = 0; pass < 3; pass++) {
            const next = [points[0]];
            for (let i = 1; i < points.length; i++) {
                const [x,y] = points[i-1], [u,v] = points[i];
                const bend = jitter(roughness);
                next.push([(x+u)/2-(v-y)*bend,(y+v)/2+(u-x)*bend], points[i]);
            }
            points = next;
        }
        const path = new Path2D();
        path.moveTo(...points[0]);
        points.slice(1).forEach(point => path.lineTo(...point));
        return path;
    }
    function stroke(path, color, width) {
        ctx.strokeStyle = color;
        ctx.lineWidth = width;
        ctx.stroke(path);
    }
    function discharge(route) {
        const trunk = filament(route,.52);
        ctx.shadowColor = '#687bff';
        ctx.shadowBlur = 13;
        stroke(trunk,'rgba(112,132,255,.48)',5);
        ctx.shadowBlur = 4;
        stroke(trunk,'#aabfff',2.8);
        stroke(trunk,'#fbfdff',1.35);
        ctx.shadowBlur = 1;
        const [x,y] = route[1];
        stroke(filament([[x,y],[x+8,y-2],[x+12,y-7]],.55),'#c6d3ff',.8);
    }

    let timer;
    let visible = false;

    function scheduleFault() {
        clearTimeout(timer);
        if (!ctx) return;
        ctx.clearRect(0,0,620,670);
        if (visible && !document.hidden && !reduced.matches) {
            timer = setTimeout(startFault, 1500 + Math.random() * 1500);
        }
    }

    function startFault() {
        const scale = Math.min(devicePixelRatio || 1,2) * lightningCanvas.clientWidth / 620;
        if (!scale) return scheduleFault();
        lightningCanvas.width = Math.round(620 * scale);
        lightningCanvas.height = Math.round(670 * scale);
        ctx.scale(scale,scale);
        ctx.lineJoin = ctx.lineCap = 'round';
        const available = contacts.slice();
        const routes = [];
        const count = Math.random() < .5 ? 2 : 3;
        while (routes.length < count) {
            const index = Math.floor(Math.random() * available.length);
            routes.push(available.splice(index, 1)[0]);
        }
        routes.forEach(discharge);
        timer = setTimeout(() => {
            ctx.clearRect(0,0,620,670);
            ctx.globalAlpha = .42;
            routes.forEach(discharge);
            ctx.globalAlpha = 1;
            timer = setTimeout(scheduleFault, 170);
        }, 130);
    }

    new IntersectionObserver(([entry]) => {
        visible = entry.isIntersecting;
        scheduleFault();
    }).observe(lightningCanvas);
    reduced.addEventListener('change',scheduleFault);
    document.addEventListener('visibilitychange',scheduleFault);
}

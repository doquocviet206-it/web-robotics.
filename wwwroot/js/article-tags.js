(() => {
    const input = document.querySelector('.article-tags input[name="tagsText"]');
    if (!input) return;
    const form = input.form;
    const selected = input.parentElement.querySelector('[data-selected-tags]');
    const suggestions = input.parentElement.querySelector('[data-suggested-tags]');
    const list = suggestions.querySelector('div');
    const translate = text => window.robolabTranslate?.(text) ?? text;
    const key = text => text.trim().normalize('NFC').toLowerCase().replace(/\s+/g, ' ');
    const tags = new Map();
    const saved = document.createElement('input');
    saved.type = 'hidden';
    saved.name = input.name;
    input.removeAttribute('name');
    input.parentElement.append(saved);
    input.placeholder = translate('Nhấn Enter hoặc dấu phẩy để thêm');

    function add(text) {
        const id = key(text);
        if (id && !tags.has(id)) tags.set(id, text.trim());
    }
    function sync() {
        const values = new Map(tags);
        for (const part of input.value.split(',')) {
            if (key(part) && !values.has(key(part))) values.set(key(part), part.trim());
        }
        saved.value = [...values.values()].join(', ');
        saved.dispatchEvent(new Event('input', { bubbles: true }));
    }
    function button(text, remove) {
        const el = document.createElement('button');
        el.type = 'button';
        el.textContent = remove ? text + '  ×' : '+ ' + text;
        el.setAttribute('aria-label', translate(remove ? 'Xóa từ khóa' : 'Thêm từ khóa') + ' ' + text);
        el.onclick = () => {
            if (remove) tags.delete(key(text));
            else add(text);
            commit();
            input.focus();
        };
        return el;
    }
    let candidates = [];
    function render() {
        selected.replaceChildren(...Array.from(tags.values(), text => button(text, true)));
        sync();
        showSuggestions();
    }
    function showSuggestions() {
        const options = candidates.filter(text => !tags.has(key(text))).slice(0, 6);
        list.replaceChildren(...options.map(text => button(text, false)));
        suggestions.hidden = !options.length;
    }
    function commit() {
        input.value.split(/[,\r\n]/).forEach(add);
        input.value = '';
        render();
    }
    input.addEventListener('keydown', event => {
        if (!event.isComposing && ['Enter', ','].includes(event.key)) {
            event.preventDefault();
            commit();
        }
    });
    input.addEventListener('input', event => {
        if (event.isComposing) return;
        if (input.value.includes(',')) commit();
        else sync();
    });
    input.addEventListener('compositionend', sync);
    input.addEventListener('blur', event => {
        if (input.value && !event.relatedTarget?.closest('.article-tags button')) commit();
    });

    // Match domain phrases, technical names and recurring phrases without sending drafts anywhere.
    const vocabulary = ['ROS 2','ROS','SLAM','LiDAR','AGV','AMR','IoT','AI','PID','PLC','Arduino',
        'Raspberry Pi','ESP32','OpenCV','Python','YOLO','Gazebo','Robot tự hành','Cánh tay robot',
        'Robot công nghiệp','Thị giác máy tính','Trí tuệ nhân tạo','Học máy','Học sâu','Tự động hóa',
        'Cảm biến','Xử lý ảnh','Điều khiển','Động học','Định vị','Dẫn đường','Nhận diện','Mô phỏng'];
    const stop = new Set('và là của trong cho một các những từ về với bằng để có khi sử dụng cách hướng dẫn bài viết này tìm hiểu được trên theo tại đến sẽ đã như và the of to for in with and a an'.split(' '));
    function suggest() {
        const scores = new Map();
        function read(value, weight) {
            const text = value.normalize('NFC').replace(/https?:\/\/\S+|<[^>]*>|\x60{3}[\s\S]*?\x60{3}/gi, ' ');
            const lower = ' ' + key(text.replace(/[^\p{L}\p{N}]+/gu, ' ')) + ' ';
            function score(term, points) {
                const id = key(term);
                const entry = scores.get(id) || { term, points: 0 };
                entry.points += points * weight;
                scores.set(id, entry);
            }
            for (const term of vocabulary) {
                if (lower.includes(' ' + key(term) + ' ')) score(term, 8);
            }
            for (const part of text.split(/[,;:.!?\n()/#]+/)) {
                const words = part.match(/[\p{L}\p{N}]+(?:-[\p{L}\p{N}]+)*/gu) || [];
                words.forEach((word, i) => {
                    if (stop.has(key(word)) || word.length > 36) return;
                    if (/^[A-Z][A-Z\d-]+$|[a-z][A-Z]|[a-zA-Z]\d/.test(word)) score(word, 4);
                    if (i && !stop.has(key(words[i-1])) && words[i-1].length <= 36 && !/^\d+$/.test(word))
                        score(words[i-1] + ' ' + word, 1);
                });
            }
        }
        read(form.elements.Title.value, 4);
        read(form.elements.ContentMarkdown.value.slice(0, 30000), 1);
        candidates = [];
        const known = new Set(vocabulary.map(key));
        for (const { term, points } of [...scores.values()].sort((a,b) => b.points - a.points)) {
            if (points < 3 || candidates.length === 20) break;
            const words = key(term).split(' ');
            if (candidates.some(other => {
                const phrase = ' ' + key(other) + ' ';
                return phrase.includes(' ' + key(term) + ' ') ||
                    (!known.has(key(term)) && words.some(word => phrase.includes(' ' + word + ' ')));
            })) continue;
            candidates.push(term);
        }
        showSuggestions();
    }
    let timer;
    for (const field of [form.elements.Title, form.elements.ContentMarkdown]) {
        field.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(suggest, 300);
        });
    }
    commit();
    suggest();
})();

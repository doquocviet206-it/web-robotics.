const picker = document.querySelector("[data-magazine-picker]");
if (picker) {
    const available = picker.querySelector("[data-available]");
    const order = picker.querySelector("[data-order]");
    const template = picker.querySelector("[data-entry]");
    const status = picker.querySelector("[data-order-status]");
    let dragged = null;

    function updateOrder() {
        const entries = [...order.children];
        entries.forEach(entry => {
            const name = entry.querySelector("span").textContent;
            entry.querySelector('[data-move="up"]').setAttribute("aria-label", `Đưa lên: ${name}`);
            entry.querySelector('[data-move="down"]').setAttribute("aria-label", `Đưa xuống: ${name}`);
            entry.querySelector("[data-remove]").setAttribute("aria-label", `Xóa: ${name}`);
        });
        status.textContent = entries.map(entry => entry.querySelector("span").textContent).join("; ");
    }

    picker.querySelector("[data-add]").addEventListener("click", () => {
        for (const option of [...available.selectedOptions]) {
            const entry = template.content.firstElementChild.cloneNode(true);
            entry.dataset.article = option.value;
            entry.querySelector("input").value = option.value;
            entry.querySelector("span").textContent = option.textContent;
            order.append(entry);
            option.selected = false;
            option.disabled = true;
            option.hidden = true;
        }
        updateOrder();
    });

    order.addEventListener("click", event => {
        const button = event.target.closest("button");
        const entry = button?.closest("[data-article]");
        if (!entry) return;

        if (button.hasAttribute("data-remove")) {
            const option = [...available.options].find(item => item.value === entry.dataset.article);
            option.disabled = false;
            option.hidden = false;
            const nextFocus = (entry.nextElementSibling || entry.previousElementSibling)?.querySelector("[data-remove]");
            entry.remove();
            (nextFocus || available).focus();
        } else if (button.dataset.move === "up" && entry.previousElementSibling) {
            entry.previousElementSibling.before(entry);
            button.focus();
        } else if (button.dataset.move === "down" && entry.nextElementSibling) {
            entry.nextElementSibling.after(entry);
            button.focus();
        }
        updateOrder();
    });

    order.addEventListener("dragstart", event => {
        dragged = event.target.closest("[data-article]");
        if (!dragged) return;
        dragged.classList.add("magazine-dragging");
        event.dataTransfer.effectAllowed = "move";
        event.dataTransfer.setData("text/plain", dragged.dataset.article);
    });
    order.addEventListener("dragover", event => {
        if (!dragged) return;
        event.preventDefault();
        event.dataTransfer.dropEffect = "move";
    });
    order.addEventListener("drop", event => {
        if (!dragged) return;
        event.preventDefault();
        const target = event.target.closest("[data-article]");
        if (target && target !== dragged) {
            const bounds = target.getBoundingClientRect();
            if (event.clientY < bounds.top + bounds.height / 2) target.before(dragged);
            else target.after(dragged);
        } else if (!target) {
            order.append(dragged);
        }
        updateOrder();
    });
    order.addEventListener("dragend", () => {
        dragged?.classList.remove("magazine-dragging");
        dragged = null;
    });
    updateOrder();
}

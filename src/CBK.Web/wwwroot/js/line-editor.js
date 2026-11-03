(() => {
    "use strict";

    function refresh(groupId) {
        const group = document.getElementById(groupId);
        if (!group) return;

        const rows = group.querySelectorAll("[data-entry-row]");
        const count = document.querySelector('[data-line-count="' + groupId + '"]');
        const total = document.querySelector('[data-quantity-total="' + groupId + '"]');

        if (count) count.textContent = String(rows.length);

        if (total) {
            let quantity = 0;
            rows.forEach(row => {
                const input = row.querySelector('input[name$=".Quantity"]');
                const value = Number(input?.value);
                if (Number.isFinite(value) && value > 0) quantity += value;
            });
            total.textContent = quantity.toLocaleString(undefined, { maximumFractionDigits: 3 });
        }
    }

    function addRow(groupId, templateId) {
        const group = document.getElementById(groupId);
        const template = document.getElementById(templateId);
        if (!group || !(template instanceof HTMLTemplateElement)) return;

        const index = Number(group.dataset.nextIndex || "0");
        const fragment = template.content.cloneNode(true);

        fragment.querySelectorAll("[name]").forEach(input => {
            input.name = input.name.replaceAll("__index__", String(index));
        });

        group.appendChild(fragment);
        group.dataset.nextIndex = String(index + 1);
        refresh(groupId);
    }

    document.addEventListener("click", event => {
        const add = event.target.closest("[data-add-line]");
        if (add) {
            addRow(add.dataset.addLine, add.dataset.rowTemplate);
            return;
        }

        const remove = event.target.closest("[data-remove-row]");
        if (remove) {
            const group = remove.closest("[data-line-group]");
            remove.closest("[data-entry-row]")?.remove();
            if (group) refresh(group.id);
        }
    });

    document.addEventListener("input", event => {
        const group = event.target.closest("[data-line-group]");
        if (group) refresh(group.id);
    });

    document.querySelectorAll("[data-add-line]").forEach(button => {
        addRow(button.dataset.addLine, button.dataset.rowTemplate);
    });
})();

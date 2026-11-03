(() => {
    "use strict";

    function refresh(group) {
        const groupId = group.id;
        const rows = group.querySelectorAll("[data-entry-row]");
        const count = document.querySelector('[data-line-count="' + groupId + '"]');
        const total = document.querySelector('[data-quantity-total="' + groupId + '"]');

        if (count) count.textContent = String(rows.length);
        if (total) {
            let quantity = 0;
            rows.forEach(row => {
                const value = Number(row.querySelector('input[name$=".Quantity"]')?.value);
                if (Number.isFinite(value) && value > 0) quantity += value;
            });
            total.textContent = quantity.toLocaleString(undefined, { maximumFractionDigits: 3 });
        }
    }

    function reindex(group) {
        group.querySelectorAll("[data-entry-row]").forEach((row, index) => {
            row.querySelectorAll("[name]").forEach(input => {
                input.name = input.name.replace(/Lines\[\d+\]/, "Lines[" + index + "]");
            });
        });
        refresh(group);
    }

    function addRow(groupId, templateId) {
        const group = document.getElementById(groupId);
        const template = document.getElementById(templateId);
        if (!group || !(template instanceof HTMLTemplateElement)) return;

        const index = group.querySelectorAll("[data-entry-row]").length;
        const fragment = template.content.cloneNode(true);
        fragment.querySelectorAll("[name]").forEach(input => {
            input.name = input.name.replace("__index__", String(index));
        });
        group.appendChild(fragment);
        refresh(group);
    }

    document.addEventListener("click", event => {
        if (!(event.target instanceof Element)) return;

        const add = event.target.closest("[data-add-line]");
        if (add) {
            addRow(add.dataset.addLine, add.dataset.rowTemplate);
            return;
        }

        const remove = event.target.closest("[data-remove-row]");
        if (!remove) return;

        const group = remove.closest("[data-line-group]");
        remove.closest("[data-entry-row]")?.remove();
        if (group) reindex(group);
    });

    document.addEventListener("input", event => {
        if (!(event.target instanceof Element)) return;
        const group = event.target.closest("[data-line-group]");
        if (group) refresh(group);
    });

    document.querySelectorAll("[data-add-line]").forEach(button => {
        const group = document.getElementById(button.dataset.addLine);
        if (group && !group.querySelector("[data-entry-row]"))
            addRow(button.dataset.addLine, button.dataset.rowTemplate);
        else if (group)
            refresh(group);
    });
})();

(() => {
    "use strict";

    function refresh(group) {
        const groupId = group.id;
        const rows = group.querySelectorAll("[data-entry-row]");
        const count = document.querySelector('[data-line-count="' + groupId + '"]');
        const total = document.querySelector('[data-quantity-total="' + groupId + '"]');

        if (count) count.textContent = String([...rows].filter(row =>
            [...row.querySelectorAll('input')].some(input => input.value.trim() !== '')).length);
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
        const itemCode = fragment.querySelector('input[name$=".ItemCode"]');
        group.appendChild(fragment);
        refresh(group);
        return itemCode;
    }

    document.addEventListener("click", event => {
        if (!(event.target instanceof Element)) return;

        const add = event.target.closest("[data-add-line]");
        if (add) {
            addRow(add.dataset.addLine, add.dataset.rowTemplate)?.focus({ preventScroll: true });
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

    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;
        form.querySelectorAll("[data-line-group]").forEach(group => {
            group.querySelectorAll("[data-entry-row]").forEach(row => {
                if ([...row.querySelectorAll("input")].every(input => input.value.trim() === ""))
                    row.remove();
            });
            reindex(group);
        });
    }, true);

    document.querySelectorAll("[data-add-line]").forEach(button => {
        const group = document.getElementById(button.dataset.addLine);
        group?.querySelectorAll("[data-entry-row]").forEach(row => {
            const quantity = row.querySelector('input[name$=".Quantity"]');
            if (quantity?.value === "0" &&
                [...row.querySelectorAll("input")].every(input => input === quantity || input.value.trim() === ""))
                quantity.value = "";
        });
        if (group && !group.querySelector("[data-entry-row]"))
            addRow(button.dataset.addLine, button.dataset.rowTemplate);
        else if (group)
            refresh(group);
    });

    const lookup = document.querySelector("[data-item-lookup]");
    if (lookup instanceof HTMLDialogElement) {
        function setItemDetails(row, name, unit) {
            const nameField = row.querySelector('input[name$=".ItemName"]');
            if (nameField) nameField.value = name;
            const nameDisplay = row.querySelector("[data-item-name]");
            if (nameDisplay) nameDisplay.textContent = name;
            const unitDisplay = row.querySelector("[data-item-unit]");
            if (unitDisplay) unitDisplay.textContent = unit;
        }
        const search = lookup.querySelector("[data-lookup-search]");
        const results = lookup.querySelector("[data-lookup-results]");
        const status = lookup.querySelector("[data-lookup-status]");
        let targetInput = null;
        let searchTimer;
        let currentRequest;

        async function searchItems() {
            currentRequest?.abort();
            currentRequest = new AbortController();
            const request = currentRequest;

            results.replaceChildren();
            status.textContent = "";
            try {
                const url = new URL(lookup.dataset.url, window.location.href);
                url.searchParams.set("q", search.value.trim());
                const location = lookup.dataset.locationSelector
                    ? document.querySelector(lookup.dataset.locationSelector) : null;
                if (lookup.dataset.locationSelector && (!location?.value || location.value === "0")) {
                    status.textContent = lookup.dataset.locationRequired;
                    return;
                }
                if (location?.value && location.value !== "0")
                    url.searchParams.set("locationId", location.value);
                const department = lookup.dataset.departmentSelector ? document.querySelector(lookup.dataset.departmentSelector) : null;
                if (department?.value) url.searchParams.set("branchDepartmentId", department.value);
                const response = await fetch(url, { signal: request.signal, credentials: "same-origin" });
                if (!response.ok) throw new Error("Lookup failed");

                const items = await response.json();
                if (request.signal.aborted || currentRequest !== request || !lookup.open) return;
                if (items.length === 0) {
                    status.textContent = lookup.dataset.empty;
                    return;
                }

                const isArabic = document.documentElement.lang.startsWith("ar");
                items.forEach(item => {
                    const row = document.createElement("tr");
                    const name = isArabic && item.arabicName ? item.arabicName : item.englishName;
                    const fullName = item.arabicName
                        ? item.englishName + " / " + item.arabicName : item.englishName;

                    const available = Number(item.availableStock);
                    const selectable = lookup.dataset.requireStock !== "true" ||
                        (Number.isFinite(available) && available > 0);
                    [item.code, fullName, item.unit,
                        Number.isFinite(available) ? available.toLocaleString(undefined,
                            { minimumFractionDigits: 3, maximumFractionDigits: 3 }) : "—"].forEach(value => {
                        const cell = document.createElement("td");
                        cell.textContent = value;
                        row.appendChild(cell);
                    });

                    if (selectable) {
                        row.classList.add("is-selectable");
                        row.tabIndex = 0;
                        row.setAttribute("role", "button");
                        row.setAttribute("aria-label", item.code + " " + name);
                    } else {
                        row.classList.add("is-unavailable");
                        row.setAttribute("aria-disabled", "true");
                    }
                    const selectItem = () => {
                        if (!selectable) return;
                        if (!targetInput || !targetInput.isConnected) return;

                        const group = targetInput.closest("[data-line-group]");
                        if (!group) return;
                        const duplicate = [...group.querySelectorAll('input[name$=".ItemCode"]')]
                            .some(input => input !== targetInput &&
                                input.value.trim().toUpperCase() === item.code.toUpperCase());
                        if (duplicate) {
                            status.textContent = lookup.dataset.duplicate;
                            return;
                        }

                        targetInput.value = item.code;
                        const selectedRow = targetInput.closest("[data-entry-row]");
                        if (!selectedRow) return;
                        setItemDetails(selectedRow, name, item.unit);
                        targetInput.dispatchEvent(new Event("input", { bubbles: true }));
                        lookup.close();
                        selectedRow.querySelector('input[name$=".Quantity"]')?.focus();
                    };
                    row.addEventListener("click", selectItem);
                    row.addEventListener("keydown", event => {
                        if (event.key !== "Enter" && event.key !== " ") return;
                        event.preventDefault();
                        selectItem();
                    });
                    results.appendChild(row);
                });
            } catch (error) {
                if (error.name !== "AbortError" && !request.signal.aborted &&
                    currentRequest === request && lookup.open)
                    status.textContent = lookup.dataset.error;
            }
        }

        document.addEventListener("click", event => {
            if (!(event.target instanceof Element)) return;
            const button = event.target.closest("[data-item-search]");
            if (!button) return;
            targetInput = button.closest("[data-entry-row]")?.querySelector('input[name$=".ItemCode"]');
            if (!targetInput) return;
            search.value = targetInput.value;
            lookup.showModal();
            search.focus();
            void searchItems();
        });

        async function fillItemDetails(input) {
            const row = input.closest("[data-entry-row]");
            const code = input.value.trim().toUpperCase();
            if (!row || !code) return;

            const url = new URL(lookup.dataset.url, window.location.href);
            url.searchParams.set("code", code);
            try {
                const response = await fetch(url, { credentials: "same-origin" });
                if (!response.ok) return;

                const [item] = await response.json();
                if (input.value.trim().toUpperCase() !== code || !row.isConnected) return;

                const isArabic = document.documentElement.lang.startsWith("ar");
                if (item)
                    setItemDetails(row, isArabic && item.arabicName ? item.arabicName : item.englishName, item.unit);
                else if (!row.querySelector('input[name$=".ItemName"]'))
                    setItemDetails(row, "", "");
            } catch {
                // Manual entry stays editable if the lookup request fails.
            }
        }

        document.addEventListener("focusout", event => {
            if (event.target instanceof HTMLInputElement &&
                event.target.matches('input[name$=".ItemCode"]'))
                void fillItemDetails(event.target);
        });

        document.querySelectorAll('input[name$=".ItemCode"]').forEach(input => {
            if (input.value.trim()) void fillItemDetails(input);
        });

        search.addEventListener("input", () => {
            clearTimeout(searchTimer);
            searchTimer = setTimeout(searchItems, 200);
        });

        if (lookup.dataset.locationSelector)
            document.querySelector(lookup.dataset.locationSelector)?.addEventListener("change", () => {
                if (lookup.open) void searchItems();
            });

        lookup.querySelector("[data-lookup-close]").addEventListener("click", () => lookup.close());
        lookup.addEventListener("close", () => {
            clearTimeout(searchTimer);
            currentRequest?.abort();
            currentRequest = null;
        });

        document.addEventListener("input", event => {
            if (!(event.target instanceof HTMLInputElement) ||
                !event.target.matches('input[name$=".ItemCode"]')) return;
            const row = event.target.closest("[data-entry-row]");
            if (row && !lookup.open) {
                setItemDetails(row, "", "");
            }
        });
    }

})();

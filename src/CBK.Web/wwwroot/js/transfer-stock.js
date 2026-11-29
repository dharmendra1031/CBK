(() => {
    "use strict";

    const form = document.querySelector("[data-transfer-stock-url]");
    if (!(form instanceof HTMLFormElement)) return;

    const group = form.querySelector("#transfer-lines");
    const submit = form.querySelector('button[type="submit"]');
    const branch = form.querySelector("#ToLocationId");
    const department = form.querySelector("#BranchDepartmentId");
    const departmentOptions = department ? [...department.options].slice(1) : [];
    function filterDepartments() {
        if (!branch || !department) return;
        const selected = department.value;
        department.replaceChildren(department.options[0], ...departmentOptions.filter(option =>
            option.dataset.branchId === branch.value));
        department.value = [...department.options].some(option => option.value === selected) ? selected : "0";
        refresh();
    }

    const timers = new WeakMap();
    const requests = new WeakMap();

    const format = value => value.toLocaleString(undefined, {
        minimumFractionDigits: 3,
        maximumFractionDigits: 3
    });

    const rows = () => [...group.querySelectorAll("[data-entry-row]")];
    const itemInput = row => row.querySelector('input[name$=".ItemCode"]');
    const qtyInput = row => row.querySelector('input[name$=".Quantity"]');
    const isUsed = row => Boolean(itemInput(row).value.trim() || qtyInput(row).value.trim());

    function validate(row) {
        const item = itemInput(row);
        const quantity = qtyInput(row);
        const message = row.querySelector("[data-stock-error]");

        if (!isUsed(row)) {
            message.textContent = "";
            quantity.removeAttribute("aria-invalid");
            return true;
        }

        let error = "";
        const available = Number(row.dataset.available);
        const requested = Number(quantity.value);

        if (!item.value.trim()) {
            error = form.dataset.stockItemRequired;
        } else if (row.dataset.stockStatus === "missing") {
            error = form.dataset.stockMissing;
        } else if (row.dataset.stockStatus === "failed") {
            error = form.dataset.stockUnavailable;
        } else if (row.dataset.stockStatus === "ready" &&
            (available <= 0 || (quantity.value && requested > available))) {
            error = form.dataset.stockInsufficient + " " + format(available);
        }

        message.textContent = error;
        if (error) quantity.setAttribute("aria-invalid", "true");
        else quantity.removeAttribute("aria-invalid");

        return !error && row.dataset.stockStatus === "ready" &&
            quantity.value.trim() !== "" && Number.isFinite(requested) && requested > 0;
    }

    function refresh() {
        const used = rows().filter(isUsed);
        if (submit) submit.disabled = !branch?.value || branch.value === "0" || !department?.value ||
            department.value === "0" || !used.length || used.some(row => !validate(row));
    }

    function reset(row) {
        clearTimeout(timers.get(row));
        requests.get(row)?.abort();
        row.dataset.stockStatus = "";
        delete row.dataset.available;
        row.querySelector("[data-available-stock]").textContent = "—";
        row.querySelector("[data-available-stock]").classList.add("is-pending");
        row.querySelector("[data-available-stock]").classList.remove("is-empty");
        qtyInput(row).removeAttribute("max");
        refresh();
    }

    async function loadStock(row, code) {
        const request = new AbortController();
        requests.set(row, request);
        row.dataset.stockStatus = "loading";
        const display = row.querySelector("[data-available-stock]");
        display.textContent = "…";
        display.classList.add("is-pending");
        refresh();

        try {
            const url = new URL(form.dataset.transferStockUrl, window.location.href);
            url.searchParams.set("code", code);
            const response = await fetch(url, { credentials: "same-origin", signal: request.signal });
            if (request.signal.aborted || !row.isConnected ||
                itemInput(row).value.trim().toUpperCase() !== code) return;

            if (response.status === 404) {
                row.dataset.stockStatus = "missing";
                display.textContent = "—";
            } else if (!response.ok) {
                throw new Error("Stock lookup failed");
            } else {
                const data = await response.json();
                if (request.signal.aborted || !row.isConnected ||
                    itemInput(row).value.trim().toUpperCase() !== code) return;
                const available = Number(data.available);
                if (!Number.isFinite(available)) throw new Error("Invalid stock value");
                row.dataset.available = String(available);
                row.dataset.stockStatus = "ready";
                display.textContent = format(available);
                display.classList.toggle("is-empty", available <= 0);
                display.classList.remove("is-pending");
                qtyInput(row).max = String(available);
            }
        } catch (error) {
            if (error.name === "AbortError" || !row.isConnected ||
                itemInput(row).value.trim().toUpperCase() !== code) return;
            row.dataset.stockStatus = "failed";
            display.textContent = "—";
        }
        refresh();
    }

    function schedule(row, immediate = false) {
        const code = itemInput(row).value.trim().toUpperCase();
        if (row.dataset.stockCode === code &&
            (row.dataset.stockStatus === "ready" || row.dataset.stockStatus === "loading")) return;

        reset(row);
        row.dataset.stockCode = code;
        if (!code) return;
        timers.set(row, setTimeout(() => void loadStock(row, code), immediate ? 0 : 180));
    }

    group.addEventListener("input", event => {
        const target = event.target;
        if (!(target instanceof HTMLInputElement)) return;
        const row = target.closest("[data-entry-row]");
        if (!row) return;
        if (target.name.endsWith(".ItemCode")) schedule(row);
        else if (target.name.endsWith(".Quantity")) refresh();
    });

    group.addEventListener("focusout", event => {
        const target = event.target;
        if (!(target instanceof HTMLInputElement) || !target.name.endsWith(".ItemCode")) return;
        const row = target.closest("[data-entry-row]");
        if (!row) return;
        const code = target.value.trim().toUpperCase();
        if (code && row.dataset.stockCode === code && row.dataset.stockStatus !== "ready")
            schedule(row, true);
    });

    form.addEventListener("submit", event => {
        refresh();
        if (submit?.disabled) {
            event.preventDefault();
            rows().find(row => isUsed(row) && !validate(row))?.querySelector('input[name$=".Quantity"]')?.focus();
        }
    });

    document.addEventListener("click", event => {
        if (event.target instanceof Element &&
            (event.target.closest('[data-add-line="transfer-lines"]') ||
             event.target.closest("#transfer-lines [data-remove-row]")))
            queueMicrotask(refresh);
    });

    branch?.addEventListener("change", filterDepartments);
    department?.addEventListener("change", refresh);
    filterDepartments();

    rows().forEach(row => {
        row.querySelector("[data-available-stock]").classList.add("is-pending");
        if (itemInput(row).value.trim()) schedule(row, true);
    });
    refresh();
})();
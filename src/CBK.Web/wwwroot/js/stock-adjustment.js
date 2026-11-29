(() => {
    "use strict";

    const form = document.querySelector("[data-adjustment-stock-url]");
    if (!(form instanceof HTMLFormElement)) return;

    const location = form.querySelector('[name="LocationId"]');
    const department = form.querySelector("#BranchDepartmentId");
    const departmentOptions = [...department.options].slice(1);
    function filterDepartments() {
        const selected = department.value;
        department.replaceChildren(department.options[0], ...departmentOptions.filter(option => option.dataset.branchId === location.value));
        department.value = [...department.options].some(option => option.value === selected) ? selected : "";
    }
    const lines = form.querySelector("#adjustment-lines");
    const submit = form.querySelector('button[type="submit"]');
    const requests = new WeakMap();
    const timers = new WeakMap();
    const format = number => number.toLocaleString(undefined, { maximumFractionDigits: 3 });

    function rows() {
        return [...lines.querySelectorAll("[data-entry-row]")];
    }

    function refresh() {
        let valid = true;
        let hasDifference = false;
        let hasLine = false;

        for (const row of rows()) {
            const item = row.querySelector('input[name$=".ItemCode"]');
            const count = row.querySelector('input[name$=".Quantity"]');
            const error = row.querySelector("[data-adjustment-error]");
            const diff = row.querySelector("[data-difference]");
            const used = item.value.trim() || count.value.trim();
            const system = Number(row.dataset.system);
            const counted = Number(count.value);
            let message = "";

            if (used) {
                hasLine = true;
                if (!location.value || location.value === "0") message = form.dataset.stockLocationRequired;
                else if (!item.value.trim()) message = form.dataset.stockItemRequired;
                else if (row.dataset.state === "missing") message = form.dataset.stockMissing;
                else if (row.dataset.state === "failed") message = form.dataset.stockFailed;
                else if (row.dataset.state !== "ready") valid = false;
                else if (!count.value.trim() || !Number.isFinite(counted) || counted < 0) message = form.dataset.stockCountRequired;
                else if (counted !== system) hasDifference = true;
            }

            diff.textContent = row.dataset.state === "ready" && count.value.trim() && !message
                ? format(counted - system) : "—";
            error.textContent = message;
            if (message) count.setAttribute("aria-invalid", "true");
            else count.removeAttribute("aria-invalid");
            if (message) valid = false;
        }

        submit.disabled = !valid || !hasLine || !hasDifference || (department.required && !department.value);
    }

    async function load(row) {
        requests.get(row)?.abort();
        clearTimeout(timers.get(row));
        delete row.dataset.system;
        row.querySelector("[data-expected-stock]").value = "";
        row.dataset.state = "loading";
        row.querySelector("[data-system-stock]").textContent = "…";
        const code = row.querySelector('input[name$=".ItemCode"]').value.trim().toUpperCase();
        if (!code || !location.value || location.value === "0") {
            row.dataset.state = "";
            row.querySelector("[data-system-stock]").textContent = "—";
            refresh();
            return;
        }

        const controller = new AbortController();
        requests.set(row, controller);
        try {
            const url = new URL(form.dataset.adjustmentStockUrl, window.location.href);
            url.searchParams.set("locationId", location.value);
            if (department.value) url.searchParams.set("branchDepartmentId", department.value);
            url.searchParams.set("code", code);
            const response = await fetch(url, { credentials: "same-origin", signal: controller.signal });
            if (!response.ok) throw new Error(response.status === 404 ? "missing" : "failed");
            const data = await response.json();
            if (controller.signal.aborted || !row.isConnected ||
                location.value !== url.searchParams.get("locationId") ||
                department.value !== (url.searchParams.get("branchDepartmentId") || "") ||
                row.querySelector('input[name$=".ItemCode"]').value.trim().toUpperCase() !== code) return;
            row.dataset.system = String(data.quantity);
            row.querySelector("[data-expected-stock]").value = String(data.quantity);
            row.dataset.state = "ready";
            row.querySelector("[data-system-stock]").textContent = format(Number(data.quantity));
        } catch (error) {
            if (controller.signal.aborted) return;
            row.dataset.state = error.message === "missing" ? "missing" : "failed";
            row.querySelector("[data-system-stock]").textContent = "—";
        }
        refresh();
    }

    lines.addEventListener("input", event => {
        const target = event.target;
        if (!(target instanceof HTMLInputElement)) return;
        const row = target.closest("[data-entry-row]");
        if (!row) return;
        if (target.name.endsWith(".ItemCode")) {
            requests.get(row)?.abort();
            delete row.dataset.system;
            row.dataset.state = "loading";
            row.querySelector("[data-expected-stock]").value = "";
            row.querySelector("[data-system-stock]").textContent = "…";
            clearTimeout(timers.get(row));
            timers.set(row, setTimeout(() => void load(row), 180));
        }
        refresh();
    });

    location.addEventListener("change", () => { filterDepartments(); rows().forEach(row => void load(row)); });
    department.addEventListener("change", () => rows().forEach(row => void load(row)));
    filterDepartments();
    document.addEventListener("click", event => {
        if (event.target instanceof Element &&
            (event.target.closest('[data-add-line="adjustment-lines"]') ||
             event.target.closest("#adjustment-lines [data-remove-row]")))
            queueMicrotask(refresh);
    });

    rows().forEach(row => {
        if (row.querySelector('input[name$=".ItemCode"]').value.trim()) void load(row);
    });
    refresh();
})();

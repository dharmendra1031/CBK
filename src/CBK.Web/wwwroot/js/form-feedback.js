(() => {
    const box = document.getElementById('app-feedback');
    const text = document.getElementById('app-feedback-text');
    const close = document.getElementById('app-feedback-close');
    for (const picker of document.querySelectorAll('[data-assignment-picker]')) {
        const options = [...picker.querySelectorAll('[data-assignment-option]')];
        const search = picker.querySelector('[data-assignment-search]');
        const count = picker.querySelector('[data-assignment-count]');
        const boxes = options.map(option => option.querySelector('input[type="checkbox"]'));
        const update = () => {
            count.textContent = boxes.filter(box => box.checked).length + ' / ' + boxes.length;
        };
        search.addEventListener('input', () => {
            const term = search.value.trim().toLowerCase();
            for (const option of options) option.hidden = !option.textContent.toLowerCase().includes(term);
        });
        search.addEventListener('keydown', event => {
            if (event.key === 'Enter') event.preventDefault();
        });
        picker.addEventListener('change', update);
        for (const [attribute, checked] of [['data-assignment-all', true], ['data-assignment-none', false]]) {
            picker.querySelector('[' + attribute + ']').addEventListener('click', () => {
                for (const checkbox of boxes) checkbox.checked = checked;
                update();
            });
        }
        update();
    }

    const role = document.querySelector('[data-access-role]');
    if (role) {
        const active = role.form.querySelector('#IsActive');
        const scopes = role.form.querySelectorAll('[data-access-scope]');
        function updateAccess() {
            for (const scope of scopes) {
                scope.hidden = scope.dataset.accessScope !== role.value;
                if (scope instanceof HTMLFieldSetElement) scope.disabled = scope.hidden;
            }
            if (role.value === 'DepartmentUser') active.checked = false;
            active.disabled = role.value === 'DepartmentUser';
        }
        role.addEventListener('change', updateAccess);
        updateAccess();
    }

    const stockLocation = document.querySelector('[data-stock-location]');
    const stockDepartment = document.querySelector('[data-stock-department]');
    if (stockLocation && stockDepartment) {
        const filterStockDepartments = window.createDependentSelectFilter(stockLocation, stockDepartment,
            (option, locationId) => !locationId || option.dataset.location === locationId);
        stockLocation.addEventListener('change', filterStockDepartments);
        filterStockDepartments();
    }

    const poDialog = document.querySelector('[data-po-lookup]');
    if (poDialog) {
        const search = poDialog.querySelector('[data-po-search]');
        const results = poDialog.querySelector('[data-po-results]');
        const status = poDialog.querySelector('[data-po-status]');
        let pending, request;
        async function loadOrders() {
            request?.abort();
            const current = new AbortController();
            request = current;
            results.replaceChildren();
            status.textContent = poDialog.dataset.loading;
            try {
                const url = new URL(poDialog.dataset.url, location.origin);
                url.searchParams.set('q', search.value.trim());
                const response = await fetch(url, { signal: current.signal, headers: { Accept: 'application/json' } });
                if (!response.ok) throw new Error('Lookup failed');
                const orders = await response.json();
                if (current.signal.aborted || request !== current) return;
                for (const order of orders) {
                    const row = results.insertRow();
                    for (const value of [order.number, order.supplier, order.date.slice(0, 10)]) {
                        row.insertCell().textContent = value;
                    }
                    const link = document.createElement('a');
                    const target = new URL(poDialog.dataset.loadUrl, location.origin);
                    target.searchParams.set('poNo', order.number);
                    link.href = target.href;
                    link.textContent = poDialog.dataset.select;
                    row.insertCell().append(link);
                }
                status.textContent = orders.length ? '' : poDialog.dataset.empty;
            } catch (error) {
                if (!current.signal.aborted) status.textContent = poDialog.dataset.error;
            }
        }
        document.querySelector('[data-po-open]').addEventListener('click', () => {
            search.value = '';
            poDialog.showModal();
            search.focus();
            loadOrders();
        });
        poDialog.querySelector('[data-po-close]').addEventListener('click', () => poDialog.close());
        poDialog.addEventListener('close', () => { clearTimeout(pending); request?.abort(); });
        search.addEventListener('input', () => {
            clearTimeout(pending);
            request?.abort();
            results.replaceChildren();
            status.textContent = poDialog.dataset.loading;
            pending = setTimeout(loadOrders, 200);
        });
    }

    let timer;
    let invalidShown = false;

    function notify(message, error = false, loading = false) {
        if (!box || !text || !message) return;
        text.textContent = message;
        box.classList.toggle('is-error', error);
        box.classList.toggle('is-loading', loading);
        box.setAttribute('role', error ? 'alert' : 'status');
        box.hidden = false;
        clearTimeout(timer);
        if (!error && !loading) timer = setTimeout(() => { box.hidden = true; }, 5000);
    }

    close?.addEventListener('click', () => { box.hidden = true; });
    if (box && !box.hidden) notify(text.textContent, box.classList.contains('is-error'));

    const validation = document.querySelector('.validation-summary-errors li, .field-validation-error:not(:empty)');
    if (validation) {
        notify(validation.textContent.trim(), true);
        document.querySelector('.input-validation-error, [aria-invalid="true"]')?.focus();
    }

    document.addEventListener('focusin', event => {
        const input = event.target;
        if (input instanceof HTMLInputElement && input.name.endsWith('.Quantity') &&
            !input.disabled && !input.readOnly) {
            input.select();
        }
    });

    if (document.activeElement === document.body) {
        const main = document.getElementById('main-content');
        const form = main?.querySelector('form[data-focus-quantity="true"]')
            ?? main?.querySelector('form[data-focus-on-load="true"]')
            ?? main?.querySelector('form.form, form.transaction-form');
        const fields = [...(form?.querySelectorAll('input, select, textarea') ?? [])]
            .filter(field => !field.disabled && !field.readOnly &&
                !['hidden', 'checkbox', 'radio', 'file', 'button', 'submit', 'reset'].includes(field.type) &&
                field.getClientRects().length > 0);
        const quantity = form?.dataset.focusQuantity === 'true'
            ? fields.find(field => field.name.endsWith('.Quantity') &&
                (!field.hasAttribute('max') || Number(field.max) > 0))
            : null;
        (quantity ?? fields[0])?.focus({ preventScroll: true });
    }

    document.addEventListener('invalid', event => {
        if (!event.target.closest('form') || invalidShown) return;
        invalidShown = true;
        notify(event.target.validationMessage, true);
        queueMicrotask(() => { invalidShown = false; });
    }, true);

    document.addEventListener('keydown', event => {
        if (event.defaultPrevented || event.key !== 'Enter' || event.isComposing || event.ctrlKey || event.altKey || event.shiftKey) return;
        const input = event.target;
        if (!(input instanceof HTMLInputElement || input instanceof HTMLSelectElement) || !input.closest('form.form, form.transaction-form')) return;
        if (input instanceof HTMLInputElement && ['hidden', 'submit', 'button', 'file'].includes(input.type)) return;
        if (input instanceof HTMLSelectElement && (!input.value || input.value === '0')) return;
        const fields = [...input.form.querySelectorAll('input, select, textarea')]
            .filter(field => !field.disabled && !field.readOnly && !['hidden', 'submit', 'button', 'file'].includes(field.type) && field.getClientRects().length > 0);
        const next = fields[fields.indexOf(input) + 1];
        const target = next ?? input.form.querySelector('button[type="submit"]');
        if (target) { event.preventDefault(); target.focus(); }
    });

    document.addEventListener('submit', event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || event.defaultPrevented) return;
        if (event.submitter?.formTarget === '_blank') return;
        if (form.dataset.submitting) { event.preventDefault(); return; }
        const confirmation = event.submitter?.dataset.confirm;
        if (confirmation && !window.confirm(confirmation)) { event.preventDefault(); return; }
        form.dataset.submitting = 'true';
        form.setAttribute('aria-busy', 'true');
        const button = event.submitter;
        if (button instanceof HTMLButtonElement) {
            if (button.name) {
                const value = document.createElement('input');
                value.type = 'hidden';
                value.name = button.name;
                value.value = button.value;
                value.dataset.feedbackSubmitter = 'true';
                form.append(value);
            }
            button.classList.add('is-loading');
            button.setAttribute('aria-disabled', 'true');
            button.disabled = true;
        }
        notify(form.method.toLowerCase() === 'get' ? (box?.dataset.loading || 'Loading results…') : (box?.dataset.processing || 'Please wait while your request is processed…'), false, true);
    });

    window.addEventListener('pageshow', event => {
        if (!event.persisted) return;
        document.querySelectorAll('form[data-submitting]').forEach(form => {
            delete form.dataset.submitting;
            form.removeAttribute('aria-busy');
        });
        document.querySelectorAll('button.is-loading').forEach(button => {
            button.disabled = false;
            button.classList.remove('is-loading');
            button.removeAttribute('aria-disabled');
        });
        document.querySelectorAll('input[data-feedback-submitter]').forEach(input => input.remove());
        if (box) box.hidden = true;
    });
})();

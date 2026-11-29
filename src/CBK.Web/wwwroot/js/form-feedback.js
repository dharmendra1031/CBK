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
        const placeholder = stockDepartment.options[0];
        const options = [...stockDepartment.options].slice(1);
        function filterStockDepartments() {
            const previous = stockDepartment.value;
            stockDepartment.replaceChildren(placeholder, ...options.filter(option =>
                !stockLocation.value || option.dataset.location === stockLocation.value));
            stockDepartment.value = [...stockDepartment.options].some(option => option.value === previous) ? previous : '';
        }
        stockLocation.addEventListener('change', filterStockDepartments);
        filterStockDepartments();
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

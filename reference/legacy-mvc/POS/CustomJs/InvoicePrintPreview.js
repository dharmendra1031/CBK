// Print existing invoice documents in the current tab without an intermediate preview modal.
(function (window, document) {
    'use strict';
    if (window.InvoicePrintPreview) return;
    var current = null, sequence = 0;
    var arabic = /^ar/i.test(document.documentElement.lang || '');
    function text(en, ar) { return arabic ? ar : en; }
    function parentPrinter() {
        try { if (window.parent !== window && window.parent.InvoicePrintPreview) return window.parent.InvoicePrintPreview; } catch (ignore) { }
        return null;
    }
    function close() {
        sequence++;
        if (!current) return;
        window.clearTimeout(current.timer);
        if (current.afterPrint) window.removeEventListener('afterprint', current.afterPrint);
        if (current.frame) {
            current.frame.onload = null;
            current.frame.remove();
        }
        if (current.objectUrl) URL.revokeObjectURL(current.objectUrl);
        current = null;
    }
    function failure(error, job) {
        if (current !== job) return;
        close();
        var message = error.message || text('Invoice could not be printed. Please retry.', 'تعذرت طباعة الفاتورة. يرجى المحاولة مرة أخرى.');
        if (window.swal) window.swal('', message, 'error');
        else window.alert(message);
    }
    function show(result, job) {
        if (current !== job) return;
        var frame = document.createElement('iframe');
        frame.title = 'Invoice print document'; frame.tabIndex = -1; frame.setAttribute('aria-hidden', 'true');
        // Keep the print document rendered, but outside the visible page. display:none can prevent PDF printing.
        frame.style.cssText = 'position:fixed;left:-10000px;top:0;width:800px;height:1000px;border:0;pointer-events:none;';
        job.frame = frame;
        job.afterPrint = function () { if (current === job && job.started) close(); };
        window.addEventListener('afterprint', job.afterPrint);
        frame.onload = function () {
            if (current !== job) return;
            var child = frame.contentWindow;
            try {
                child.addEventListener('afterprint', job.afterPrint);
                if (result.html !== undefined) {
                    // Existing HTML invoices also auto-print on load. Share one guard with those handlers.
                    var nativePrint = child.print;
                    child.print = function () {
                        if (current !== job || job.started) return;
                        job.started = true; nativePrint.call(child);
                    };
                }
                job.timer = window.setTimeout(function () {
                    if (current !== job || job.started) return;
                    try {
                        if (result.html === undefined) job.started = true;
                        child.focus(); child.print();
                    } catch (error) { failure(error, job); }
                }, 350);
            } catch (error) { failure(error, job); }
        };
        if (result.blob) {
            job.objectUrl = URL.createObjectURL(result.blob); frame.src = job.objectUrl;
        } else {
            var page = new DOMParser().parseFromString(result.html, 'text/html');
            var base = page.createElement('base'); base.href = result.url; page.head.insertBefore(base, page.head.firstChild);
            frame.srcdoc = '<!DOCTYPE html>' + page.documentElement.outerHTML;
        }
        document.body.appendChild(frame);
    }
    function request(action, method, body) {
        var parent = parentPrinter(); if (parent) return parent.submit(action, method, body);
        close();
        var job = { id: sequence, started: false }; current = job;
        var options = { method: method, credentials: 'same-origin' };
        if (body) options.body = body;
        return window.fetch(action, options).then(function (response) {
            if (!response.ok) throw new Error(text('Invoice could not be printed. Please refresh and retry. If approval expired, enter the reprint password again.', 'تعذرت طباعة الفاتورة. يرجى تحديث الصفحة والمحاولة مرة أخرى.'));
            var type = (response.headers.get('Content-Type') || '').toLowerCase();
            if (type.indexOf('application/pdf') >= 0) return response.blob().then(function (blob) { return { blob: blob }; });
            if (type.indexOf('text/html') >= 0) return response.text().then(function (html) { return { html: html, url: response.url || action }; });
            throw new Error(text('Invoice was not returned. Please check your login and try again.', 'لم يتم إرجاع الفاتورة. يرجى التحقق من تسجيل الدخول.'));
        }).then(function (result) { show(result, job); }).catch(function (error) { failure(error, job); });
    }
    function open(url) { return request(url, 'GET'); }
    function submitForm(form) {
        // Preserve all original fields and anti-forgery tokens. Each invoice is generated only once.
        return request(form.action, (form.method || 'POST').toUpperCase(), new FormData(form));
    }
    window.InvoicePrintPreview = { open: open, submit: request, submitForm: submitForm, close: close };
    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (form.matches && form.matches('form[data-invoice-print]')) {
            event.preventDefault();
            if (form.dataset.printBusy === 'true') return;
            form.dataset.printBusy = 'true';
            submitForm(form).then(function () { form.dataset.printBusy = 'false'; });
        }
    });
})(window, document);

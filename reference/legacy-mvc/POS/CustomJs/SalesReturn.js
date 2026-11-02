(function ($) {
    'use strict';

    var page = $('#salesReturnPage');
    if (!page.length) return;

    var isAdmin = page.data('is-admin') === 1 || page.data('is-admin') === '1';
    var language = String(page.data('language') || 'en').toLowerCase();
    var currentInvoice = null;
    var saving = false;
    var resolvedStoreCode = $.trim($('#txtStoreCode').val());
    var returnInfoRequest = null;

    function text(key, fallback) {
        return (window.salesReturnText && window.salesReturnText[key]) || fallback || key;
    }

    function number(value) {
        var parsed = parseFloat(value);
        return isNaN(parsed) ? 0 : parsed;
    }

    function fixed(value) {
        return number(value).toFixed(3);
    }

    function html(value) {
        return $('<div/>').text(value == null ? '' : value).html();
    }

    function focusField(selector, selectText) {
        var field = selector && selector.jquery ? selector : $(selector);
        field = field.filter(':visible:not(:disabled)').first();
        if (!field.length) return;
        setTimeout(function () {
            field.focus();
            if (selectText !== false && field.is('input[type="text"],input[type="number"],input:not([type]),textarea')) {
                try { field.select(); } catch (ignore) { }
            }
        }, 100);
    }

    function showMessage(message, icon, focusSelector) {
        var result;
        if (window.swal) {
            result = window.swal({
                text: message,
                icon: icon || 'info',
                button: 'OK',
                closeOnClickOutside: false
            });
        } else {
            window.alert(message);
            result = $.Deferred().resolve().promise();
        }

        if (focusSelector) {
            $.when(result).always(function () { focusField(focusSelector); });
        }
        return result;
    }

    function setBusy(button, busy, busyText) {
        var btn = $(button);
        if (!btn.data('normal-html')) btn.data('normal-html', btn.html());
        btn.prop('disabled', busy);
        btn.html(busy ? busyText : btn.data('normal-html'));
    }

    function clearInvoice() {
        currentInvoice = null;
        $('#txtOriginalDate').val('');
        $('#txtCustomerName').val('');
        $('#txtOriginalAmount').val('0.000');
        $('#txtRefundableAmount').val('0.000');
        $('#chkAllItems').prop('checked', false);
        $('#salesReturnBody').html(
            '<tr class="sr-empty-row"><td colspan="11">' + html(text('invoicePlaceholder')) + '</td></tr>'
        );
        calculateTotals();
    }

    function resetPage(keepStore) {
        clearInvoice();
        $('#txtOriginalInvoiceNo').val('');
        $('#txtApprovalPassword').val('');
        $('#ddlRefundMode').val('CASH');
        if (!keepStore && isAdmin) {
            $('#txtStoreCode, #txtStoreName, #txtReturnInvoiceNo').val('');
        }
        $('#txtOriginalPosNo').val($('#txtReturnPosNo').val() || '1');
        $('#txtOriginalInvoiceNo').focus();

    }

    function selectedStore() {
        return $.trim($('#txtStoreCode').val());
    }

    function refreshReturnInfo(showErrors, moveNext) {
        var storeCode = selectedStore();
        var returnPosNo = parseInt($('#txtReturnPosNo').val(), 10) || 0;

        if (!storeCode) {
            if (showErrors) showMessage(text('selectStore'), 'error', '#txtStoreCode');
            return $.Deferred().reject().promise();
        }

        if (returnInfoRequest && returnInfoRequest.readyState !== 4) returnInfoRequest.abort();

        returnInfoRequest = $.getJSON('/SalesReturn/GetReturnInfo', {
            storeCode: storeCode,
            returnPosNo: returnPosNo
        }).done(function (response) {
            if (!response || !response.success) {
                if (showErrors) showMessage((response && response.message) || 'Unable to load store information.', 'error', returnPosNo <= 0 ? '#txtReturnPosNo' : '#txtStoreCode');
                $('#txtStoreCode').val('');
                return;
            }
            $('#txtStoreCode').val(response.storeCode);
            $('#txtStoreName').val(response.storeName);
            $('#txtReturnPosNo').val(response.returnPosNo);
            $('#txtReturnInvoiceNo').val(response.nextInvoiceNo);
            resolvedStoreCode = $.trim(response.storeCode || '');
            if (!$('#txtOriginalPosNo').val()) $('#txtOriginalPosNo').val(response.returnPosNo);
            if (moveNext !== false) focusField('#txtOriginalPosNo');
        }).fail(function (xhr, status) {
            if (status === 'abort')
                return;
            if (showErrors) showMessage(xhr.responseText || 'Unable to load store information.', 'error', '#txtStoreCode');
        });

        return returnInfoRequest;
    }

    function loadOriginalInvoice() {
        var storeCode = selectedStore();
        var originalPosNo = parseInt($('#txtOriginalPosNo').val(), 10) || 0;
        var originalInvoiceNo = parseInt($('#txtOriginalInvoiceNo').val(), 10) || 0;

        if (!storeCode) {
            showMessage(text('selectStore'), 'error', '#txtStoreCode');
            return;
        }
        if (originalPosNo <= 0 || originalInvoiceNo <= 0) {
            showMessage(text('invalidOriginal'), 'error', originalPosNo <= 0 ? '#txtOriginalPosNo' : '#txtOriginalInvoiceNo');
            return;
        }

        setBusy('#btnLoadInvoice', true, text('loading'));
        $.getJSON('/SalesReturn/GetOriginalInvoice', {
            storeCode: storeCode,
            originalPosNo: originalPosNo,
            originalInvoiceNo: originalInvoiceNo
        }).done(function (response) {
            if (!response || !response.success) {
                clearInvoice();
                showMessage((response && response.message) || 'Invoice could not be loaded.', 'error', '#txtOriginalInvoiceNo');
                return;
            }
            currentInvoice = response.invoice;
            renderInvoice(currentInvoice);
            focusField($('#salesReturnBody .sr-return-qty:visible').first());
        }).fail(function (xhr) {
            clearInvoice();
            showMessage(xhr.responseText || 'Invoice could not be loaded.', 'error', '#txtOriginalInvoiceNo');
        }).always(function () {
            setBusy('#btnLoadInvoice', false, '');
        });
    }

    function renderInvoice(invoice) {
        $('#txtOriginalDate').val((invoice.InvoiceDate || '') + (invoice.InvoiceTime ? ' ' + invoice.InvoiceTime : ''));
        $('#txtCustomerName').val(invoice.CustomerName || 'Walk-In Customer');
        $('#txtOriginalAmount').val(fixed(invoice.InvoiceAmount));
        $('#txtRefundableAmount').val(fixed(invoice.RefundableAmount));

        var rows = invoice.Items || [];
        var body = $('#salesReturnBody').empty();

        if (!rows.length) {
            body.html('<tr class="sr-empty-row"><td colspan="11">' + html(text('invoicePlaceholder')) + '</td></tr>');
            return;
        }

        $.each(rows, function (index, item) {
            var name = language === 'arb' || language === 'ar'
                ? (item.ItemNameArb || item.ItemNameEng || item.Barcode)
                : (item.ItemNameEng || item.ItemNameArb || item.Barcode);
            var uom = language === 'arb' || language === 'ar'
                ? (item.UomNameArb || item.UomNameEng || '')
                : (item.UomNameEng || item.UomNameArb || '');

            var row = $('<tr/>')
                .attr('data-source-sno', item.SourceSno)
                .attr('data-balance', item.BalanceQty)
                .attr('data-rate', item.UnitPrice);

            row.append('<td><input type="checkbox" class="sr-item-check" /></td>');
            row.append('<td>' + html(item.SourceSno) + '</td>');
            row.append('<td>' + html(item.Barcode) + '</td>');
            row.append('<td class="sr-item-name">' + html(name) + '</td>');
            row.append('<td>' + html(uom) + '</td>');
            row.append('<td class="text-right">' + fixed(item.SoldQty) + '</td>');
            row.append('<td class="text-right">' + fixed(item.ReturnedQty) + '</td>');
            row.append('<td class="text-right sr-balance">' + fixed(item.BalanceQty) + '</td>');
            row.append('<td><input type="number" min="0" step="0.001" max="' + html(item.BalanceQty) + '" class="form-control form-control-sm sr-return-qty" value="0.000" /></td>');
            row.append('<td class="text-right sr-rate">' + fixed(item.UnitPrice) + '</td>');
            row.append('<td class="text-right font-weight-bold sr-line-total">0.000</td>');
            body.append(row);
        });

        calculateTotals();
    }

    function calculateTotals() {
        var qtyTotal = 0;
        var amountTotal = 0;

        $('#salesReturnBody tr[data-source-sno]').each(function () {
            var row = $(this);
            var qty = number(row.find('.sr-return-qty').val());
            var balance = number(row.data('balance'));
            var rate = number(row.data('rate'));

            if (qty < 0) qty = 0;
            if (qty > balance) qty = balance;

            if (qty > 0) {
                row.find('.sr-item-check').prop('checked', true);
                row.addClass('sr-selected');
            } else {
                row.find('.sr-item-check').prop('checked', false);
                row.removeClass('sr-selected');
            }

            var lineTotal = qty * rate;
            row.find('.sr-line-total').text(fixed(lineTotal));
            qtyTotal += qty;
            amountTotal += lineTotal;
        });

        $('#txtTotalReturnQty').val(fixed(qtyTotal));
        $('#txtRefundAmount').val(fixed(amountTotal));

        var itemChecks = $('.sr-item-check');
        $('#chkAllItems').prop('checked', itemChecks.length > 0 && itemChecks.filter(':checked').length === itemChecks.length);
    }

    function buildSaveData() {
        var data = {
            __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val(),
            StoreCode: selectedStore(),
            ReturnPosNo: parseInt($('#txtReturnPosNo').val(), 10) || 0,
            OriginalPosNo: parseInt($('#txtOriginalPosNo').val(), 10) || 0,
            OriginalInvoiceNo: parseInt($('#txtOriginalInvoiceNo').val(), 10) || 0,
            RefundMode: $('#ddlRefundMode').val(),
            ApprovalPassword: $('#txtApprovalPassword').val() || ''
        };

        var itemIndex = 0;
        $('#salesReturnBody tr[data-source-sno]').each(function () {
            var row = $(this);
            var qty = number(row.find('.sr-return-qty').val());
            if (qty <= 0) return;
            data['Items[' + itemIndex + '].SourceSno'] = parseInt(row.data('source-sno'), 10);
            data['Items[' + itemIndex + '].ReturnQty'] = fixed(qty);
            itemIndex++;
        });

        data._itemCount = itemIndex;
        return data;
    }

    function saveReturn() {
        if (saving) return;
        if (!currentInvoice) {
            showMessage(text('loadInvoiceFirst'), 'error', '#txtOriginalInvoiceNo');
            return;
        }

        if (!isAdmin && !$.trim($('#txtApprovalPassword').val())) {
            showMessage(language === 'arb' || language === 'ar'
                ? 'أدخل كلمة مرور مشرف المرتجع.'
                : 'Enter Supervisor Return Password.', 'error', '#txtApprovalPassword');
            return;
        }

        var data = buildSaveData();
        if (data._itemCount === 0) {
            showMessage(text('noItem'), 'error', $('#salesReturnBody .sr-return-qty:visible').first());
            return;
        }
        delete data._itemCount;

        var refundable = number($('#txtRefundableAmount').val());
        var refund = number($('#txtRefundAmount').val());
        if (refund > refundable + 0.005) {
            showMessage(text('quantityExceeded'), 'error', $('#salesReturnBody .sr-return-qty:visible').first());
            return;
        }

        if (!window.confirm(text('confirmSave'))) return;

       // var printWindow = window.open('about:blank', '_blank');
        saving = true;
        setBusy('#btnSaveReturn, #btnSaveReturnBottom', true, text('saving'));

        $.ajax({
            url: '/SalesReturn/Save',
            type: 'POST',
            data: data
        }).done(function (response) {
            if (!response || !response.success) {
                showMessage((response && response.message) || 'Sales return could not be saved.', 'error');
                return;
            }

            $('#txtReturnInvoiceNo').val(response.nextInvoiceNo || '');
            showMessage(response.message + ' Return Invoice: ' + response.returnInvoiceNo, 'success');

            //if (printWindow && response.printUrl) {
            //    printWindow.location = response.printUrl;
            //} else if (response.printUrl) {
            //    window.open(response.printUrl, '_blank');
            //}

            clearInvoice();
            $('#txtOriginalInvoiceNo').val('');
            $('#txtApprovalPassword').val('');


            //if (response.printUrl) {
            //    var invoiceWindow =
            //        window.open(response.printUrl, '_blank');

            //    if (!invoiceWindow) {
            //        window.location.assign(response.printUrl);
            //        return;
            //    }
            //}




            if (response.printUrl) {

                var printUrl =
                    response.printUrl +
                    (response.printUrl.indexOf('?') >= 0 ? '&' : '?') +
                    't=' + new Date().getTime();

                window.InvoicePrintPreview.open(printUrl);
            }
            $('#txtOriginalInvoiceNo').focus();
        }).fail(function (xhr) {
           // if (printWindow) printWindow.close();
            showMessage(xhr.responseText || 'Sales return could not be saved.', 'error');
        }).always(function () {
            saving = false;
            setBusy('#btnSaveReturn, #btnSaveReturnBottom', false, '');
        });
    }

    function searchStores() {
        var search = $.trim($('#txtStoreSearch').val());
        $('#storeSearchBody').html('<tr><td colspan="2" class="text-center">' + html(text('loading')) + '</td></tr>');

        $.getJSON('/SalesReturn/SearchStores', { search: search }).done(function (response) {
            var body = $('#storeSearchBody').empty();
            if (!response || !response.success) {
                showMessage((response && response.message) || 'Store search failed.', 'error');
                return;
            }

            var stores = response.stores || [];
            if (!stores.length) {
                body.html('<tr><td colspan="2" class="text-center text-muted">' + html(text('storeEmpty')) + '</td></tr>');
                return;
            }

            $.each(stores, function (_, store) {
                var row = $('<tr/>')
                    .attr('tabindex', '0')
                    .attr('data-code', store.storeCode)
                    .attr('data-name', store.storeName)
                    .append('<td>' + html(store.storeCode) + '</td>')
                    .append('<td>' + html(store.storeName) + '</td>');
                body.append(row);
            });
        }).fail(function (xhr) {
            showMessage(xhr.responseText || 'Store search failed.', 'error');
        });
    }

    function searchInvoices() {
        var storeCode = selectedStore();
        if (!storeCode) {
            showMessage(text('selectStore'), 'error');
            return;
        }

        var posNo = parseInt($('#txtInvoiceSearchPos').val(), 10) || '';
        var search = $.trim($('#txtInvoiceSearch').val());
        $('#invoiceSearchBody').html('<tr><td colspan="8" class="text-center">' + html(text('loading')) + '</td></tr>');

        $.getJSON('/SalesReturn/SearchInvoices', {
            storeCode: storeCode,
            posNo: posNo,
            search: search
        }).done(function (response) {
            var body = $('#invoiceSearchBody').empty();
            if (!response || !response.success) {
                showMessage((response && response.message) || 'Invoice search failed.', 'error');
                return;
            }

            var invoices = response.invoices || [];
            if (!invoices.length) {
                body.html('<tr><td colspan="8" class="text-center text-muted">' + html(text('invoiceEmpty')) + '</td></tr>');
                return;
            }

            $.each(invoices, function (_, invoice) {
                var row = $('<tr/>')
                    .attr('tabindex', '0')
                    .attr('data-pos', invoice.PosNo)
                    .attr('data-invoice', invoice.InvoiceNo);
                row.append('<td>' + html(invoice.PosNo) + '</td>');
                row.append('<td>' + html(invoice.InvoiceNo) + '</td>');
                row.append('<td>' + html(invoice.InvoiceDate) + '</td>');
                row.append('<td>' + html(invoice.CustomerName || '') + '</td>');
                row.append('<td>' + html(invoice.Cashier || '') + '</td>');
                row.append('<td class="text-right">' + fixed(invoice.InvoiceAmount) + '</td>');
                row.append('<td class="text-right">' + fixed(invoice.ReturnedAmount) + '</td>');
                row.append('<td class="text-right font-weight-bold">' + fixed(invoice.BalanceAmount) + '</td>');
                body.append(row);
            });
        }).fail(function (xhr) {
            showMessage(xhr.responseText || 'Invoice search failed.', 'error');
        });
    }


    $('#btnNewReturn').on('click', function (e) {
        e.preventDefault();


        window.location.reload();
    });

    //$('#btnNewReturn').on('click', function () { resetPage(true); });
    $('#btnLoadInvoice').on('click', loadOriginalInvoice);
    $('#btnSaveReturn, #btnSaveReturnBottom').on('click', saveReturn);

    $('#txtStoreCode').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            event.stopImmediatePropagation();
            clearInvoice();
            refreshReturnInfo(true, true);
        }
    }).on('input', function () {
        if ($.trim($(this).val()).toLowerCase() !== String(resolvedStoreCode || '').toLowerCase()) {
            $('#txtStoreName,#txtReturnInvoiceNo').val('');
            clearInvoice();
        }
    }).on('blur', function () {
        var code = selectedStore();
        if (code && (!$.trim($('#txtStoreName').val()) || code.toLowerCase() !== String(resolvedStoreCode || '').toLowerCase())) {
            refreshReturnInfo(true, false);
        }
    });

    $('#txtReturnPosNo').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            clearInvoice();
            refreshReturnInfo(true, true);
        }
    }).on('change', function () {
        clearInvoice();
        refreshReturnInfo(true, false);
        if (!$('#txtOriginalPosNo').val()) $('#txtOriginalPosNo').val($(this).val());
    });

    $('#txtOriginalPosNo').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            focusField('#txtOriginalInvoiceNo');
        }
    });

    $('#txtOriginalInvoiceNo').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            loadOriginalInvoice();
        }
    });

    $('#salesReturnBody').on('input change', '.sr-return-qty', function () {
        var input = $(this);
        var row = input.closest('tr');
        var qty = number(input.val());
        var balance = number(row.data('balance'));
        if (qty > balance) {
            input.val(fixed(balance));
            showMessage(text('quantityExceeded'), 'error', input);
        } else if (qty < 0) {
            input.val('0.000');
        }
        calculateTotals();
    });

    $('#salesReturnBody').on('keydown', '.sr-return-qty', function (event) {
        if (event.keyCode !== 13) return;
        event.preventDefault();
        var inputs = $('#salesReturnBody .sr-return-qty:visible');
        var index = inputs.index(this);
        if (index + 1 < inputs.length) focusField(inputs.eq(index + 1));
        else focusField('#ddlRefundMode', false);
    });

    $('#salesReturnBody').on('change', '.sr-item-check', function () {
        var row = $(this).closest('tr');
        var input = row.find('.sr-return-qty');
        if ($(this).is(':checked')) {
            if (number(input.val()) <= 0) input.val(fixed(Math.min(1, number(row.data('balance')))));
        } else {
            input.val('0.000');
        }
        calculateTotals();
    });

    $('#chkAllItems').on('change', function () {
        var checked = $(this).is(':checked');
        $('#salesReturnBody tr[data-source-sno]').each(function () {
            var row = $(this);
            row.find('.sr-item-check').prop('checked', checked);
            row.find('.sr-return-qty').val(checked ? fixed(Math.min(1, number(row.data('balance')))) : '0.000');
        });
        calculateTotals();
    });

    $('#btnStoreSearch').on('click', function () {
        $('#txtStoreSearch').val('');
        searchStores();
        $('#storeSearchModal')
            .off('shown.bs.modal.salesReturnStore')
            .one('shown.bs.modal.salesReturnStore', function () { focusField('#txtStoreSearch'); })
            .modal('show');
    });

    $('#txtStoreSearch').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            searchStores();
        }
    });

    function selectSalesReturnStore(row) {
        var selected = $(row);
        $('#txtStoreCode').val(selected.data('code'));
        $('#txtStoreName').val(selected.data('name'));
        resolvedStoreCode = $.trim(String(selected.data('code') || ''));
        clearInvoice();
        $('#storeSearchModal')
            .off('hidden.bs.modal.salesReturnStoreSelect')
            .one('hidden.bs.modal.salesReturnStoreSelect', function () { refreshReturnInfo(true, true); })
            .modal('hide');
    }

    $('#storeSearchBody').on('click', 'tr[data-code]', function () { selectSalesReturnStore(this); });
    $('#storeSearchBody').on('keydown', 'tr[data-code]', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            selectSalesReturnStore(this);
        }
    });

    $('#btnInvoiceSearch').on('click', function () {
        if (!selectedStore()) {
            showMessage(text('selectStore'), 'error', '#txtStoreCode');
            return;
        }
        $('#txtInvoiceSearchPos').val($('#txtOriginalPosNo').val() || '');
        $('#txtInvoiceSearch').val('');
        searchInvoices();
        $('#invoiceSearchModal')
            .off('shown.bs.modal.salesReturnInvoice')
            .one('shown.bs.modal.salesReturnInvoice', function () { focusField('#txtInvoiceSearch'); })
            .modal('show');
    });

    $('#btnRunInvoiceSearch').on('click', searchInvoices);
    $('#txtInvoiceSearchPos').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            focusField('#txtInvoiceSearch');
        }
    });
    $('#txtInvoiceSearch').on('keydown', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            searchInvoices();
        }
    });

    function selectSalesReturnInvoice(row) {
        var selected = $(row);
        $('#txtOriginalPosNo').val(selected.data('pos'));
        $('#txtOriginalInvoiceNo').val(selected.data('invoice'));
        $('#invoiceSearchModal')
            .off('hidden.bs.modal.salesReturnInvoiceSelect')
            .one('hidden.bs.modal.salesReturnInvoiceSelect', loadOriginalInvoice)
            .modal('hide');
    }

    $('#invoiceSearchBody').on('click', 'tr[data-invoice]', function () { selectSalesReturnInvoice(this); });
    $('#invoiceSearchBody').on('keydown', 'tr[data-invoice]', function (event) {
        if (event.keyCode === 13) {
            event.preventDefault();
            selectSalesReturnInvoice(this);
        }
    });

    if (selectedStore()) refreshReturnInfo(false);


})(jQuery);

(function ($, config) {
    'use strict';
    var mode, searchRequest, lookupRequest, generation = 0;
    function clearItem() {
        generation++;
        if (lookupRequest) lookupRequest.abort();
        $('#Barcode,#ItemName').val('');
        document.getElementById('Barcode').setCustomValidity('');
    }
    function applyStore(code, name) {
        if ($('#StoreCode').val() !== code) clearItem();
        $('#StoreCode').val(code); $('#StoreName').val(name); $('#purchaseFormStatus').text('');
    }
    function lookupItem() {
        var barcode = $('#Barcode').val().trim(), store = $('#StoreCode').val().trim(), current = ++generation;
        if (lookupRequest) lookupRequest.abort();
        $('#ItemName').val(''); document.getElementById('Barcode').setCustomValidity('');
        if (!barcode) return;
        lookupRequest = $.get(config.itemUrl, { storeCode:store, code:barcode, exact:true }).done(function (result) {
            if (current !== generation) return;
            if (result.success && result.data.length) { $('#ItemName').val(result.data[0].itemName); $('#purchaseFormStatus').text(''); }
            else { var error = result.message || config.invalidItem; $('#purchaseFormStatus').text(error); document.getElementById('Barcode').setCustomValidity(error); }
        }).fail(function (_, status) { if (status !== 'abort' && current === generation) $('#purchaseFormStatus').text(config.failed); });
    }
    $('#StoreCode').on('input', function () { $('#StoreName').val(''); clearItem(); }).on('blur', function () {
        var code = this.value.trim(); if (!code) return;
        $.get(config.resolveStoreUrl, { storeCode:code }).done(function (result) {
            if ($('#StoreCode').val().trim() !== code) return;
            if (result.success) applyStore(result.storeCode,result.storeName);
            else $('#purchaseFormStatus').text(result.message);
        }).fail(function () { $('#purchaseFormStatus').text(config.failed); });
    });
    $('#Barcode').on('input', function () { generation++; if (lookupRequest) lookupRequest.abort(); $('#ItemName').val(''); this.setCustomValidity(''); }).on('blur', lookupItem);
    function search() {
        if (searchRequest) searchRequest.abort();
        $('#purchaseSearchResults').empty(); $('#purchaseSearchStatus').text(config.loading);
        var requestedMode = mode;
        searchRequest = $.get(mode === 'store' ? config.storeUrl : config.itemUrl, {
            storeCode:$('#StoreCode').val().trim(), code:$('#purchaseSearchCode').val().trim(), name:$('#purchaseSearchName').val().trim()
        }).done(function (result) {
            if (mode !== requestedMode) return;
            if (!result.success) { $('#purchaseSearchStatus').text(result.message || config.failed); return; }
            $('#purchaseSearchStatus').text(result.data.length ? config.limit : config.empty);
            result.data.forEach(function (row) {
                var code = mode === 'store' ? row.storeCode : row.barcode, name = mode === 'store' ? row.storeName : row.itemName;
                var tr = $('<tr tabindex="0">').append($('<td>').text(code), $('<td>').text(name), $('<td>').text(mode === 'store' ? '' : row.unit + ' / ' + row.packing));
                function select() {
                    if (mode === 'store') applyStore(code,name);
                    else { generation++; if (lookupRequest) lookupRequest.abort(); $('#Barcode').val(code); $('#ItemName').val(name); document.getElementById('Barcode').setCustomValidity(''); $('#purchaseFormStatus').text(''); }
                    $('#purchaseSearchModal').modal('hide');
                }
                tr.on('click', select).on('keydown', function (event) { if (event.key === 'Enter') { event.preventDefault(); select(); } });
                $('#purchaseSearchResults').append(tr);
            });
        }).fail(function (_, status) { if (status !== 'abort') $('#purchaseSearchStatus').text(config.failed); });
    }
    function openSearch(kind) {
        if (kind === 'item' && !$('#StoreCode').val().trim()) { $('#purchaseFormStatus').text(config.chooseStore); return; }
        mode = kind; $('#purchaseSearchTitle').text(config[kind]); $('#purchaseSearchCode,#purchaseSearchName').val('');
        $('#purchaseSearchModal').modal('show'); search();
    }
    $('#searchPurchaseStore').on('click', function () { openSearch('store'); }); $('#searchPurchaseItem').on('click', function () { openSearch('item'); });
    $('#purchaseSearchNow').on('click', search);
    $('#purchaseSearchCode,#purchaseSearchName').on('keydown', function (event) { if (event.key === 'Enter') { event.preventDefault(); search(); } });
    $('#purchaseSearchModal').on('hidden.bs.modal', function () { if (searchRequest) searchRequest.abort(); });
    $(function () { $('#DateFrom,#DateTo').datepicker({format:'dd-mm-yyyy',language:'en',rtl:false,container:'#itemPurchaseForm',autoclose:true,todayHighlight:true,forceParse:false,startDate:'01-01-1753',endDate:'31-12-9998'}); });
    function parseDate(value) {
        var match = /^(\d{2})-(\d{2})-(\d{4})$/.exec(value); if (!match) return null;
        var day=+match[1], month=+match[2], year=+match[3], date=new Date(Date.UTC(year,month-1,day));
        return year>=1753 && year<=9998 && date.getUTCFullYear()===year && date.getUTCMonth()===month-1 && date.getUTCDate()===day ? date : null;
    }
    $('#DateFrom,#DateTo').on('input change changeDate', function () { document.getElementById('DateFrom').setCustomValidity(''); document.getElementById('DateTo').setCustomValidity(''); });
    $('#itemPurchaseForm').on('submit', function (event) {
        var from=document.getElementById('DateFrom'), to=document.getElementById('DateTo'), start=parseDate(from.value), end=parseDate(to.value);
        from.setCustomValidity(start ? '' : config.date); to.setCustomValidity(!end ? config.date : start && end<start ? config.range : '');
        if (!this.checkValidity()) { event.preventDefault(); this.reportValidity(); }
    });
})(jQuery, window.itemPurchaseConfig);

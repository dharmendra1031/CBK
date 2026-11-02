
let currentPurchaseRow = null;
const PURCHASE_RETURN_MIN_ROWS = 5;
let purchaseReturnResolvedStoreCode = '';
let purchaseReturnResolvedSupplierCode = '';
let purchaseReturnNextNoRequest = null;
let purchaseReturnEditLoadRequest = null;
let purchaseReturnTransactionSearchRequest = null;
let purchaseReturnSourceSearchRequest = null;
let purchaseReturnLoadedExisting = false;

function purchaseReturnFocus(selector, selectText) {
    let $field = selector && selector.jquery ? selector : $(selector);
    $field = $field.filter(':visible:not(:disabled)').first();
    if (!$field.length) return;

    setTimeout(function () {
        $field.focus();
        if (selectText !== false && $field.is('input[type="text"],input[type="number"],input:not([type]),textarea')) {
            try { $field.select(); } catch (ignore) { }
        }
    }, 100);
}

function purchaseReturnText(english, arabic) {
    let language = String($('#hdnLanguage').val() || 'en').toLowerCase();
    return language === 'arb' || language === 'ar' || language.indexOf('ar-') === 0 ? arabic : english;
}

function purchaseReturnAlert(message, fieldSelector) {
    return swal({
        text: message,
        icon: 'error',
        button: 'OK',
        closeOnClickOutside: false
    }).then(function () {
        if (fieldSelector) purchaseReturnFocus(fieldSelector);
    });
}

function setPurchaseReturnScreenMode(mode) {
    mode = String(mode || 'New');
    $('#hdnTrantype').val(mode);

    let normalized = mode.toLowerCase();
    if (normalized === 'view') {
        $('#btnSave').prop('disabled', true);
        $('#btnEdit').prop('disabled', false);
        return;
    }

    if (normalized === 'edit') {
        $('#btnSave').prop('disabled', false);
        $('#btnEdit').prop('disabled', true);
        return;
    }

    $('#btnSave').prop('disabled', false);
    $('#btnEdit').prop('disabled', true);
}

function initPurchase() {
    today();
    $("#txtInvDate").val(today());
    $("#txtTransactionDate").val(today());
    addRows(Math.max(0, PURCHASE_RETURN_MIN_ROWS - $("#PurchaseTable tbody tr").length));
    bindEvents();
    purchaseReturnLoadedExisting = false;
    setPurchaseReturnScreenMode('New');

    if (getSelectedStoreCode() && $.trim($('#txtStoreName').val())) {
        purchaseReturnResolvedStoreCode = getSelectedStoreCode();
        BindMaxInvoiceNo(function () {
            purchaseReturnFocus('#txtSuppCode');
        });
    } else {
        $('#txtTransNo').val('');
        purchaseReturnFocus('#txtStoreCode');
    }
}

function getSelectedStoreCode() {
    return $.trim($('#txtStoreCode').val());
}

function ensureStoreSelected(showMessage) {
    let storeCode = getSelectedStoreCode();
    let storeName = $.trim($('#txtStoreName').val());
    let language = $('#hdnLanguage').val();

    if (storeCode && storeName) {
        return true;
    }

    if (showMessage !== false) {
        purchaseReturnAlert(language === 'arb' ? 'الرجاء اختيار المخزن' : 'Please select Store.', '#txtStoreCode');
    }
    return false;
}

function clearPurchaseGridForStoreChange() {
    $('#PurchaseTable tbody tr').each(function () {
        $(this).find('input').val('');
    });
    $('#txtDiscAmt,#txtDiscPer,#txtFreeAmt,#txtFreePer,#txtNetTotalCost,#txtNetTotalSale').val('0.000');
}

function bindStoreByCode(moveNext) {
    let storeCode = getSelectedStoreCode();
    let language = $('#hdnLanguage').val();

    if (!storeCode) {
        $('#txtStoreName,#txtTransNo').val('');
        purchaseReturnResolvedStoreCode = '';
        purchaseReturnAlert(language === 'arb' ? 'أدخل رمز المخزن' : 'Please enter Store Code.', '#txtStoreCode');
        return;
    }

    $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/GetStoreByCode',
        data: { storeCode: storeCode },
        dataType: 'json',
        cache: false
    }).done(function (res) {
        if (!res || res.success !== true) {
            $('#txtStoreCode,#txtStoreName,#txtTransNo').val('');
            $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo,#hdnSourcePurchaseTransNo').val('');
            purchaseReturnResolvedStoreCode = '';
            purchaseReturnResolvedSupplierCode = '';
            purchaseReturnLoadedExisting = false;
            setPurchaseReturnScreenMode('New');
            clearPurchaseGridForStoreChange();
            purchaseReturnAlert(res && res.message ? res.message : (language === 'arb' ? 'المخزن غير موجود' : 'Store not found.'), '#txtStoreCode');
            return;
        }

        let newCode = $.trim(res.storeCode || '');
        let changed = purchaseReturnResolvedStoreCode &&
            purchaseReturnResolvedStoreCode.toLowerCase() !== newCode.toLowerCase();

        $('#txtStoreCode').val(newCode);
        $('#txtStoreName').val(res.storeName || '');
        purchaseReturnResolvedStoreCode = newCode;

        if (changed) {
            $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo,#hdnSourcePurchaseTransNo').val('');
            purchaseReturnResolvedSupplierCode = '';
            purchaseReturnLoadedExisting = false;
            setPurchaseReturnScreenMode('New');
            clearPurchaseGridForStoreChange();
        }

        BindMaxInvoiceNo(function (ok) {
            if (moveNext !== false) purchaseReturnFocus(ok === false ? '#txtStoreCode' : '#txtSuppCode');
        });
    }).fail(function () {
        $('#txtStoreName,#txtTransNo').val('');
        $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo,#hdnSourcePurchaseTransNo').val('');
        purchaseReturnResolvedStoreCode = '';
        purchaseReturnResolvedSupplierCode = '';
        purchaseReturnLoadedExisting = false;
        setPurchaseReturnScreenMode('New');
        clearPurchaseGridForStoreChange();
        purchaseReturnAlert(language === 'arb' ? 'تعذر تحميل بيانات المخزن' : 'Unable to bind Store.', '#txtStoreCode');
    });
}

function openPurchaseReturnStoreModal() {
    $('#txtPurchaseReturnStoreSearchCode,#txtPurchaseReturnStoreSearchName').val('');
    $('#PurchaseReturnStoreTable tbody').html('<tr><td colspan="2" class="text-center">' + purchaseReturnText('Loading...', 'جار التحميل...') + '</td></tr>');
    searchPurchaseReturnStores(false);

    $('#PurchaseReturnStoreModal')
        .off('shown.bs.modal.purchaseReturnStore')
        .one('shown.bs.modal.purchaseReturnStore', function () {
            purchaseReturnFocus('#txtPurchaseReturnStoreSearchCode');
        })
        .modal('show');
}

function searchPurchaseReturnStores(focusFirstRow) {
    $.getJSON('/PurchaseReturn/SearchStores', {
        code: $.trim($('#txtPurchaseReturnStoreSearchCode').val()),
        name: $.trim($('#txtPurchaseReturnStoreSearchName').val())
    }).done(function (res) {
        let $body = $('#PurchaseReturnStoreTable tbody').empty();
        if (!res || res.success !== true) {
            $body.html('<tr><td colspan="2" class="text-center text-danger">' +
                $('<div>').text(res && res.message ? res.message : 'Unable to load stores.').html() + '</td></tr>');
            return;
        }

        let stores = res.stores || [];
        if (!stores.length) {
            $body.html('<tr><td colspan="2" class="text-center">' + purchaseReturnText('Record Not Found', 'السجل غير موجود') + '</td></tr>');
            return;
        }

        $.each(stores, function (_, store) {
            $('<tr class="purchase-return-store-row text-center" tabindex="0">')
                .attr('data-code', store.storeCode)
                .attr('data-name', store.storeName)
                .append($('<td>').text(store.storeCode))
                .append($('<td>').text(store.storeName))
                .appendTo($body);
        });

        if (focusFirstRow === true) purchaseReturnFocus($body.find('.purchase-return-store-row:first'), false);
    }).fail(function () {
        $('#PurchaseReturnStoreTable tbody').html('<tr><td colspan="2" class="text-center text-danger">' + purchaseReturnText('Unable to load stores.', 'تعذر تحميل المخازن.') + '</td></tr>');
    });
}

function selectPurchaseReturnStore($row) {
    let newCode = $.trim(String($row.data('code') || ''));
    let newName = $.trim(String($row.data('name') || ''));
    let oldCode = $.trim(purchaseReturnResolvedStoreCode || $('#txtStoreCode').val());
    let changed = oldCode && oldCode.toLowerCase() !== newCode.toLowerCase();

    $('#txtStoreCode').val(newCode);
    $('#txtStoreName').val(newName);
    purchaseReturnResolvedStoreCode = newCode;

    if (changed) {
        $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo,#hdnSourcePurchaseTransNo').val('');
        purchaseReturnLoadedExisting = false;
        setPurchaseReturnScreenMode('New');
        clearPurchaseGridForStoreChange();
    }

    $('#PurchaseReturnStoreModal')
        .off('hidden.bs.modal.purchaseReturnStoreSelect')
        .one('hidden.bs.modal.purchaseReturnStoreSelect', function () {
            BindMaxInvoiceNo(function (ok) {
                purchaseReturnFocus(ok === false ? '#txtStoreCode' : '#txtSuppCode');
            });
        })
        .modal('hide');
}

$(document).off('click.purchaseReturnStore', '#btnBindStore')
    .on('click.purchaseReturnStore', '#btnBindStore', function (e) {
        e.preventDefault();
        openPurchaseReturnStoreModal();
    });

$(document).off('click.purchaseReturnStoreSearch', '#btnPurchaseReturnStoreSearch')
    .on('click.purchaseReturnStoreSearch', '#btnPurchaseReturnStoreSearch', function () {
        searchPurchaseReturnStores(false);
    });

$(document).on('keydown', '#txtPurchaseReturnStoreSearchCode,#txtPurchaseReturnStoreSearchName', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        e.stopImmediatePropagation();
        searchPurchaseReturnStores(true);
    }
});

$(document).on('dblclick', '.purchase-return-store-row', function () {
    selectPurchaseReturnStore($(this));
});

$(document).on('keydown', '.purchase-return-store-row', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        selectPurchaseReturnStore($(this));
    }
});

$(document).off('keydown.purchaseReturnStoreCode', '#txtStoreCode')
    .on('keydown.purchaseReturnStoreCode', '#txtStoreCode', function (e) {
        if (e.key === 'Enter' || e.which === 13) {
            e.preventDefault();
            e.stopImmediatePropagation();
            bindStoreByCode(true);
        }
    });

$(document).off('blur.purchaseReturnStoreCode', '#txtStoreCode')
    .on('blur.purchaseReturnStoreCode', '#txtStoreCode', function () {
        let code = getSelectedStoreCode();
        if (code && !$.trim($('#txtStoreName').val())) bindStoreByCode(false);
    });

$(document).on('input', '#txtStoreCode', function () {
    let typed = $.trim($(this).val());
    if (typed.toLowerCase() !== String(purchaseReturnResolvedStoreCode || '').toLowerCase()) {
        $('#txtStoreName,#txtTransNo').val('');
    }
});

function today() {
    let d = new Date();
    let day = String(d.getDate()).padStart(2, '0');
    let month = String(d.getMonth() + 1).padStart(2, '0');
    let year = d.getFullYear();
    return `${day}-${month}-${year}`;
}



$("#txtInvDate1").datepicker({
    dateFormat: "dd-MM-yyyy", // Sets the desired date format
    onSelect: function () {
        $(this).off("focus");
    }, autoclose: true,
});

//FOR AMOUNT VALIDATION
var specialKeys = new Array();
specialKeys.push(8); //Backspace
function ValidAmount(evt, obj) {
    var charCode = (evt.which) ? evt.which : evt.keyCode
    var value = obj.value;
    var dotcontains = value.indexOf(".") != -1;
    if (dotcontains)
        if (charCode == 46) return false;
    if (charCode == 46) return true;
    if (charCode > 31 && (charCode < 48 || charCode > 57))
        return false;
    return true;
}
function bindEvents() {
    $("#btnSave").on("click", savePurchase);
    $("#addrow").on("click", function () {
        addRows(1);
    });
}
$(document).on('keydown', '#txtInvNo', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        e.stopImmediatePropagation();

        if (!$.trim($('#txtSuppCode').val())) {
            purchaseReturnAlert($('#hdnLanguage').val() === 'arb' ? 'الرجاء اختيار المورد' : 'Please select Supplier.', '#txtSuppCode');
            return;
        }
        if (!$.trim($('#txtInvNo').val())) {
            purchaseReturnAlert($('#hdnLanguage').val() === 'arb' ? 'رقم فاتورة أو معاملة الشراء مطلوب' : 'Purchase Invoice/Transaction No. is required.', '#txtInvNo');
            return;
        }
        SearchInvoiceNo();
    }
});
//$(document).on('focusout', '#txtInvNo',   function () {
//        $('#txtDiscPer').focus();
//    });

$("#PurchaseTable").on("change", ".txtItemCode", function () {
    fetchItem(this);

});
function addRows(count) {
    let $tbody = $("#PurchaseTable tbody");
    let $template = $tbody.find("tr:first");

    for (let i = 0; i < count; i++) {
        let $row = $template.clone();
        $row.find("input").val("");
        $tbody.append($row);
    }
    $tbody.find("tr:last .txtItemCode").focus();
    LNfeeding();
}

$('#PurchaseTable tbody').on('focus', 'input', function () {

    let $row = $(this).closest('tr');

    // remove previous selection
    $('#PurchaseTable tbody tr').removeClass('table-warning');

    // mark current row
    $row.addClass('table-warning');
});
$(document).on('input focusout', '#txtDiscPer, #txtDiscAmt',
    function () {
        calculateNetTotal(this.id);
    });

function calculateNetTotal(changedField) {

    let grandTotal = 0;
    let grandTotalsale = 0;

    $('#PurchaseTable tbody tr').each(function () {
        let rowTotal = parseFloat($(this).find('input[name="txttotalcost"]').val()) || 0;
        let rowTotalsale = parseFloat($(this).find('input[name="txttotalsale"]').val()) || 0;

        grandTotal += rowTotal;
        grandTotalsale += rowTotalsale;
    });

    grandTotalsale = salePriceConverter(grandTotalsale.toFixed(3));

    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
    $('#txtGrandTotalSale').val(grandTotalsale);

    let discPer = parseFloat($('#txtDiscPer').val()) || 0;
    let discAmt = parseFloat($('#txtDiscAmt').val()) || 0;

    // MAX LIMIT (99%)
    const maxDiscPer = 99;

    // ===== % se amount =====
    if (changedField === "txtDiscPer") {

        if (discPer > maxDiscPer) {
            discPer = maxDiscPer;
            $('#txtDiscPer').val(discPer.toFixed(3));
        }

        discAmt = (grandTotal * discPer) / 100;
        $('#txtDiscAmt').val(discAmt.toFixed(3));
    }

    // ===== amount se % =====
    else if (changedField === "txtDiscAmt") {

        if (grandTotal > 0) {
            discPer = (discAmt / grandTotal) * 100;

            // 99% se upar allow nahi
            if (discPer > maxDiscPer) {
                discPer = maxDiscPer;
                discAmt = (grandTotal * discPer) / 100;

                $('#txtDiscAmt').val(discAmt.toFixed(3));
            }

            $('#txtDiscPer').val(discPer.toFixed(3));
        }
    }

    // ===== Final Safety =====
    let maxDiscAmt = (grandTotal * maxDiscPer) / 100;
    if (discAmt > maxDiscAmt) {
        discAmt = maxDiscAmt;
        $('#txtDiscAmt').val(discAmt.toFixed(3));
    }
    // Final Net Total
    let netTotal = grandTotal - discAmt;

    $('#txtNetTotalCost').val(netTotal.toFixed(3));
    $('#txtNetTotalSale').val(grandTotalsale);
}

$(document).on('input focusout', 'input[name="txtRetQty"]', function () {
    var language = $("#hdnLanguage").val();
    var $row = $(this).closest('tr');
    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());
    if (!itemCode) return;

    var availableQty = parseFloat($row.find('input[name="txtQty"]').val()) || 0;
    var returnQty = parseFloat($row.find('input[name="txtRetQty"]').val());
    var stockQty = parseFloat($row.find('input[name="txtStockQty"]').val()) || 0;

    if (isNaN(returnQty) || returnQty === 0) {
        $row.find('input[name="txtRetQty"]').val('');
        calculateRowTotal($row);
        return;
    }
    if (returnQty < 0) {
        showReturnQtyError($row, language === 'arb' ? 'يجب أن تكون كمية الإرجاع أكبر من الصفر' : 'Return Qty must be greater than zero.');
        return;
    }
    if (returnQty > availableQty) {
        showReturnQtyError($row, language === 'arb' ? 'لا يمكن أن تتجاوز كمية الإرجاع كمية الشراء المتاحة' : 'Return Qty cannot be greater than available Purchase Qty.');
        return;
    }
    if (returnQty > stockQty) {
        showReturnQtyError($row, language === 'arb' ? 'لا يمكن أن تتجاوز كمية الإرجاع مخزون المتجر' : 'Return Qty cannot be greater than Store Stock Qty.');
        return;
    }

    calculateRowTotal($row);
});

function showReturnQtyError($row, message) {
    $row.find('input[name="txtRetQty"]').val('');
    calculateRowTotal($row);
    swal({ text: message, icon: 'error', button: 'OK', closeOnClickOutside: false, closeOnEsc: false })
        .then(function () {
            setTimeout(function () { $row.find('input[name="txtRetQty"]').focus(); }, 100);
        });
}

function calculateRowTotal($row) {

    let RetQty = parseFloat($row.find('input[name="txtRetQty"]').val()) || 0;
    let cost = parseFloat($row.find('input[name="txtUnitCost"]').val()) || 0;
    let sale = parseFloat($row.find('input[name="txtUnitPrice"]').val()) || 0;
    let total = (RetQty * cost);
    let totalsale = RetQty * sale;
    $row.find('.txttotalcost').val(total.toFixed(3));
    $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
    calculateGrandTotal();
}
function calculateGrandTotal() {

    let grandTotal = 0;
    let grandTotalsale = 0;

    $('#PurchaseTable tbody tr').each(function () {
        let rowTotal = parseFloat($(this).find('input[name="txttotalcost"]').val()) || 0;
        let rowTotalsale = parseFloat($(this).find('input[name="txttotalsale"]').val()) || 0;

        grandTotal += rowTotal;
        grandTotalsale += rowTotalsale;
    });

    //   grandTotalsale = salePriceConverter(grandTotalsale.toFixed(3));
    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
    $('#txtGrandTotalSale').val(grandTotalsale.toFixed(3));


    $('#txtNetTotalCost').val(grandTotal.toFixed(3));
    $('#txtNetTotalSale').val(grandTotalsale.toFixed(3));
}
function salePriceConverter(salePrice) {

    let value2 = "";
    let y = salePrice;

    // Check integer
    if (!isNaN(parseInt(y)) && Number(y) % 1 === 0) {
        value2 = y;
    }
    // Check decimal
    else if (!isNaN(parseFloat(y))) {
        value2 = (parseFloat(y) * 1000).toString();
    }

    let Amtv = value2;

    // Remove leading zeros
    let iTemp = parseFloat(Amtv);
    Amtv = iTemp.toString();

    let lastdigit = Amtv.substring(Amtv.length - 1);
    let lastvalue = parseInt(lastdigit);

    if (lastvalue >= 0 && lastvalue <= 2) {

        if (Amtv.length === 1) {
            Amtv = "0";
        } else {
            Amtv = Amtv.slice(0, -1);
        }

        Amtv = Amtv + "0";
        Amtv = (parseFloat(Amtv) / 1000).toFixed(3);
    }
    else if (lastvalue >= 3 && lastvalue <= 7) {

        if (Amtv.length === 1) {
            Amtv = "0";
        } else {
            Amtv = Amtv.slice(0, -1);
        }

        Amtv = Amtv + "5";
        Amtv = (parseFloat(Amtv) / 1000).toFixed(3);
    }
    else if (lastvalue >= 8 && lastvalue <= 9) {

        if (Amtv.length === 1) {
            Amtv = "0";
        } else {
            Amtv = Amtv.slice(0, -1);
        }

        Amtv = (parseInt(Amtv) + 1).toString();
        Amtv = Amtv + "0";
        Amtv = (parseFloat(Amtv) / 1000).toFixed(3);
    }

    return Amtv;
}
function NetTotal1() {
    let totalCost = 0;
    $("#PurchaseTable tbody tr").each(function () {
        let $row = $(this);
        let qty = parseFloat($row.find(".txtQty").val()) || 0;
        let unitcost = parseFloat($row.find(".txtUnitCost").val()) || 0;
        let rowCost = parseFloat($row.find(".txtTotalCost").val()) || 0;
        if (qty > 0) {
            rowCost += (qty * unitcost);
        }
        totalCost += rowCost;
    });
    $("#txtGrandTotalCost").val(totalCost.toFixed(3));
}
function deleteSelectedRow() {

    let $rows = $("#PurchaseTable tbody tr");
    let $selectedRow = $("#PurchaseTable tbody tr.table-warning");
    if ($selectedRow.length === 0) {
        alert("Please select a row");
        return;
    }
    if ($rows.length === 1) {
        alert("At least one row must remain");
        return;
    }
    let $nextRow = $selectedRow.next("tr");
    let $prevRow = $selectedRow.prev("tr");

    $selectedRow.remove();
    LNfeeding();
    if ($nextRow.length) {
        $nextRow.addClass("table-warning")
            .find("input:first").focus();
    } else if ($prevRow.length) {
        $prevRow.addClass("table-warning")
            .find("input:first").focus();
    }
    calculateGrandTotal();
}

function LNfeeding() {
    var i = 1;
    $("#PurchaseTable  tbody tr").each(function () {
        let $row = $(this);

        let $txtLN = $row.find('input[name="txtLN"]');
        let $txtItemCode = $row.find('input[name="txtItemCode"]');

        if ($txtItemCode.length && $.trim($txtItemCode.val()) !== "") {
            $txtLN.val(i);
            i++;
        }

    });
}


function highlightRow() {
    $(this)
        .addClass("table-warning")
        .siblings()
        .removeClass("table-warning");
}


function handleArrowKeys(e) {
    let $inputs = $("#PurchaseTable input:visible:not([readonly])");
    let index = $inputs.index(this);

    if (e.keyCode === 40 && index < $inputs.length - 1) { // DOWN
        $inputs.eq(index + 1).focus();
        e.preventDefault();
    }

    if (e.keyCode === 38 && index > 0) { // UP
        $inputs.eq(index - 1).focus();
        e.preventDefault();
    }
}

$('#btnNew').on('click', function () {
    window.location.reload();   // same page reload
});

$(document).on('keydown', '.form-control', function (e) {

    let key = e.which || e.keyCode;

    let $current = $(this);
    let $inputs = $('select,input[type=text]:not([readonly])');

    let index = $inputs.index(this);

    //  RIGHT ARROW
    if (key === 39) {
        e.preventDefault();
        $inputs.eq((index + 1) % $inputs.length).focus();
    }

    //  LEFT ARROW
    if (key === 37) {
        e.preventDefault();
        let newIndex = index - 1;
        if (newIndex < 0) newIndex = $inputs.length - 1;
        $inputs.eq(newIndex).focus();
    }

    //  DOWN ARROW 
    if (key === 40) {
        e.preventDefault();
        moveVertical($current, 1);
    }

    //  UP ARROW 
    if (key === 38) {
        e.preventDefault();
        moveVertical($current, -1);
    }
});

function moveVertical($current, direction) {

    let $cell = $current.closest('td');
    let colIndex = $cell.index();

    let $row = $current.closest('tr');
    let $targetRow = direction === 1 ? $row.next('tr') : $row.prev('tr');

    if ($targetRow.length === 0) return;

    let $targetInput = $targetRow
        .find('td')
        .eq(colIndex)
        .find('select,input[type=text]:not([readonly])')
        .first();

    if ($targetInput.length) {
        $targetInput.focus();
    }
}

function findDuplicateRow(currentRow, itemCode, uomId) {

    let duplicateRow = null;
    let wantedCode = $.trim(itemCode).toLowerCase();
    let wantedUom = parseInt(uomId || '0', 10);

    $('input[name="txtItemCode"]').each(function () {

        let $row = $(this).closest('tr');

        // skip same row
        if ($row[0] === currentRow[0]) return;

        let existingCode = $.trim($(this).val()).toLowerCase();
        let existingUom = parseInt($row.find('input[name="lblUOMid"]').val() || '0', 10);

        if (existingCode !== '' && existingCode === wantedCode && existingUom === wantedUom) {
            duplicateRow = $row;
            return false; // break
        }
    });

    return duplicateRow;
}

function fetchItem(ele) {
    var language = $("#hdnLanguage").val();
    let msg = '';
    var invoiceNo = $('#txtInvNo').val().trim();
    var suppcode = $('#txtSuppCode').val().trim();

    let $row = $(ele).closest("tr");
    let code = $(ele).val().trim();
    var iRowIndex = $(ele).closest("tr").index();
    if (!code) return;
    if (!suppcode || suppcode.trim() === '') {

        swal({
            title: 'Select supplier',
            text: 'Please select supplier',
            icon: "error",
            button: "OK",
            closeOnClickOutside: false,
            closeOnEsc: false,
            timer: 1000
        }).then(function () {
            $row.find('input[name="txtItemCode"]').val('');
            //  slight delay (focus issue fix)
            setTimeout(function () {

                $('#txtSuppCode').focus();
            }, 100);
        });

        return;
    }
    if (!invoiceNo || invoiceNo.trim() === '') {

        $row.find('input[name="txtItemCode"]').val('');
        swal({
            title: 'Enter Invoice',
            text: 'Please enter  invoice number',
            icon: "error",
            button: "OK",
            closeOnClickOutside: false,
            closeOnEsc: false,
            timer: 1000
        }).then(function () {
            $row.find('input[name="txtItemCode"]').val('');
            //  slight delay (focus issue fix)
            setTimeout(function () {

                $('#txtInvNo').focus();
            }, 100);
        });

        return;
    }
    $.ajax({
        type: "GET",
        url: "/PurchaseReturn/GetItem",
        data: {
            code: code,
            suppcode: suppcode,
            invoiceNo: invoiceNo,
            sourceTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
            storeCode: getSelectedStoreCode()
        },
        success: function (res) {

            if (res && res.success === false) {
                swal({ text: res.message || 'Unable to load item.', icon: 'error', button: 'OK' });
                clearRow($row);
                return;
            }
            if (!res || res.length === 0) {
                msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                // clear current row
                swal({

                    text: msg,
                    icon: "error",
                    button: "OK",
                    timer: 2000
                });
                clearRow($row);
                $row.find('input[name="txtItemCode"]').focus();
                return;
            }

            let item = res[0];
            let dupRow = findDuplicateRow($row, item.BarCode, item.UOM_ID);

            if (dupRow && !dupRow.is($row)) {
                msg = (language === "en") ? 'Dublicate Item Not allow' : 'Dublicate Item Not allow';
                // clear current row
                swal({
                    text: msg,
                    icon: "error",
                    button: "OK",
                    timer: 2000
                });
                clearRow($row);
                $row.find('input[name="txtItemCode"]').focus();
                return;
            }
            let barcode = item.Product_No;
            let uomid = item.UOM_ID;
            let groupcode = item.GROUP_CODE;
            let cost = parseFloat(item.Product_CostPrice) || 0;
            let sale = parseFloat(item.Product_SalePrice) || 0;
            let qty = parseFloat(item.Ds_Qty) || 0;
            let preRetQty = parseFloat(item.preRetQty) || 0;
            if (qty <= preRetQty) {
                swal({ text: language === 'arb' ? 'تم إرجاع كامل الكمية لهذا الصنف' : 'The full available quantity has already been returned for this item.', icon: 'error', button: 'OK' });
                $row.find('input[name="txtItemCode"]').val('');
                $row.find('input[name="txtItemCode"]').focus();
                return; // ya continue; (agar loop ke andar ho)
            }
            qty = qty - preRetQty;
            $row.find('input[name="txtLN"]').val(parseInt(iRowIndex) + 1);
            $row.find('input[name="txtQty"]').val(qty);
            $row.find('input[name="txtRetQty"]').val('');
            $row.find('input[name="txtStockQty"]').val(item.StockQty);
            $row.find('input[name="txtItemCode"]').val(item.BarCode);
            $row.find('input[name="txtItemName"]').val(language === 'en' ? item.Product_NameEng : item.Product_NameArb);
            $row.find('input[name="txtUOM"]').val(item.UOM);
            $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
            $row.find('input[name="lblgridcostForCal"]').val(cost.toFixed(3));
            $row.find('input[name="txtUnitPrice"]').val(sale.toFixed(3));
            $row.find('input[name="txtRetQty"]').focus();
            let RetQty = parseFloat($row.find('input[name="txtRetQty"]').val());
            $row.find('input[name="lblbarcodehide"]').val(barcode);
            $row.find('input[name="lblUOMid"]').val(uomid);
            $row.find('input[name="lblgridGroupcode"]').val(groupcode);
            // Qty ya Cost null / NaN ho to
            if (isNaN(RetQty) || RetQty <= 0 || isNaN(cost)) {
                $row.find('input[name="txttotalcost"]').val('0.000');
                $row.find('input[name="txttotalsale"]').val('0.000');
                let totalRows = $("#PurchaseTable tbody tr").length;
                if (iRowIndex === totalRows - 1) {
                    addRows(1);
                }
                return;
            }

            let total = RetQty * cost;
            let totalsale = RetQty * sale;

            $row.find('input[name="txttotalcost"]').val(total.toFixed(3));
            $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));

        },
        error: function () {
            //  alert("Item fetch failed");
        }
    });
}


function clearRow($row) {
    $row.find("input").val("");
    $row.find('input[name="txtItemCode"]').focus();
}
function OnSaveItemsValidation() {
    var language = $("#hdnLanguage").val();
    var hasReturnItem = false;
    var keys = {};
    var $rows = $('#PurchaseTable tbody tr');

    for (var i = 0; i < $rows.length; i++) {
        var $row = $($rows[i]);
        var itemCode = $.trim($row.find('.txtItemCode').val());
        var returnQtyText = $.trim($row.find('.txtRetQty').val());
        var returnQty = parseFloat(returnQtyText);
        var rowNo = i + 1;

        // Blank source rows and source invoice lines not selected for return are allowed.
        if (!itemCode) {
            if (returnQtyText && !isNaN(returnQty) && returnQty > 0) {
                swal({ text: language === 'arb' ? 'اختر الصنف في الصف ' + rowNo : 'Select Item in row ' + rowNo + '.', icon: 'error', button: 'OK' });
                $row.find('.txtItemCode').focus();
                return false;
            }
            continue;
        }

        // Partial return is allowed: leave Return Qty blank/zero for lines not being returned.
        if (!returnQtyText || isNaN(returnQty) || returnQty === 0) {
            continue;
        }

        hasReturnItem = true;

        var productNo = $.trim($row.find('.lblbarcodehide').val());
        var uomId = parseInt($row.find('.lblUOMid').val() || '0', 10);
        var availableQty = parseFloat($row.find('.txtQty').val()) || 0;
        var stockQty = parseFloat($row.find('.txtStockQty').val()) || 0;
        var unitCost = parseFloat($row.find('.txtUnitCost').val()) || 0;
        var unitSale = parseFloat($row.find('.txtUnitPrice').val()) || 0;

        if (!productNo || uomId <= 0) {
            swal({ text: language === 'arb' ? 'اختر صنفاً ووحدة صحيحة في الصف ' + rowNo : 'Select a valid Item and UOM in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            $row.find('.txtItemCode').focus();
            return false;
        }
        if (availableQty <= 0) {
            swal({ text: language === 'arb' ? 'كمية الشراء المتاحة غير صحيحة في الصف ' + rowNo : 'Available Purchase Qty is invalid in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            return false;
        }
        if (returnQty < 0) {
            swal({ text: language === 'arb' ? 'يجب أن تكون كمية الإرجاع أكبر من الصفر في الصف ' + rowNo : 'Return Qty must be greater than zero in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            $row.find('.txtRetQty').focus();
            return false;
        }
        if (returnQty > availableQty) {
            swal({ text: language === 'arb' ? 'كمية الإرجاع أكبر من كمية الشراء المتاحة في الصف ' + rowNo : 'Return Qty is greater than available Purchase Qty in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            $row.find('.txtRetQty').focus();
            return false;
        }
        if (returnQty > stockQty) {
            swal({ text: language === 'arb' ? 'كمية الإرجاع أكبر من مخزون المتجر في الصف ' + rowNo : 'Return Qty is greater than Store Stock in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            $row.find('.txtRetQty').focus();
            return false;
        }
        if (unitCost < 0 || unitSale < 0) {
            swal({ text: language === 'arb' ? 'سعر الصنف غير صحيح في الصف ' + rowNo : 'Invalid item rate in row ' + rowNo + '.', icon: 'error', button: 'OK' });
            return false;
        }

        var key = (itemCode + '|' + uomId).toLowerCase();
        if (keys[key]) {
            swal({ text: language === 'arb' ? 'لا يسمح بتكرار الصنف والوحدة: ' + itemCode : 'Duplicate Item/UOM is not allowed: ' + itemCode, icon: 'error', button: 'OK' });
            return false;
        }
        keys[key] = true;
    }

    if (!hasReturnItem) {
        swal({ text: language === 'arb' ? 'أدخل كمية الإرجاع لصنف واحد على الأقل' : 'Enter Return Qty for at least one item.', icon: 'error', button: 'OK' });
        return false;
    }
    return true;
}

function savePurchase() {

    let msg = '';
    var language = $("#hdnLanguage").val();
    var tranType = document.getElementById("hdnTrantype").value;
    var normalizedTranType = String(tranType || 'New').toLowerCase();

    if (normalizedTranType === 'view' ||
        (purchaseReturnLoadedExisting && normalizedTranType !== 'edit')) {
        purchaseReturnAlert(
            purchaseReturnText(
                'This Purchase Return is loaded for viewing. Click Edit before saving changes.',
                'تم تحميل مرتجع الشراء للعرض. اضغط تعديل قبل حفظ التغييرات.'
            ),
            '#btnEdit'
        );
        return false;
    }
    let invDate = $("#txtInvDate").val();
    let txtInvNo = $("#txtInvNo").val();
    let storeCode = getSelectedStoreCode();
    let storeName = $.trim($('#txtStoreName').val());

    if (!ensureStoreSelected(true)) {
        return false;
    }

    /* ---------- HEADER VALIDATION ---------- */
    let suppCode = $('#txtSuppCode').val();
    if (!suppCode || suppCode.trim() === '') {
        msg = (language === "en") ? 'Please select supplier!' : 'الرجاء اختيار المورد';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        $('#txtSuppCode').focus();
        return false;
    }
    if (!invDate) {

        msg = (language === "en") ? 'Invoice Date is required!' : 'تاريخ الفاتورة مطلوب!';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        $("#txtInvDate").focus();
        return; // Stop further execution
    }
    if (!txtInvNo) {
        msg = (language === "en") ? 'Invoice No is required!' : 'رقم الفاتورة مطلوب!';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });

        $("#txtInvNo").focus();
        return; // Stop further execution
    }
    if (!OnSaveItemsValidation()) {
        return false;
    }
    var btn = $(this);

    btn.prop('disabled', true);   // Disable button
    let header = {
        StoreCode: storeCode,
        StoreName: storeName,
        SUPP_CODE: $("#txtSuppCode").val(),
        SUPP_NAME: $("#txtSuppName").val(),
        Phone: $("#txtMobileNo").val(),
        InvType: $("#ddnInvoiceType").val(),
        Ds_InvoiceNo: $("#txtInvNo").val(),
        SourcePurchaseTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
        Ds_Date: $("#txtInvDate").val(),
        Ds_TransNo: $("#txtTransNo").val(),
        Tran_Date: $("#txtTransactionDate").val(),
        DiscAmt: parseFloat($("#txtDiscAmt").val()) || 0,
        DiscPer: parseFloat($("#txtDiscPer").val()) || 0,
        FreeAmt: parseFloat($("#txtFreeAmt").val()) || 0,
        FreePer: parseFloat($("#txtFreePer").val()) || 0,
        NetTotal: parseFloat($("#txtNetTotalCost").val()) || 0,
        NetTotalSale: parseFloat($("#txtNetTotalSale").val()) || 0,
        TransType: tranType,
    };
    let details = [];

    $("#PurchaseTable tbody tr").each(function () {

        let $tr = $(this);
        let itemCode = $.trim($tr.find(".txtItemCode").val());
        let returnQty = Number($tr.find(".txtRetQty").val() || 0);
        if (!itemCode || returnQty <= 0) return;

        details.push({
            Sno: $tr.find(".txtLN").val(),
            Ds_ProdID: $tr.find(".lblbarcodehide").val(),
            Ds_PName: $tr.find(".txtItemName").val(),
            Ds_Qty: Number($tr.find(".txtQty").val() || 0),
            RetQty: returnQty,
            StockQty: Number($tr.find(".txtStockQty").val() || 0),
            Product_CostPrice: Number($tr.find(".txtUnitCost").val() || 0),
            Ds_Rate: Number($tr.find(".txtUnitPrice").val() || 0),
            UOM: $tr.find(".txtUOM").val(),
            Ds_BarCode: itemCode,
            UOM_ID: $tr.find(".lblUOMid").val(),
            group_code: $tr.find(".lblgridGroupcode").val(),
            Ds_Total: Number($tr.find(".txttotalcost").val() || 0),
            TotalSale: Number($tr.find(".txttotalsale").val() || 0)

        });
    });


    if (details.length === 0) {
        msg = (language === "en") ? 'No items entered' : 'لم يتم إدخال أي عناصر';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        btn.prop('disabled', false);
        return;
    }

    header.listDetailViewModel = details;

    $.ajax({
        type: "POST",
        url: "/PurchaseReturn/Index",
        contentType: "application/json",
        data: JSON.stringify(header),
        success: function (result) {

            if (result.success) {
                $("#txtTransNo").val(result.tranNo);
                purchaseReturnLoadedExisting = true;
                setPurchaseReturnScreenMode('View');
                swal({
                    title: result.message,
                    icon: "success",
                    timer: 2000
                });
            } else {
                swal({
                    title: "Failed: " + result.message,
                    icon: "error",
                    timer: 2000
                });
            }
        },
        error: function () {
            msg = (language === "en") ? 'Save failed' : 'فشل الحفظ';
            swal({
                title: msg,
                icon: "error",
                timer: 2000
            });
        },
        complete: function () {
            let mode = String($('#hdnTrantype').val() || 'New').toLowerCase();
            btn.prop('disabled', mode === 'view');
        }
    });
}

function numeric(evt) {
    let code = evt.which || evt.keyCode;
    return code >= 48 && code <= 57;
}

let isSearching = false;
$(document).on('keydown', '#txtSuppCode', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        e.stopImmediatePropagation();
        searchSupplier(true);
    }
}).on('input', '#txtSuppCode', function () {
    let typed = $.trim($(this).val());
    if (typed.toLowerCase() !== String(purchaseReturnResolvedSupplierCode || '').toLowerCase()) {
        $('#txtSuppName,#txtMobileNo').val('');
    }
}).on('change', '#txtSuppCode', function () {
    let typed = $.trim($(this).val());
    if (typed && (typed.toLowerCase() !== String(purchaseReturnResolvedSupplierCode || '').toLowerCase() || !$.trim($('#txtSuppName').val()))) {
        searchSupplier(false);
    }
});

function searchSupplier(moveNext) {

    if (!ensureStoreSelected(true)) return;
    if (isSearching) return;
    isSearching = true;
    let language = $('#hdnLanguage').val();
    var SuppCode = $('#txtSuppCode').val().trim();
    if (SuppCode === '') {
        isSearching = false;
        return;
    }

    $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/GetSuppCode',
        data: { SuppCode },
        cache: false,
        success: function (data) {
            if (data == 'NoRecord') {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                swal({
                    title: msg,
                    icon: "error",
                    timer: 2000
                });
                $('#txtSuppCode').val('');
                $('#txtSuppName,#txtMobileNo,#txtInvNo,#hdnSourcePurchaseTransNo').val('');
                purchaseReturnResolvedSupplierCode = '';
                clearPurchaseGridForStoreChange();
                purchaseReturnFocus('#txtSuppCode');

            } else {
                if (($('#hdnTrantype').val() || 'New').toLowerCase() !== 'edit') {
                    $('#txtInvNo,#hdnSourcePurchaseTransNo').val('');
                    clearPurchaseGridForStoreChange();
                }
                let name = (language === "en")
                    ? data.SUPP_NAME_ENG
                    : data.SUPP_NAME;
                $('#txtSuppCode').val(data.SUPP_CODE || SuppCode);
                $('#txtSuppName').val(name);
                $('#txtMobileNo').val(data.Phone);
                purchaseReturnResolvedSupplierCode = $.trim(data.SUPP_CODE || SuppCode);
            }

        },
        complete: function () {
            if (($('#hdnTrantype').val() || 'New').toLowerCase() !== 'edit') {
                BindMaxInvoiceNo(function () {
                    if (moveNext !== false) purchaseReturnFocus('#txtInvNo');
                });
            } else if (moveNext !== false) {
                purchaseReturnFocus('#txtInvNo');
            }
            isSearching = false;
        },
        error: function () {
            purchaseReturnResolvedSupplierCode = '';
            purchaseReturnAlert(purchaseReturnText('Unable to load Supplier.', 'تعذر تحميل بيانات المورد.'), '#txtSuppCode');
        }
    });
}



function triggerInvoiceSearch() {
    searchInvoiceno();
}

function searchInvoiceno() {
    if (!ensureStoreSelected(true)) return;

    let invoiceno = $.trim($('#txtTransNo').val());
    let suppcode = $.trim($('#txtSuppCode').val());
    if (!invoiceno || !suppcode) {
        purchaseReturnAlert(purchaseReturnText('Select a valid Purchase Return transaction.', 'اختر معاملة مرتجع شراء صحيحة.'), '#txtTransNo');
        return;
    }

    if (purchaseReturnEditLoadRequest && purchaseReturnEditLoadRequest.readyState !== 4) {
        purchaseReturnEditLoadRequest.abort();
    }

    purchaseReturnEditLoadRequest = $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/GetPurchaseInvoice',
        data: {
            suppcode: suppcode,
            Invoiceno: invoiceno,
            storeCode: getSelectedStoreCode()
        },
        dataType: 'json',
        cache: false
    }).done(function (data) {
        if (data && data.success === false) {
            purchaseReturnAlert(data.message || 'Unable to load Purchase Return.', '#txtTransNo');
            return;
        }
        if (!data || data.length === 0) {
            purchaseReturnAlert(purchaseReturnText('Purchase Return data not found for selected Store and Transaction No.', 'لم يتم العثور على بيانات مرتجع الشراء للمخزن ورقم المعاملة المحددين.'), '#txtTransNo');
            return;
        }

        bindInvoiceItems(data);
        $('#txtTransNo').val(invoiceno);
        purchaseReturnLoadedExisting = true;
        setPurchaseReturnScreenMode('View');
        purchaseReturnFocus('#btnEdit', false);
    }).fail(function (xhr, status) {
        if (status === 'abort') return;
        purchaseReturnAlert(purchaseReturnText('Unable to load Purchase Return transaction.', 'تعذر تحميل معاملة مرتجع الشراء.'), '#txtTransNo');
    });
}
function bindInvoiceItems(data) {

    let language = $('#hdnLanguage').val();
    let $tbody = $('#PurchaseTable tbody');
    $tbody.find('tr:gt(0)').remove();
    if (!data || data.length === 0) return;

    // Template row ko chhod ke baaki sab remove karo


    //  Jitne data rows chahiye utne add karo
    let existingRows = $tbody.find('tr').length;
    let requiredRows = Math.max(PURCHASE_RETURN_MIN_ROWS, data.length);

    if (requiredRows > existingRows) {
        addRows(requiredRows - existingRows);
    }

    let header = data[0];
    $("#txtInvNo").val(header.Ds_InvoiceNo);
    $('#hdnSourcePurchaseTransNo').val(header.SourcePurchaseTransNo || '');
    $('#txtInvDate').val(header.Ds_Date || today());
    $('#txtTransactionDate').val(header.Ds_Date || today());
    $('#ddnInvoiceType').val(header.InvType);
    $('#txtDiscPer').val(header.DiscPer);
    $('#txtDiscAmt').val(header.DiscAmt);
    $('#txtFreePer').val(header.FreePer);
    $('#txtFreeAmt').val(header.FreeAmt);
    $('#txtMobileNo').val(header.Phone);
    // Ab safely data bind karo
    $tbody.find('tr').each(function (i) {

        let item = data[i];
        if (!item) return;

        let $row = $(this);

        let name = (language === "en")
            ? item.Product_NameEng
            : item.Product_NameArb;

        let cost = parseFloat(item.Product_CostPrice) || 0;
        let costforCal = parseFloat(item.costforCal) || 0;
        let sale = parseFloat(item.Product_SalePrice) || 0;

        let qty = parseFloat(item.Ds_Qty) || 0;
        let total = parseFloat(item.Ds_Total) || 0;
        let totalsale = parseFloat(item.TotalSale) || 0;

        // ============== SET VALUES =================
        $row.find('input[name="txtLN"]').val(i + 1);
        $row.find('input[name="txtRetQty"]').val(item.Freeqty);
        $row.find('input[name="txtStockQty"]').val(item.StockQty);
        $row.find('input[name="txtItemCode"]').val(item.BarCode);
        $row.find('input[name="txtItemName"]').val(name);
        $row.find('input[name="txtUOM"]').val(item.UOM);
        $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
        $row.find('input[name="txtUnitPrice"]').val(sale.toFixed(3));
        $row.find('input[name="txtQty"]').val(qty);
        $row.find('input[name="txttotalcost"]').val(total.toFixed(3));
        $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
        // hidden
        $row.find('input[name="lblbarcodehide"]').val(item.Product_No);
        $row.find('input[name="lblUOMid"]').val(item.UOM_ID);
        $row.find('input[name="lblgridGroupcode"]').val(item.GROUP_CODE);

        // duplicate id safe
        $row.find('input').removeAttr('id');
    });
    calculateGrandTotal();
    // focus
    purchaseReturnFocus($tbody.find('input[name="txtRetQty"]:visible').first());
}

function BindMaxInvoiceNo(done) {
    if (!ensureStoreSelected(false)) {
        $('#txtTransNo').val('');
        if (typeof done === 'function') done(false);
        return;
    }

    if (purchaseReturnNextNoRequest && purchaseReturnNextNoRequest.readyState !== 4) {
        purchaseReturnNextNoRequest.abort();
    }

    let requestedStore = getSelectedStoreCode();
    $('#txtTransNo').val('');

    purchaseReturnNextNoRequest = $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/MaxInvoiceNo',
        data: { id: 1, storeCode: requestedStore },
        cache: false
    }).done(function (data) {
        if (getSelectedStoreCode().toLowerCase() !== requestedStore.toLowerCase()) return;
        if (!data || data.success !== true) {
            $('#txtTransNo').val('');
            purchaseReturnAlert(data && data.message ? data.message : 'Unable to fetch Return No.', '#txtStoreCode');
            if (typeof done === 'function') done(false);
            return;
        }
        $('#txtTransNo').val(data.nextNo);
        if (typeof done === 'function') done(true);
    }).fail(function (xhr, status) {
        if (status === 'abort') return;
        if (getSelectedStoreCode().toLowerCase() !== requestedStore.toLowerCase()) return;
        $('#txtTransNo').val('');
        purchaseReturnAlert(purchaseReturnText('Unable to fetch Return No.', 'تعذر تحميل رقم المرتجع.'), '#txtStoreCode');
        if (typeof done === 'function') done(false);
    });
}
function BindSupplierList() {
    if (!ensureStoreSelected(true)) return;
    let language = $('#hdnLanguage').val();
    $('#txSupplierSearch').val('');
    $('#SupplierTable tbody').html('<tr><td colspan="3" class="text-center">' + purchaseReturnText('Loading...', 'جار التحميل...') + '</td></tr>');

    $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/GetSupplierList',
        cache: false
    }).done(function (data) {
        let tbody = $('#SupplierTable tbody').empty();
        if (!data || data.length === 0) {
            let msg = language === 'en' ? 'Record Not Found' : 'السجل غير موجود';
            tbody.append('<tr><td colspan="3" class="text-center">' + $('<div>').text(msg).html() + '</td></tr>');
            return;
        }

        $.each(data, function (_, item) {
            let name = language === 'en' ? item.SUPP_NAME_ENG : item.SUPP_NAME;
            $('<tr class="supplier-row text-center" tabindex="0">')
                .attr('data-code', item.SUPP_CODE)
                .attr('data-name', name || '')
                .attr('data-phone', item.Phone || '')
                .append($('<td>').text(item.SUPP_CODE))
                .append($('<td>').text(name || ''))
                .append($('<td>').text(item.Phone || ''))
                .appendTo(tbody);
        });
    }).fail(function () {
        $('#SupplierTable tbody').html('<tr><td colspan="3" class="text-center text-danger">' + purchaseReturnText('Unable to load suppliers.', 'تعذر تحميل الموردين.') + '</td></tr>');
    });

    $('#SupplierModal')
        .off('shown.bs.modal.purchaseReturnSupplier')
        .one('shown.bs.modal.purchaseReturnSupplier', function () {
            purchaseReturnFocus('#txSupplierSearch');
        })
        .modal('show');
}

function selectPurchaseReturnSupplier($row) {
    let oldSupplier = $.trim($('#txtSuppCode').val());
    let newSupplier = $.trim(String($row.data('code') || ''));

    $('#txtSuppCode').val(newSupplier);
    purchaseReturnResolvedSupplierCode = newSupplier;
    $('#txtSuppName').val($row.data('name') || '');
    $('#txtMobileNo').val($row.data('phone') || '');

    if (oldSupplier && oldSupplier !== newSupplier) {
        $('#txtInvNo,#hdnSourcePurchaseTransNo').val('');
        clearPurchaseGridForStoreChange();
    }

    $('#SupplierModal')
        .off('hidden.bs.modal.purchaseReturnSupplierSelect')
        .one('hidden.bs.modal.purchaseReturnSupplierSelect', function () {
            if (($('#hdnTrantype').val() || 'New').toLowerCase() !== 'edit') {
                BindMaxInvoiceNo(function () { purchaseReturnFocus('#txtInvNo'); });
            } else {
                purchaseReturnFocus('#txtInvNo');
            }
        })
        .modal('hide');
}

$(document).off('dblclick.purchaseReturnSupplier', '.supplier-row')
    .on('dblclick.purchaseReturnSupplier', '.supplier-row', function () {
        selectPurchaseReturnSupplier($(this));
    });

$(document).on('keydown', '.supplier-row', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        selectPurchaseReturnSupplier($(this));
    }
});


function ItemSearchClick(btn) {
    if (!ensureStoreSelected(true)) return;
    var invoiceNo = $('#txtInvNo').val().trim();
    currentPurchaseRow = $(btn).closest('tr');
    var rowIndex = currentPurchaseRow.index();
    $("#hdnrowIndex").val(rowIndex);
    var language = $("#hdnLanguage").val();
    var suppcode = $("#txtSuppCode").val();
    $("#txItemSearch").val('');
    if (!suppcode || suppcode.trim() === '') {

        swal({
            title: 'Select supplier',
            text: 'Please select supplier',
            icon: "error",
            button: "OK",
            closeOnClickOutside: false,
            closeOnEsc: false,
            timer: 1000
        }).then(function () {
            //  slight delay (focus issue fix)
            setTimeout(function () {

                $('#txtSuppCode').focus();
            }, 100);
        });

        return;
    }
    if (!invoiceNo || invoiceNo.trim() === '') {

        swal({
            title: 'Enter Invoice',
            text: 'Please enter  invoice number',
            icon: "error",
            button: "OK",
            closeOnClickOutside: false,
            closeOnEsc: false,
            timer: 1000
        }).then(function () {
            //  slight delay (focus issue fix)
            setTimeout(function () {

                $('#txtInvNo').focus();
            }, 100);
        });

        return;
    }
    $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/ItemSearch',
        data: {
            suppcode: suppcode,
            invoiceNo: invoiceNo,
            sourceTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
            storeCode: getSelectedStoreCode()

        },
        dataType: 'json',

        success: function (data) {
            if (data && data.success === false) {
                swal({ text: data.message || 'Unable to load items.', icon: 'error', button: 'OK' });
                return;
            }

            var table = $("#PurchaseItemSearchTable tbody");
            table.empty();

            if (!data || data.length === 0) {
                table.append('<tr><td colspan="6">No record found</td></tr>');
                return;
            }


            for (var i = 0; i < data.length; i++) {

                var sno = i + 1;
                var name = (language === "en") ? data[i].Product_NameEng
                    : data[i].Product_NameArb;
                var price = parseFloat(data[i].Product_SalePrice || 0).toFixed(3);
                var Costprice = parseFloat(data[i].Product_CostPrice || 0).toFixed(3);

                var tr = `
                    <tr>
                        <td>${sno}</td>
                        <td>${data[i].BarCode}</td>
                        <td>${data[i].Product_No}</td> 
                        <td>${name}</td>
                        <td>${data[i].UOM}</td> 
                        <td>${Costprice}</td>
                        <td>${price}</td>
                      
                    </tr>`;

                table.append(tr);
            }
            $('#PurchaseItemSearchModal').modal('show');
            $('#PurchaseItemSearchModal').on('shown.bs.modal', function () {
                $('#txItemSearch').focus();
            });
        },

        error: function () {
            msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
            swal({
                title: msg,
                icon: "error",
                button: "OK",
                timer: 2000
            });
        }
    });
}

function loadItems(page) {

    var suppcode = $("#txtSuppCode").val();
    var language = $("#hdnLanguage").val();

    $.ajax({
        type: 'GET',
        url: '/PurchaseReturn/ItemSearch',
        data: {
            suppcode: suppcode,
            invoiceNo: $('#txtInvNo').val(),
            sourceTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
            storeCode: getSelectedStoreCode(),
            pageNumber: page,
            pageSize: pageSize
        },
        success: function (response) {

            var data = response.data;
            var total = response.total;

            var table = $("#PurchaseItemSearchTable tbody");
            table.empty();

            if (!data || data.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                table.append(`<tr><td colspan="7" class="text-center">${msg}</td></tr>`);

                return;
            }

            for (var i = 0; i < data.length; i++) {

                var sno = ((page - 1) * pageSize) + i + 1;

                var name = (language === "en")
                    ? data[i].Product_NameEng
                    : data[i].Product_NameArb;

                var price = parseFloat(data[i].Product_SalePrice || 0).toFixed(3);
                var cost = parseFloat(data[i].Product_CostPrice || 0).toFixed(3);

                var tr = `
                    <tr>
                        <td>${sno}</td>
                        <td>${data[i].BarCode}</td>
                        <td>${data[i].Product_No}</td>                         
                        <td>${name}</td>
                        <td>${cost}</td>
                        <td>${price}</td>
                        <td>${data[i].SUPP_NAME}</td>
                    </tr>`;

                table.append(tr);
            }

            createPagination(total, page);
            $('#PurchaseItemSearchModal').modal('show');
        }
    });
}
function createPagination(totalRecords, currentPage) {

    var totalPages = Math.ceil(totalRecords / pageSize);
    var pagination = $("#pagination");
    pagination.empty();

    for (let i = 1; i <= totalPages; i++) {
        pagination.append(`
            <button class="btn btn-sm ${i === currentPage ? 'btn-primary' : 'btn-light'}"
                onclick="loadItems(${i})">
                ${i}
            </button>
        `);
    }
}

//$("#PurchaseItemSearchTable").dblclick(function (e) {
//    
//    var rowindex = $("#hdnrowIndex").val();
//    currentPurchaseRow = rowindex;
//    var row = $(e.target).closest('tr');
//    $("#txtbarcode").val(row.children('td')[1].innerHTML.trim());

//    currentPurchaseRow.find(".txtItemCode").val(row.children('td')[1].innerHTML.trim());
//    currentPurchaseRow.find(".txtItemCode").focus();
//    $('#PurchaseItemSearchModal').modal('hide');
//    var itemcode = row.children('td')[1].innerHTML.trim()
//    currentPurchaseRow.find(".txtQty").focus();
//    currentPurchaseRow.find(".txtItemCode").focus();

//});

$("#PurchaseItemSearchTable").dblclick(function (e) {


    var rowindex = $("#hdnrowIndex").val();

    //  index 
    currentPurchaseRow = $("#PurchaseTable tbody tr").eq(rowindex);

    var row = $(e.target).closest('tr');

    var itemCode = row.children('td').eq(1).text().trim();

    $("#txtbarcode").val(itemCode);
    currentPurchaseRow.find(".txtRetQty").focus();
    currentPurchaseRow.find(".txtItemCode").val(itemCode).focus();

    $('#PurchaseItemSearchModal').modal('hide');
});

$('#txSupplierSearch').on('input', function (evt) {

    var language = $("#hdnLanguage").val();
    var search = $("#txSupplierSearch").val().trim();

    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: {
            search: search
        },
        url: '/PurchaseReturn/SupplierSearch',
        success: function (data) {
            let tbody = $('#SupplierTable tbody');
            tbody.empty();

            if (!data || data.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                tbody.append(`<tr><td colspan="3" class="text-center">${msg}</td></tr>`);

                return;
            }
            $.each(data, function (i, item) {
                let name = (language === "en") ? item.SUPP_NAME_ENG : item.SUPP_NAME;
                tbody.append(`
                <tr class="supplier-row text-center"   data-code="${item.SUPP_CODE}"    data-name="${name}"     data-phone="${item.Phone}">            
                    <td>
                        <input type="text" class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                               value="${item.SUPP_CODE}" readonly />
                    </td>
                    <td> <input type="text" class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                               value="${name}"  readonly />
                   </td>
                    <td> <input type="text" class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                               value="${item.Phone}"    readonly />
                   </td>
                </tr>
    `);
            });
        }
    });

});

$('#txItemSearch').on('input', function (evt) {

    var language = $("#hdnLanguage").val();
    var search = $("#txItemSearch").val().trim();
    var suppcode = $("#txtSuppCode").val();
    var invoiceNo = $('#txtInvNo').val().trim();


    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: {
            suppcode: suppcode,
            search: search,
            invoiceNo: invoiceNo,
            sourceTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
            storeCode: getSelectedStoreCode()
        },
        url: '/PurchaseReturn/ItemBarcodeSearch',
        success: function (data) {
            ;
            var table = $("#PurchaseItemSearchTableBody")
            table.empty();
            if (!data || data.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                table.append(`<tr><td colspan="6" class="text-center">${msg}</td></tr>`);

                return;
            }

            for (var i = 0; i < data.length; i++) {

                var sno = i + 1;
                var name = (language === "en") ? data[i].Product_NameEng
                    : data[i].Product_NameArb;
                var price = parseFloat(data[i].Product_SalePrice || 0).toFixed(3);
                var Costprice = parseFloat(data[i].Product_CostPrice || 0).toFixed(3);

                var tr = `
                    <tr>
                        <td>${sno}</td>
                         <td>${data[i].BarCode}</td>
                        <td>${data[i].Product_No}</td>                        
                        <td>${name}</td>
                          <td>${data[i].UOM}</td> 
                        <td>${Costprice}</td>
                        <td>${price}</td>                      
                    </tr>`;

                table.append(tr);
            }

        },
        error: function () {
            // alert("Record Not Found");
            swal({
                title: "Record Not Found",
                icon: "error",
                button: "OK",
                timer: 2000
            })
        }
    });

});

//Load Table Rows when DIV is scrolled
$("#tableDivItemSearch").on("scroll", function (e) {

    if ($(this).scrollTop() + $(this).innerHeight() >= $(this)[0].scrollHeight) {

        // alert("scroll call")
    }

});


$(document)
    .off('click.purchaseReturnEdit', '#btnEdit')
    .on('click.purchaseReturnEdit', '#btnEdit', function (e) {
        e.preventDefault();
        if (!purchaseReturnLoadedExisting || !$.trim($('#txtTransNo').val())) {
            purchaseReturnAlert(purchaseReturnText('Please load a saved Purchase Return transaction first.', 'قم بتحميل معاملة مرتجع شراء محفوظة أولاً.'), '#BtnTrans');
            return;
        }
        setPurchaseReturnScreenMode('Edit');
        purchaseReturnFocus($('#PurchaseTable tbody input[name="txtRetQty"]:visible').first());
    });

$('input[type=text]:visible:not([readonly]), select:visible').on('keydown', function (e) {
    if (e.which !== 13) return;
    if ($.inArray($(this).attr('id'), ['txtStoreCode', 'txtSuppCode', 'txtInvNo']) >= 0) return;

    e.preventDefault();
    let $inputs = $('input[type=text]:visible:not([readonly]), select:visible');
    let index = $inputs.index(this);
    if (index + 1 < $inputs.length) purchaseReturnFocus($inputs.eq(index + 1));
});

$(document).on('keydown', '#PurchaseTable input[type=text]:visible:not([readonly]):not(:disabled)', function (e) {
    if (e.key !== 'Enter' && e.which !== 13) return;
    e.preventDefault();
    let $inputs = $('#PurchaseTable input[type=text]:visible:not([readonly]):not(:disabled)');
    let index = $inputs.index(this);
    if (index + 1 < $inputs.length) purchaseReturnFocus($inputs.eq(index + 1));
});

function selectPurchaseReturnTransaction($row) {
    let code = $.trim($row.find('td:eq(0)').text());
    let suppcode = $.trim($row.find('td:eq(2)').text());
    let suppname = $.trim($row.find('td:eq(3)').text());
    if (!code) return;

    $('#txtTransNo').val(code);
    $('#txtSuppCode').val(suppcode);
    $('#txtSuppName').val(suppname);
    purchaseReturnResolvedSupplierCode = suppcode;
    purchaseReturnLoadedExisting = false;
    setPurchaseReturnScreenMode('View');

    $('#ModalTransactionNumbers')
        .off('hidden.bs.modal.purchaseReturnTransactionSelect')
        .one('hidden.bs.modal.purchaseReturnTransactionSelect', function () {
            triggerInvoiceSearch();
        })
        .modal('hide');
}

$(document).on('click', '.row_tranno', function () {
    $(this).addClass('table-warning').siblings().removeClass('table-warning');
});
$(document).on('dblclick', '.row_tranno', function () {
    selectPurchaseReturnTransaction($(this));
});
$(document).on('keydown', '.row_tranno', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        selectPurchaseReturnTransaction($(this));
    }
});

$('#BtnTrans').off('click.purchaseReturnTransaction').on('click.purchaseReturnTransaction', function (e) {
    e.preventDefault();
    if (!ensureStoreSelected(true)) return;

    $('#searchSuppCode,#searchtranSuppName,#searchTranNo,#searchInvoiceNo').val('');
    searchTransactions(1, false);
    $('#ModalTransactionNumbers')
        .off('shown.bs.modal.purchaseReturnTransaction')
        .one('shown.bs.modal.purchaseReturnTransaction', function () {
            purchaseReturnFocus('#searchTranNo');
        })
        .modal('show');
});

$(document).on('keydown', '#searchTranNo,#searchInvoiceNo,#searchSuppCode,#searchtranSuppName', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        e.stopImmediatePropagation();
        searchTransactions(1, true);
    }
});

function searchTransactions(page, focusFirstRow) {
    page = page || 1;
    if (!ensureStoreSelected(true)) return;

    if (purchaseReturnTransactionSearchRequest && purchaseReturnTransactionSearchRequest.readyState !== 4) {
        purchaseReturnTransactionSearchRequest.abort();
    }

    purchaseReturnTransactionSearchRequest = $.ajax({
        url: '/PurchaseReturn/SearchTransactions',
        type: 'GET',
        data: {
            tranNo: $.trim($('#searchTranNo').val()),
            suppCode: $.trim($('#searchSuppCode').val()),
            SuppName: $.trim($('#searchtranSuppName').val()),
            invoiceNo: $.trim($('#searchInvoiceNo').val()),
            storeCode: getSelectedStoreCode(),
            page: page,
            pageSize: 10
        }
    }).done(function (result) {
        $('#transactionTableDiv').html(result);
        let $rows = $('#transactionTableDiv .row_tranno').attr('tabindex', '0');
        if (focusFirstRow === true && $rows.length) {
            $rows.first().addClass('table-warning');
            purchaseReturnFocus($rows.first(), false);
        }
    }).fail(function (xhr, status) {
        if (status === 'abort') return;
        purchaseReturnAlert(purchaseReturnText('Error loading Purchase Return transactions.', 'حدث خطأ أثناء تحميل معاملات مرتجع الشراء.'), '#searchTranNo');
    });
}

$('#BtnPurTrans').off('click.purchaseSourceTransaction').on('click.purchaseSourceTransaction', function (e) {
    e.preventDefault();
    if (!ensureStoreSelected(true)) return;

    let suppCode = $.trim($('#txtSuppCode').val());
    if (!suppCode) {
        purchaseReturnAlert($('#hdnLanguage').val() === 'arb' ? 'أدخل كود المورد' : 'Enter Supplier Code.', '#txtSuppCode');
        return;
    }

    $('#searchPurSuppName').val($('#txtSuppName').val());
    $('#searchPurSuppCode').val(suppCode);
    $('#searchPurTranNo,#searchPurInvoiceNo').val('');
    searchPurTransactions(1, false);
    $('#ModalPurchase')
        .off('shown.bs.modal.purchaseSourceTransaction')
        .one('shown.bs.modal.purchaseSourceTransaction', function () {
            purchaseReturnFocus('#searchPurTranNo');
        })
        .modal('show');
});

$(document).on('keydown', '#searchPurTranNo,#searchPurInvoiceNo', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        e.stopImmediatePropagation();
        searchPurTransactions(1, true);
    }
});

function searchPurTransactions(page, focusFirstRow) {
    page = page || 1;
    if (!ensureStoreSelected(true)) return;

    if (purchaseReturnSourceSearchRequest && purchaseReturnSourceSearchRequest.readyState !== 4) {
        purchaseReturnSourceSearchRequest.abort();
    }

    purchaseReturnSourceSearchRequest = $.ajax({
        url: '/PurchaseReturn/SearchPurTransactions',
        type: 'GET',
        data: {
            tranNo: $.trim($('#searchPurTranNo').val()),
            suppCode: $.trim($('#searchPurSuppCode').val()),
            SuppName: $.trim($('#searchPurSuppName').val()),
            invoiceNo: $.trim($('#searchPurInvoiceNo').val()),
            storeCode: getSelectedStoreCode(),
            page: page,
            pageSize: 10
        }
    }).done(function (result) {
        $('#PurtransactionTableDiv').html(result);
        let $rows = $('#PurtransactionTableDiv .row_Purtranno').attr('tabindex', '0');
        if (focusFirstRow === true && $rows.length) {
            $rows.first().addClass('table-warning');
            purchaseReturnFocus($rows.first(), false);
        }
    }).fail(function (xhr, status) {
        if (status === 'abort') return;
        purchaseReturnAlert(purchaseReturnText('Error loading Purchase transactions.', 'حدث خطأ أثناء تحميل معاملات الشراء.'), '#searchPurTranNo');
    });
}

function selectSourcePurchaseTransaction($row) {
    let sourceTransNo = $.trim($row.find('td:eq(0)').text());
    let invoiceNo = $.trim($row.find('td:eq(1)').text()) || sourceTransNo;
    let suppcode = $.trim($row.find('td:eq(2)').text());
    let suppname = $.trim($row.find('td:eq(3)').text());
    if (!sourceTransNo) return;

    $('#hdnSourcePurchaseTransNo').val(sourceTransNo);
    $('#txtInvNo').val(invoiceNo);
    $('#txtSuppCode').val(suppcode);
    $('#txtSuppName').val(suppname);
    purchaseReturnResolvedSupplierCode = suppcode;
    purchaseReturnLoadedExisting = false;
    setPurchaseReturnScreenMode('New');

    $('#ModalPurchase')
        .off('hidden.bs.modal.purchaseSourceSelect')
        .one('hidden.bs.modal.purchaseSourceSelect', function () {
            SearchInvoiceNo();
        })
        .modal('hide');
}

$(document).on('click', '.row_Purtranno', function () {
    $(this).addClass('table-warning').siblings().removeClass('table-warning');
});
$(document).on('dblclick', '.row_Purtranno', function () {
    selectSourcePurchaseTransaction($(this));
});
$(document).on('keydown', '.row_Purtranno', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        selectSourcePurchaseTransaction($(this));
    }
});

$('#txtInvNo').on('input', function () {
    $('#hdnSourcePurchaseTransNo').val('');
});

$('#txtInvNo').on('change', function () {
    $('#hdnSourcePurchaseTransNo').val('');
    var suppcode = $('#txtSuppCode').val().trim();
    let msg = '';
    var language = $("#hdnLanguage").val();
    if (!suppcode || suppcode.trim() === '') {
        msg = (language === "en") ? 'Please select supplier!' : 'الرجاء اختيار المورد';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        }).then(function () {

            $('#txtInvNo').val('');

            //  slight delay (focus issue fix)
            setTimeout(function () {
                $('#txtSuppCode').focus();
            }, 100);
        });;


        return;
    }
    SearchInvoiceNo();

});

function SearchInvoiceNo() {
    if (!ensureStoreSelected(true)) return;
    var invoiceNo = $('#txtInvNo').val().trim();
    var suppcode = $('#txtSuppCode').val().trim();

    //  Empty check (important)
    if (invoiceNo === '' || suppcode === '') {
        return;
    }

    $.ajax({
        url: '/PurchaseReturn/CheckInvoiceDuplicate',
        type: 'GET',
        data: {
            supplierCode: suppcode,
            invoiceNo: invoiceNo,
            sourceTransNo: Number($('#hdnSourcePurchaseTransNo').val() || 0),
            storeCode: getSelectedStoreCode()
        },
        success: function (data) {
            let language = $('#hdnLanguage').val();
            if (data && data.success === false) {
                swal({ text: data.message || (language === 'arb' ? 'تعذر تحميل فاتورة الشراء' : 'Unable to load Purchase invoice.'), icon: 'error', button: 'OK' });
                return;
            }
            let $tbody = $('#PurchaseTable tbody');
            $tbody.find('tr:gt(0)').remove();
            if (!data || data.length === 0) {
                $('#hdnSourcePurchaseTransNo').val('');
                let $tbody = $('#PurchaseTable tbody');
                $tbody.find('tr').each(function () { $(this).find('input').val(''); });
                purchaseReturnAlert(purchaseReturnText('Original Purchase data not found for selected Store, Supplier and Invoice/Transaction No.', 'لم يتم العثور على بيانات الشراء الأصلية للمخزن والمورد ورقم الفاتورة أو المعاملة المحددة.'), '#txtInvNo');
                return;
            }

            if (data[0]) {
                $('#hdnSourcePurchaseTransNo').val(data[0].Ds_TransNo || '');
                if (data[0].Ds_Date) $('#txtTransactionDate').val(data[0].Ds_Date);
            }

            // Template row ko chhod ke baaki sab remove karo

            // Jitne data rows chahiye utne add karo
            let existingRows = $tbody.find('tr').length;
            let requiredRows = Math.max(PURCHASE_RETURN_MIN_ROWS, data.length);

            if (requiredRows > existingRows) {
                addRows(requiredRows - existingRows);
            }
            $tbody.find('tr').each(function (i) {

                let item = data[i];
                if (!item) return;

                let $row = $(this);

                let name = (language === "en")
                    ? item.Product_NameEng
                    : item.Product_NameArb;

                let cost = parseFloat(item.Product_CostPrice) || 0;
                let sale = parseFloat(item.Product_SalePrice) || 0;

                let qty = parseFloat(item.Ds_Qty) || 0;
                let preRetQty = parseFloat(item.preRetQty) || 0;
                if (qty <= preRetQty) {
                    return; // ya continue; (agar loop ke andar ho)
                }
                qty = qty - preRetQty;

                // ============== SET VALUES =================
                $row.find('input[name="txtLN"]').val(i + 1);
                $row.find('input[name="txtRetQty"]').val('');
                $row.find('input[name="txtStockQty"]').val(item.StockQty);
                $row.find('input[name="txtItemCode"]').val(item.BarCode);
                $row.find('input[name="txtItemName"]').val(name);
                $row.find('input[name="txtUOM"]').val(item.UOM);
                $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
                $row.find('input[name="txtUnitPrice"]').val(sale.toFixed(3));
                $row.find('input[name="txtQty"]').val(qty);
                // hidden
                $row.find('input[name="lblbarcodehide"]').val(item.Product_No);
                $row.find('input[name="lblUOMid"]').val(item.UOM_ID);
                $row.find('input[name="lblgridGroupcode"]').val(item.GROUP_CODE);
                let total = 0;
                let totalsale = 0;
                $row.find('input[name="txttotalcost"]').val(total.toFixed(3));
                $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
                // duplicate id safe
                $row.find('input').removeAttr('id');
            });
            calculateGrandTotal();
            purchaseReturnFocus($tbody.find('input[name="txtRetQty"]:visible').first());

        },
        error: function () {

            swal({
                title: 'Error',
                text: purchaseReturnText('Error loading Purchase invoice.', 'حدث خطأ أثناء تحميل فاتورة الشراء.'),
                icon: "error",
                button: "OK",
                closeOnClickOutside: false,
                closeOnEsc: false,
                timer: 2000
            }).then(function () {

                $('#txtInvNo').val('');
                purchaseReturnFocus('#txtInvNo');
            });

        }
    });
}
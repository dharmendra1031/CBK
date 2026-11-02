
let currentPurchaseRow = null;
let purchaseStoreResolvedCode = '';
let purchaseSupplierSearching = false;
let purchaseNextNoRequest = null;
let purchaseTransactionSearchRequest = null;
let purchaseInvoiceSearchRequest = null;
let purchaseLoadedTransactionNo = '';

function purchaseFocus(selector, selectText) {
    let $field = selector && selector.jquery ? selector : $(selector);
    $field = $field.filter(':visible:not(:disabled)').first();
    if (!$field.length) return;

    setTimeout(function () {
        try {
            if ($field[0] && $field[0].scrollIntoView) {
                $field[0].scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'nearest' });
            }
        } catch (ignore) { }
        $field.focus();
        if (selectText !== false && $field.is('input[type="text"],input:not([type]),textarea')) {
            $field.select();
        }
    }, 120);
}

function purchaseAlert(message, fieldSelector) {
    return swal({
        text: message,
        icon: 'error',
        button: 'OK',
        closeOnClickOutside: false
    }).then(function () {
        if (fieldSelector) purchaseFocus(fieldSelector);
    });
}

function initPurchase() {
    $("#txtInvDate").val(today());
    $("#txtTransactionDate").val(today());
    addRows(4);
    bindEvents();
    $('#hdnTrantype').val('New');
    purchaseLoadedTransactionNo = '';
    $("#btnEdit").prop('disabled', true);

    if ($.trim($('#txtStoreCode').val()) && $.trim($('#txtStoreName').val())) {
        purchaseStoreResolvedCode = $.trim($('#txtStoreCode').val());
        BindMaxInvoiceNo();
        purchaseFocus('#txtSuppCode');
    } else {
        $('#txtTransNo').val('');
        purchaseFocus('#txtStoreCode');
    }
}


function bindStoreByCode(moveNext) {
    let storeCode = $.trim($('#txtStoreCode').val());

    if (!storeCode) {
        $('#txtStoreName,#txtTransNo').val('');
        purchaseStoreResolvedCode = '';
        purchaseAlert('Please enter Store Code.', '#txtStoreCode');
        return;
    }

    $.ajax({
        type: 'GET',
        url: '/Purchase/GetStoreByCode',
        data: { storeCode: storeCode },
        dataType: 'json',
        success: function (res) {
            if (!res || res.success !== true) {
                $('#txtStoreCode,#txtStoreName,#txtTransNo').val('');
                purchaseStoreResolvedCode = '';
                purchaseAlert(res && res.message ? res.message : 'Store not found.', '#txtStoreCode');
                return;
            }

            let changed = purchaseStoreResolvedCode &&
                purchaseStoreResolvedCode.toLowerCase() !== String(res.storeCode || '').toLowerCase();

            $('#txtStoreCode').val(res.storeCode);
            $('#txtStoreName').val(res.storeName);
            purchaseStoreResolvedCode = $.trim(res.storeCode || '');

            if (changed) {
                $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo').val('');
                $('#PurchaseTable tbody input').val('');
                calculateGrandTotal(true);
            }

            BindMaxInvoiceNo(function () {
                if (moveNext !== false) purchaseFocus('#txtSuppCode');
            });
        },
        error: function () {
            $('#txtStoreName,#txtTransNo').val('');
            purchaseStoreResolvedCode = '';
            purchaseAlert('Unable to bind store.', '#txtStoreCode');
        }
    });
}

function openPurchaseStoreModal() {
    // Selected store ko search field me prefill nahi karna:
    // modal har baar complete Store list ke saath open hoga.
    $('#txtPurchaseStoreSearchCode,#txtPurchaseStoreSearchName').val('');
    $('#PurchaseStoreTable tbody').html(
        '<tr><td colspan="2" class="text-center">Loading...</td></tr>'
    );

    searchPurchaseStores(false);

    $('#PurchaseStoreModal')
        .off('shown.bs.modal.purchaseStore')
        .one('shown.bs.modal.purchaseStore', function () {
            purchaseFocus('#txtPurchaseStoreSearchCode');
        })
        .modal('show');
}

function searchPurchaseStores(focusFirstRow) {
    $.get('/Purchase/SearchStores', {
        code: $.trim($('#txtPurchaseStoreSearchCode').val()),
        name: $.trim($('#txtPurchaseStoreSearchName').val())
    }).done(function (res) {
        let $body = $('#PurchaseStoreTable tbody').empty();
        if (!res || res.success !== true) {
            $body.append('<tr><td colspan="2" class="text-center text-danger">' +
                $('<div>').text(res && res.message ? res.message : 'Unable to load stores.').html() +
                '</td></tr>');
            return;
        }

        let stores = res.stores || [];
        if (!stores.length) {
            $body.append('<tr><td colspan="2" class="text-center">Record Not Found</td></tr>');
            return;
        }

        $.each(stores, function (_, store) {
            $('<tr class="purchase-store-row text-center" tabindex="0">')
                .attr('data-code', store.storeCode)
                .attr('data-name', store.storeName)
                .append($('<td>').text(store.storeCode))
                .append($('<td>').text(store.storeName))
                .appendTo($body);
        });

        if (focusFirstRow === true) {
            purchaseFocus($body.find('.purchase-store-row:first'), false);
        }
    }).fail(function () {
        $('#PurchaseStoreTable tbody').html('<tr><td colspan="2" class="text-center text-danger">Unable to load stores.</td></tr>');
    });
}

function selectPurchaseStore($row) {
    var newCode = $.trim(String($row.data('code') || ''));
    var newName = $.trim(String($row.data('name') || ''));
    var oldCode = $.trim(purchaseStoreResolvedCode || $('#txtStoreCode').val());
    var changed = oldCode && oldCode.toLowerCase() !== newCode.toLowerCase();

    if (!newCode || !newName) {
        purchaseAlert('Select a valid Store.', '#txtPurchaseStoreSearchCode');
        return;
    }

    $('#txtStoreCode').val(newCode);
    $('#txtStoreName').val(newName);
    purchaseStoreResolvedCode = newCode;
    purchaseLoadedTransactionNo = '';
    $('#hdnTrantype').val('New');
    $('#btnEdit').prop('disabled', true);

    if (changed) {
        $('#txtSuppCode,#txtSuppName,#txtMobileNo,#txtInvNo').val('');
        $('#PurchaseTable tbody input').val('');
        calculateGrandTotal(true);
    }

    var modalClosed = false;
    var nextNoFinished = false;
    var nextNoOk = false;

    function finishStoreSelection() {
        if (!modalClosed || !nextNoFinished) return;
        purchaseFocus(nextNoOk ? '#txtSuppCode' : '#txtStoreCode');
    }

    $('#PurchaseStoreModal')
        .off('hidden.bs.modal.purchaseStoreSelect')
        .one('hidden.bs.modal.purchaseStoreSelect', function () {
            modalClosed = true;
            finishStoreSelection();
        });

    // Store-wise Transaction No request hidden event par depend nahi karegi.
    BindMaxInvoiceNo(function (ok) {
        nextNoOk = ok !== false;
        nextNoFinished = true;
        finishStoreSelection();
    });

    $('#PurchaseStoreModal').modal('hide');

    window.setTimeout(function () {
        if (!$('#PurchaseStoreModal').is(':visible')) {
            modalClosed = true;
            finishStoreSelection();
        }
    }, 350);
}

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
    if (e.key === 'Enter') {
        e.preventDefault();
        e.stopImmediatePropagation();
        if (!$.trim(this.value)) {
            purchaseAlert('Invoice No is required.', '#txtInvNo');
            return;
        }
        purchaseFocus('#txtInvDate');
    }
});
//$(document).on('focusout', '#txtInvNo',   function () {
//        $('#txtDiscPer').focus();
//    });

//$("#PurchaseTable").on("change", ".txtItemCode", function () {
//    fetchItem(this);
//});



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

/* ============================================================
   PURCHASE GRID LIVE CALCULATION - FINAL
   Decimal qty allowed + calculation on typing
   ============================================================ */

var lastDiscountMode = "PER";

function toNum(value) {
    value = value || "0";
    value = value.toString().replace(/,/g, "").trim();

    if (value === "" || value === ".") return 0;

    var n = parseFloat(value);
    return isNaN(n) ? 0 : n;
}

function set3($input, value) {
    $input.val(toNum(value).toFixed(3));
}

function isTypingIncomplete(value) {
    value = (value || "").toString();
    return value === "" || value === "." || value.endsWith(".");
}
//TOTAL WHOLESALE MANUAL CHANGE

$(document).off(
    'input focusout',
    'input[name="txttotalWholesale"]'
);

$(document).on(
    'input',
    'input[name="txttotalWholesale"]',
    function () {

        var $row = $(this).closest('tr');

        if ($.trim(
            $row.find('input[name="txtItemCode"]').val()
        ) === "") {
            return;
        }

        if (isTypingIncomplete($(this).val())) {
            return;
        }

        // Sirf footer Grand Total Wholesale update hoga
        calculateGrandTotal(false);
    }
);

$(document).on(
    'focusout',
    'input[name="txttotalWholesale"]',
    function () {

        var $row = $(this).closest('tr');

        if ($.trim(
            $row.find('input[name="txtItemCode"]').val()
        ) === "") {
            return;
        }

        set3($(this), $(this).val());

        // Cost, Sale, Profit ya Wholesale Price recalculate nahi honge
        calculateGrandTotal(true);
    }
);

$(document).on('click', '#btnBindStore', function () {
    openPurchaseStoreModal();
});

$(document).on('click', '#btnPurchaseStoreSearch', function () { searchPurchaseStores(false); });
$(document).on('keydown', '#txtPurchaseStoreSearchCode,#txtPurchaseStoreSearchName', function (e) {
    if (e.key === 'Enter') {
        e.preventDefault();
        searchPurchaseStores(true);
    }
});
$(document).on('click', '.purchase-store-row', function () {
    $(this).addClass('table-warning').siblings().removeClass('table-warning');
});
$(document).on('dblclick', '.purchase-store-row', function () {
    selectPurchaseStore($(this));
});
$(document).on('keydown', '.purchase-store-row', function (e) {
    if (e.key === 'Enter') {
        e.preventDefault();
        selectPurchaseStore($(this));
    }
});

$(document).on('keydown', '#txtStoreCode', function (e) {
    if (e.key === 'Enter') {
        e.preventDefault();
        e.stopImmediatePropagation();
        bindStoreByCode(true);
    }
});

$(document).on('input', '#txtStoreCode', function () {
    let typed = $.trim($(this).val());
    if (typed.toLowerCase() !== purchaseStoreResolvedCode.toLowerCase()) {
        $('#txtStoreName,#txtTransNo').val('');
        purchaseLoadedTransactionNo = '';
        $('#hdnTrantype').val('New');
        $('#btnEdit').prop('disabled', true);
    }
});

$(document).on('blur', '#txtStoreCode', function () {
    let storeCode = $.trim($(this).val());
    let storeName = $.trim($('#txtStoreName').val());
    if (storeCode && !storeName) bindStoreByCode(false);
});
/* Discount live */
$(document).off('input focusout', '#txtDiscPer, #txtDiscAmt');
$(document).on('input', '#txtDiscPer, #txtDiscAmt', function () {
    lastDiscountMode = this.id === "txtDiscAmt" ? "AMT" : "PER";
    calculateGrandTotal(false);
});

$(document).on('focusout', '#txtDiscPer, #txtDiscAmt', function () {
    set3($(this), $(this).val());
    calculateGrandTotal(true);
});

/* Qty / Free Qty live calculation */
$(document).off('input focusout', 'input[name="txtQty"], input[name="txtfreeQty"]');
$(document).on('input', 'input[name="txtQty"], input[name="txtfreeQty"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    calculateRowTotal($row, $(this).attr('name'), false);
});

$(document).on('focusout', 'input[name="txtQty"], input[name="txtfreeQty"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    set3($(this), $(this).val());
    calculateRowTotal($row, $(this).attr('name'), true);
});

/* Cost live calculation */
$(document).off('input focusout', 'input[name="txtUnitCost"]');
$(document).on('input', 'input[name="txtUnitCost"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;
    if (isTypingIncomplete($(this).val())) return;

    var baseCost = toNum($(this).val());

    $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));

    calculateRowTotal($row, 'txtUnitCost', false);
});

$(document).on('focusout', 'input[name="txtUnitCost"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    var baseCost = toNum($(this).val());

    if (baseCost <= 0) {
        $(this).val('');
        set3($row.find('input[name="txttotalcost"]'), 0);
        set3($row.find('input[name="txttotalsale"]'), 0);
        set3($row.find('input[name="txttotalWholesale"]'), 0);
        calculateGrandTotal(true);
        return;
    }

    $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));

    calculateRowTotal($row, 'txtUnitCost', true);
});

/* Sale live calculation */
$(document).off('input focusout', 'input[name="txtUnitPrice"]');
$(document).on('input', 'input[name="txtUnitPrice"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;
    if (isTypingIncomplete($(this).val())) return;

    calculateRowTotal($row, 'txtUnitPrice', false);
});

$(document).on('focusout', 'input[name="txtUnitPrice"]', function () {
    var language = $("#hdnLanguage").val();
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    var sale = toNum($(this).val());
    var cost = toNum($row.find('input[name="txtUnitCost"]').val());

    if (sale <= 0) {
        $(this).val('');
        set3($row.find('input[name="txtProfitPer"]'), 0);
        set3($row.find('input[name="txttotalsale"]'), 0);
        calculateGrandTotal(true);
        return;
    }

    //sale = toNum(salePriceConverter(sale));
    set3($(this), sale);

    if (cost > 0 && sale <= cost) {
        var msg = (language === "en")
            ? 'Sale price must be greater than cost price'
            : 'Sale price must be greater than cost price';

        swal({
            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        }).then(function () {
            $row.find('input[name="txtUnitPrice"]').val('');
            set3($row.find('input[name="txtProfitPer"]'), 0);
            set3($row.find('input[name="txttotalsale"]'), 0);

            setTimeout(function () {
                $row.find('input[name="txtUnitPrice"]').focus();
            }, 100);
        });

        calculateGrandTotal(true);
        return;
    }

    calculateRowTotal($row, 'txtUnitPrice', true);
});

/* Profit live calculation */
$(document).off('input focusout', 'input[name="txtProfitPer"]');
$(document).on('input', 'input[name="txtProfitPer"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;
    if (isTypingIncomplete($(this).val())) return;

    calculateRowTotal($row, 'txtProfitPer', false);
});

$(document).on('focusout', 'input[name="txtProfitPer"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    set3($(this), $(this).val());
    calculateRowTotal($row, 'txtProfitPer', true);
});

/* Wholesale live calculation */
$(document).off('input focusout', 'input[name="txtWholesalePrice"]');
$(document).on('input', 'input[name="txtWholesalePrice"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;
    if (isTypingIncomplete($(this).val())) return;

    calculateRowTotal($row, 'txtWholesalePrice', false);
});

$(document).on('focusout', 'input[name="txtWholesalePrice"]', function () {
    var $row = $(this).closest('tr');

    if ($.trim($row.find('input[name="txtItemCode"]').val()) === "") return;

    set3($(this), $(this).val());
    calculateRowTotal($row, 'txtWholesalePrice', true);
});

function calculateRowTotal($row, changedField, formatInputs) {
    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

    if (itemCode === "") return;

    var qty = toNum($row.find('input[name="txtQty"]').val());
    var freeQty = toNum($row.find('input[name="txtfreeQty"]').val());

    if (qty <= 0) {
        set3($row.find('input[name="txttotalcost"]'), 0);
        set3($row.find('input[name="txttotalsale"]'), 0);
        set3($row.find('input[name="txttotalWholesale"]'), 0);
        calculateGrandTotal(formatInputs);
        return;
    }

    if (freeQty < 0) {
        freeQty = 0;
        $row.find('input[name="txtfreeQty"]').val("0");
    }

    var totalQty = qty + freeQty;

    var baseCost = toNum($row.find('input[name="lblgridcostForCal"]').val());

    if (changedField === 'txtUnitCost') {
        baseCost = toNum($row.find('input[name="txtUnitCost"]').val());
        $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));
    }

    if (baseCost <= 0) {
        baseCost = toNum($row.find('input[name="txtUnitCost"]').val());
        $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));
    }

    var effectiveCost = baseCost;

    if (freeQty > 0 && totalQty > 0) {
        effectiveCost = (baseCost * qty) / totalQty;
    }

    /*
      Free Qty ke case me Cost Price field effective cost dikhayega.
      Cost type karte time field ko force-format nahi karenge.
    */
    if (changedField !== 'txtUnitCost' || formatInputs) {
        set3($row.find('input[name="txtUnitCost"]'), effectiveCost);
    }

    var sale = toNum($row.find('input[name="txtUnitPrice"]').val());
    var profit = toNum($row.find('input[name="txtProfitPer"]').val());
    var wholesale = toNum($row.find('input[name="txtWholesalePrice"]').val());

    /*
      Cost change => profit pada hai to sale price immediately change.
      Profit change => sale price immediately change.
      Free qty change => effective cost change, profit same, sale recalc.
    */
    if (changedField === 'txtUnitCost' ||
        changedField === 'txtProfitPer' ||
        changedField === 'txtfreeQty') {

        if (profit > 0 && effectiveCost > 0) {
            sale = effectiveCost + ((effectiveCost * profit) / 100);
            //sale = toNum(salePriceConverter(sale));
            set3($row.find('input[name="txtUnitPrice"]'), sale);
        }

        if (changedField === 'txtUnitCost' ||
            changedField === 'txtProfitPer') {

            wholesale = sale;
            set3($row.find('input[name="txtWholesalePrice"]'), wholesale);
        }
    }

    /*
      Sale price manually changed => profit immediately change.
    */
    if (changedField === 'txtUnitPrice') {
        if (effectiveCost > 0 && sale > 0) {
            profit = ((sale - effectiveCost) / effectiveCost) * 100;
            set3($row.find('input[name="txtProfitPer"]'), profit);
        }

        wholesale = sale;
        set3($row.find('input[name="txtWholesalePrice"]'), wholesale);
    }

    /*
      Qty change:
      Qty se profit/sale unnecessary change nahi hoga.
      Sirf totals update honge.
    */

    if (wholesale <= 0) {
        wholesale = sale;
        set3($row.find('input[name="txtWholesalePrice"]'), wholesale);
    }

    /*
      Aapke screenshot ke hisaab se current logic:
      Total Cost = Qty × Cost
      Total Sale = Qty × Sale
      Total Wholesale = Qty × Wholesale
    */
    var totalCost = qty * effectiveCost;
    var totalSale = qty * sale;
    var totalWholesale = qty * wholesale;

    set3($row.find('input[name="txttotalcost"]'), totalCost);
    set3($row.find('input[name="txttotalsale"]'), totalSale);
    set3($row.find('input[name="txttotalWholesale"]'), totalWholesale);

    calculateGrandTotal(formatInputs);
}

function calculateGrandTotal(formatInputs) {
    var grandTotalCost = 0;
    var grandTotalSale = 0;
    var grandTotalWholesale = 0;

    var grandTotalFreeAmt = 0;
    var grandTotalBeforeFree = 0;

    $('#PurchaseTable tbody tr').each(function () {
        var $row = $(this);
        var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

        if (itemCode === "") return;

        var qty = toNum($row.find('input[name="txtQty"]').val());
        var freeQty = toNum($row.find('input[name="txtfreeQty"]').val());
        var totalQty = qty + freeQty;

        var baseCost = toNum($row.find('input[name="lblgridcostForCal"]').val());
        var effectiveCost = toNum($row.find('input[name="txtUnitCost"]').val());

        var rowTotalCost = toNum($row.find('input[name="txttotalcost"]').val());
        var rowTotalSale = toNum($row.find('input[name="txttotalsale"]').val());
        var rowTotalWholesale = toNum($row.find('input[name="txttotalWholesale"]').val());

        grandTotalCost += rowTotalCost;
        grandTotalSale += rowTotalSale;
        grandTotalWholesale += rowTotalWholesale;

        if (baseCost > 0 && totalQty > 0) {
            grandTotalBeforeFree += baseCost * totalQty;
            grandTotalFreeAmt += (baseCost - effectiveCost) * totalQty;
        }
    });

    var freePer = grandTotalBeforeFree > 0
        ? (grandTotalFreeAmt / grandTotalBeforeFree) * 100
        : 0;

    $('#txtGrandTotalCost').val(grandTotalCost.toFixed(3));
    $('#txtGrandTotalSale').val(grandTotalSale.toFixed(3));
    $('#txtGrandTotalWholesale').val(grandTotalWholesale.toFixed(3));

    $('#txtFreeAmt').val(grandTotalFreeAmt.toFixed(3));
    $('#txtFreePer').val(freePer.toFixed(3));

    var discPer = toNum($('#txtDiscPer').val());
    var discAmt = toNum($('#txtDiscAmt').val());

    var maxDiscPer = 99;
    var maxDiscAmt = (grandTotalCost * maxDiscPer) / 100;

    if (lastDiscountMode === "AMT") {
        if (discAmt < 0) discAmt = 0;
        if (discAmt > maxDiscAmt) discAmt = maxDiscAmt;

        discPer = grandTotalCost > 0 ? (discAmt / grandTotalCost) * 100 : 0;

        if (formatInputs) {
            $('#txtDiscAmt').val(discAmt.toFixed(3));
            $('#txtDiscPer').val(discPer.toFixed(3));
        }
    }
    else {
        if (discPer < 0) discPer = 0;
        if (discPer > maxDiscPer) discPer = maxDiscPer;

        discAmt = (grandTotalCost * discPer) / 100;

        if (formatInputs) {
            $('#txtDiscPer').val(discPer.toFixed(3));
            $('#txtDiscAmt').val(discAmt.toFixed(3));
        }
    }

    var netCost = grandTotalCost - discAmt;

    if (netCost < 0) netCost = 0;

    $('#txtNetTotalCost').val(netCost.toFixed(3));
    $('#txtNetTotalSale').val(grandTotalSale.toFixed(3));
}

//
//$(document).on('input focusout', '#txtDiscPer, #txtDiscAmt',
//    function () {
//        calculateNetTotal(this.id);
//    });

//function calculateNetTotal(changedField) {

//    let grandTotal = 0;
//    let grandTotalsale = 0;

//    $('#PurchaseTable tbody tr').each(function () {
//        let rowTotal = parseFloat($(this).find('input[name="txttotalcost"]').val()) || 0;
//        let rowTotalsale = parseFloat($(this).find('input[name="txttotalsale"]').val()) || 0;

//        grandTotal += rowTotal;
//        grandTotalsale += rowTotalsale;
//    });

//    grandTotalsale = salePriceConverter(grandTotalsale.toFixed(3));

//    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
//    $('#txtGrandTotalSale').val(grandTotalsale);

//    let discPer = parseFloat($('#txtDiscPer').val()) || 0;
//    let discAmt = parseFloat($('#txtDiscAmt').val()) || 0;

//    // 🔥 MAX LIMIT (99%)
//    const maxDiscPer = 99;

//    // ===== % se amount =====
//    if (changedField === "txtDiscPer") {

//        if (discPer > maxDiscPer) {
//            discPer = maxDiscPer;
//            $('#txtDiscPer').val(discPer.toFixed(3));
//        }

//        discAmt = (grandTotal * discPer) / 100;
//        $('#txtDiscAmt').val(discAmt.toFixed(3));
//    }

//    // ===== amount se % =====
//    else if (changedField === "txtDiscAmt") {

//        if (grandTotal > 0) {
//            discPer = (discAmt / grandTotal) * 100;

//            // 🔥 99% se upar allow nahi
//            if (discPer > maxDiscPer) {
//                discPer = maxDiscPer;
//                discAmt = (grandTotal * discPer) / 100;

//                $('#txtDiscAmt').val(discAmt.toFixed(3));
//            }

//            $('#txtDiscPer').val(discPer.toFixed(3));
//        }
//    }

//    // ===== Final Safety =====
//    let maxDiscAmt = (grandTotal * maxDiscPer) / 100;
//    if (discAmt > maxDiscAmt) {
//        discAmt = maxDiscAmt;
//        $('#txtDiscAmt').val(discAmt.toFixed(3));
//    }
//    // ✅ Final Net Total
//    let netTotal = grandTotal - discAmt;

//    $('#txtNetTotalCost').val(netTotal.toFixed(3));
//    $('#txtNetTotalSale').val(grandTotalsale);
//}



//function toNum(value) {
//    value = value || "0";
//    value = value.toString().replace(/,/g, "");
//    var n = parseFloat(value);
//    return isNaN(n) ? 0 : n;
//}

//function set3($input, value) {
//    $input.val(toNum(value).toFixed(3));
//}

///* Qty / Free Qty / Wholesale typing par sirf totals update */
//$(document).on(
//    'input focusout',
//    'input[name="txtQty"], input[name="txtfreeQty"], input[name="txtWholesalePrice"]',
//    function () {
//        var $row = $(this).closest('tr');
//        calculateRowTotal($row, $(this).attr('name'));
//    }
//);

///* Cost focusout par sale/profit/total update */
//$(document).on('focusout', 'input[name="txtUnitCost"]', function () {

//    var $row = $(this).closest('tr');
//    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

//    if (itemCode === "") return;

//    var baseCost = toNum($row.find('input[name="txtUnitCost"]').val());

//    if (baseCost <= 0) {
//        $row.find('input[name="txtUnitCost"]').val('');
//        set3($row.find('input[name="txttotalcost"]'), 0);
//        calculateGrandTotal();
//        return;
//    }

//    $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));

//    calculateRowTotal($row, 'txtUnitCost');
//});

///* Sale focusout par profit calculate */
//$(document).on('focusout', 'input[name="txtUnitPrice"]', function () {

//    var language = $("#hdnLanguage").val();
//    var $row = $(this).closest('tr');
//    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

//    if (itemCode === "") return;

//    var sale = toNum($row.find('input[name="txtUnitPrice"]').val());
//    var cost = toNum($row.find('input[name="txtUnitCost"]').val());

//    if (sale <= 0) {
//        $row.find('input[name="txtUnitPrice"]').val('');
//        set3($row.find('input[name="txttotalsale"]'), 0);
//        calculateGrandTotal();
//        return;
//    }

//    sale = toNum(salePriceConverter(sale));
//    set3($row.find('input[name="txtUnitPrice"]'), sale);

//    if (cost > 0 && sale <= cost) {

//        var msg = (language === "en")
//            ? 'Sale price must be greater than cost price'
//            : 'Sale price must be greater than cost price';

//        swal({
//            text: msg,
//            icon: "error",
//            button: "OK",
//            timer: 2000
//        }).then(function () {
//            $row.find('input[name="txtUnitPrice"]').val('');
//            set3($row.find('input[name="txtProfitPer"]'), 0);
//            set3($row.find('input[name="txttotalsale"]'), 0);

//            setTimeout(function () {
//                $row.find('input[name="txtUnitPrice"]').focus();
//            }, 100);
//        });

//        calculateGrandTotal();
//        return;
//    }

//    calculateRowTotal($row, 'txtUnitPrice');
//});

///* Profit focusout par sale calculate */
//$(document).on('focusout', 'input[name="txtProfitPer"]', function () {

//    var $row = $(this).closest('tr');
//    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

//    if (itemCode === "") return;

//    calculateRowTotal($row, 'txtProfitPer');
//});

//function calculateRowTotal($row, changedField) {

//    var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());
//    if (itemCode === "") return;

//    var qty = toNum($row.find('input[name="txtQty"]').val());
//    var freeQty = toNum($row.find('input[name="txtfreeQty"]').val());

//    if (qty <= 0) {
//        set3($row.find('input[name="txttotalcost"]'), 0);
//        set3($row.find('input[name="txttotalsale"]'), 0);
//        set3($row.find('input[name="txttotalWholesale"]'), 0);
//        calculateGrandTotal();
//        return;
//    }

//    var baseCost = toNum($row.find('input[name="lblgridcostForCal"]').val());

//    if (baseCost <= 0) {
//        baseCost = toNum($row.find('input[name="txtUnitCost"]').val());
//        $row.find('input[name="lblgridcostForCal"]').val(baseCost.toFixed(3));
//    }

//    var cost = baseCost;

//    /* old free qty logic same */
//    if (freeQty > 0) {
//        cost = (baseCost * qty) / (qty + freeQty);
//        set3($row.find('input[name="txtUnitCost"]'), cost);
//    }
//    else {
//        cost = baseCost;
//        set3($row.find('input[name="txtUnitCost"]'), cost);
//    }

//    var sale = toNum($row.find('input[name="txtUnitPrice"]').val());
//    var profit = toNum($row.find('input[name="txtProfitPer"]').val());
//    var wholesale = toNum($row.find('input[name="txtWholesalePrice"]').val());

//    if (changedField === 'txtProfitPer') {
//        sale = cost + ((cost * profit) / 100);
//        sale = toNum(salePriceConverter(sale));
//        set3($row.find('input[name="txtUnitPrice"]'), sale);
//    }
//    else if (changedField === 'txtUnitPrice') {
//        if (cost > 0 && sale > 0) {
//            profit = ((sale - cost) / cost) * 100;
//            set3($row.find('input[name="txtProfitPer"]'), profit);
//        }
//    }
//    else if (changedField === 'txtUnitCost') {
//        if (profit > 0) {
//            sale = cost + ((cost * profit) / 100);
//            sale = toNum(salePriceConverter(sale));
//            set3($row.find('input[name="txtUnitPrice"]'), sale);
//        }
//        else if (cost > 0 && sale > 0) {
//            profit = ((sale - cost) / cost) * 100;
//            set3($row.find('input[name="txtProfitPer"]'), profit);
//        }
//    }
//    else if (changedField === 'txtQty' || changedField === 'txtfreeQty') {
//        if (cost > 0 && sale > 0) {
//            profit = ((sale - cost) / cost) * 100;
//            set3($row.find('input[name="txtProfitPer"]'), profit);
//        }
//    }
//    else {
//        if (profit <= 0 && cost > 0 && sale > 0) {
//            profit = ((sale - cost) / cost) * 100;
//            set3($row.find('input[name="txtProfitPer"]'), profit);
//        }
//    }

//    if (wholesale <= 0) {
//        wholesale = sale;
//        set3($row.find('input[name="txtWholesalePrice"]'), wholesale);
//    }

//    var totalCost = qty * cost;
//    var totalSale = qty * sale;
//    var totalWholesale = qty * wholesale;

//    set3($row.find('input[name="txttotalcost"]'), totalCost);
//    set3($row.find('input[name="txttotalsale"]'), totalSale);
//    set3($row.find('input[name="txttotalWholesale"]'), totalWholesale);

//    calculateGrandTotal();
//}

//function calculateGrandTotal() {

//    var grandTotal = 0;
//    var grandTotalSale = 0;
//    var grandTotalWholesale = 0;

//    var grandTotalFreeAmt = 0;
//    var grandTotalCostBeforeFree = 0;

//    $('#PurchaseTable tbody tr').each(function () {

//        var $row = $(this);
//        var itemCode = $.trim($row.find('input[name="txtItemCode"]').val());

//        if (itemCode === "") return;

//        var qty = toNum($row.find('input[name="txtQty"]').val());
//        var freeQty = toNum($row.find('input[name="txtfreeQty"]').val());

//        var rowTotal = toNum($row.find('input[name="txttotalcost"]').val());
//        var rowTotalSale = toNum($row.find('input[name="txttotalsale"]').val());
//        var rowTotalWholesale = toNum($row.find('input[name="txttotalWholesale"]').val());

//        var rowCost = toNum($row.find('input[name="txtUnitCost"]').val());
//        var baseCost = toNum($row.find('input[name="lblgridcostForCal"]').val());

//        var totalQty = qty + freeQty;

//        grandTotal += rowTotal;
//        grandTotalSale += rowTotalSale;
//        grandTotalWholesale += rowTotalWholesale;

//        grandTotalFreeAmt += (baseCost - rowCost) * totalQty;
//        grandTotalCostBeforeFree += baseCost * totalQty;
//    });

//    var grandTotalFreePer = grandTotalCostBeforeFree > 0
//        ? (grandTotalFreeAmt / grandTotalCostBeforeFree) * 100
//        : 0;

//    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
//    $('#txtGrandTotalSale').val(grandTotalSale.toFixed(3));
//    $('#txtGrandTotalWholesale').val(grandTotalWholesale.toFixed(3));

//    $('#txtFreeAmt').val(grandTotalFreeAmt.toFixed(3));
//    $('#txtFreePer').val(grandTotalFreePer.toFixed(3));

//    var discPer = toNum($('#txtDiscPer').val());
//    var discAmt = toNum($('#txtDiscAmt').val());

//    if (discPer > 0) {
//        discAmt = (grandTotal * discPer) / 100;
//        $('#txtDiscAmt').val(discAmt.toFixed(3));
//    }

//    var netTotal = grandTotal - discAmt;

//    $('#txtNetTotalCost').val(netTotal.toFixed(3));
//    $('#txtNetTotalSale').val(grandTotalSale.toFixed(3));
//}
//$(document).on('input focusout', 'input[name="txtfreeQty"]', function () {

//    let $row = $(this).closest('tr');
//    let ItemCode = $row.find('input[name="txtItemCode"]').val();

//    if (!ItemCode) return;
//    let qty = parseFloat($row.find('input[name="txtQty"]').val());
//    let freeQty = parseFloat($row.find('input[name="txtfreeQty"]').val());
//    if (freeQty == 0) {   
//        let cost = parseFloat($row.find('input[name="lblgridcostForCal"]').val()) || 0;       
//        $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
//        let Totalcost = qty * cost;
//        $row.find('input[name="txttotalcost"]').val(Totalcost.toFixed(3));
//        calculateGrandTotal();
//        return;
//    }
//    if (isNaN(freeQty)) {
//        let cost = parseFloat($row.find('input[name="lblgridcostForCal"]').val()) || 0;
//        $row.find('input[name="txttotalcost"]').val("0.000");
//        $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
//        calculateRowTotal($row);
//        return;
//    }
//    calculateRowTotal($row);
//});


//$(document).on(' focusout', 'input[name="txtUnitCost"]', function () {

//    let $row = $(this).closest('tr');
//    let ItemCode = $row.find('input[name="txtItemCode"]').val();
//    if (!ItemCode) return;
//    let UnitCost = parseFloat($row.find('input[name="txtUnitCost"]').val());
//    if (UnitCost == 0) {
//        $row.find('input[name="txtUnitCost"]').val('');
//        calculateGrandTotal();
//        return;
//    }
//    if (isNaN(UnitCost)) {
//        $row.find('input[name="txttotalcost"]').val("0.000");
//        $row.find('input[name="txttotalsale"]').val("0.000");
//        calculateGrandTotal();
//        return;
//    }
//    let qty = parseFloat($row.find('input[name="txtQty"]').val());
//    let UnitPrice = parseFloat($row.find('input[name="txtUnitPrice"]').val()) || 0;
//    let total = qty * UnitCost;
//    let totalsale = qty * UnitPrice;
//    $row.find('input[name="txttotalcost"]').val(total.toFixed(3));
//    $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
//    calculateGrandTotal();
//});
//$(document).on(' focusout', 'input[name="txtUnitPrice"]', function () {
//    let msg = '';
//    var language = $("#hdnLanguage").val();
//    let $row = $(this).closest('tr');
//    let ItemCode = $row.find('input[name="txtItemCode"]').val();
//    if (!ItemCode) return;
//    let UnitCost = parseFloat($row.find('input[name="txtUnitCost"]').val());
//    let UnitPrice = parseFloat($row.find('input[name="txtUnitPrice"]').val());
//    if (UnitPrice == 0) {
//        $row.find('input[name="txtUnitPrice"]').val('');
//        calculateGrandTotal();
//        return;
//    }
//    if (isNaN(UnitPrice)) {
//        $row.find('input[name="txttotalcost"]').val("0.000");
//        $row.find('input[name="txttotalsale"]').val("0.000");
//        calculateGrandTotal();
//        return;
//    }

//    UnitPrice = salePriceConverter(UnitPrice);  
//    UnitPrice = parseFloat($row.find('input[name="txtUnitPrice"]').val());
//    $row.find('input[name="txtUnitPrice"]').val(UnitPrice.toFixed(3));
//    // ✅ Validation: Sale price must be greater than cost price
//    if (!isNaN(UnitCost) && UnitPrice <= UnitCost) {
//        msg = (language === "en") ? 'Sale price must be greater than cost price' : '';
//        swal({

//            text: msg,
//            icon: "error",
//            button: "OK",
//            timer: 2000
//        }).then(function () {

//            $row.find('input[name="txtUnitPrice"]').val('');

//            //  slight delay (focus issue fix)
//            setTimeout(function () {
//                $row.find('input[name="txtUnitPrice"]').focus();
//            }, 100);
//        });;  


//        return;
//    }
//    let qty = parseFloat($row.find('input[name="txtQty"]').val());
//    let cost = parseFloat($row.find('input[name="txtUnitCost"]').val()) || 0;
//    let total = qty * cost;    

//    let totalsale = qty * UnitPrice;
//    $row.find('input[name="txttotalcost"]').val(total.toFixed(3));
//    $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
//    $row.find('input[name="txtUnitPrice"]').val(UnitPrice.toFixed(3));
//    calculateGrandTotal();
//});
//$(document).on('input focusout', 'input[name="txtQty"]', function () {
//    let $row = $(this).closest('tr');
//    let ItemCode = $row.find('input[name="txtItemCode"]').val();

//    if (!ItemCode) return;
//    let qty = parseFloat($row.find('input[name="txtQty"]').val());
//    if (qty == 0) {
//        $row.find('input[name="txtQty"]').val('');
//        calculateGrandTotal();
//        return;
//    }
//    if (isNaN(qty)) {
//        $row.find('input[name="txttotalcost"]').val("0.000");
//        $row.find('input[name="txttotalsale"]').val("0.000");
//        calculateGrandTotal();
//        return;
//    }
//    calculateRowTotal($row);
//});
//function calculateRowTotal($row) {

//    let qty = parseFloat($row.find('input[name="txtQty"]').val()) || 0;
//    let freeQty = parseFloat($row.find('input[name="txtfreeQty"]').val()) || 0;
//    let cost = parseFloat($row.find('input[name="lblgridcostForCal"]').val()) || 0;
//    if (freeQty > 0) {
//        cost = ((cost * qty) / (qty + freeQty)).toFixed(3);
//        $row.find('input[name="txtUnitCost"]').val(cost);
//    } else {
//        cost = parseFloat($row.find('input[name="txtUnitCost"]').val()) || 0;
//    }
//    let sale = parseFloat($row.find('input[name="txtUnitPrice"]').val()) || 0;
//    let total = (qty  * cost);
//    let totalsale = qty * sale;  
//    $row.find('.txttotalcost').val(total.toFixed(3));
//    $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
//    let freePer = parseFloat($('#txtFreePer').val()) || 0;
//    let freeAmt = parseFloat($('#txtFreeAmt').val()) || 0;
//   calculateGrandTotal();
//}
//function calculateGrandTotal() {

//    let grandTotal = 0;
//    let grandTotalsale = 0;
//    let grandTotalFreeamt = 0;
//    let grandTotalCost = 0;
//    let grandTotalFreePer = 0;

//    $('#PurchaseTable tbody tr').each(function () {
//        let rowqty = parseFloat($(this).find('input[name="txtQty"]').val()) || 0;
//        let rowfreeqty = parseFloat($(this).find('input[name="txtfreeQty"]').val()) || 0;
//        let rowTotal = parseFloat($(this).find('input[name="txttotalcost"]').val()) || 0;
//        let rowTotalsale = parseFloat($(this).find('input[name="txttotalsale"]').val()) || 0;
//        let rowTotalcost = parseFloat($(this).find('input[name="txtUnitCost"]').val()) || 0;
//        let rowTotalcostForCal = parseFloat($(this).find('input[name="lblgridcostForCal"]').val()) || 0;
//        let totalQty = rowqty + rowfreeqty;
//        grandTotal += rowTotal;
//        grandTotalsale += rowTotalsale;
//        grandTotalFreeamt += (rowTotalcostForCal - rowTotalcost) * totalQty;
//        grandTotalCost += (rowTotalcostForCal * totalQty);
//    });

//    //grandTotalsale = salePriceConverter(grandTotalsale);
//    grandTotalFreePer = (grandTotalFreeamt / grandTotalCost) * 100;
//    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
//    $('#txtGrandTotalSale').val(grandTotalsale.toFixed(3));
//    $('#txtFreeAmt').val(grandTotalFreeamt.toFixed(3));
//    $('#txtFreePer').val(grandTotalFreePer.toFixed(3));

//    // dicount
//    let discPer = parseFloat($('#txtDiscPer').val()) || 0;
//    let discAmt = parseFloat($('#txtDiscAmt').val()) || 0;
//    if (grandTotal > 0) {
//        discPer = (discAmt / grandTotal) * 100;
//        $('#txtDiscPer').val(discPer.toFixed(3));

//        discAmt = (grandTotal * discPer) / 100;
//        $('#txtDiscAmt').val(discAmt.toFixed(3));
//    }
//    let netTotal = grandTotal - discAmt;
//    $('#txtNetTotalCost').val(netTotal.toFixed(3));
//    $('#txtNetTotalSale').val(grandTotalsale.toFixed(3));
//}

function salePriceConverter(salePrice) {

    var n = parseFloat(salePrice);

    if (isNaN(n)) {
        return "0.000";
    }

    var mills = Math.round(n * 1000);
    var lastDigit = mills % 10;

    if (lastDigit >= 0 && lastDigit <= 2) {
        mills = mills - lastDigit;
    }
    else if (lastDigit >= 3 && lastDigit <= 7) {
        mills = mills - lastDigit + 5;
    }
    else {
        mills = mills - lastDigit + 10;
    }

    return (mills / 1000).toFixed(3);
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

function findDuplicateRow(currentRow, itemCode) {

    let duplicateRow = null;

    $('input[name="txtItemCode"]').each(function () {

        let $row = $(this).closest('tr');

        // skip same row
        if ($row[0] === currentRow[0]) return;

        let existingCode = $(this).val().trim();

        if (existingCode !== '' && existingCode === itemCode) {
            duplicateRow = $row;
            return false; // break
        }
    });

    return duplicateRow;
}

function fetchItem(ele) {

    var language = $("#hdnLanguage").val();
    var $row = $(ele).closest("tr");
    var code = $(ele).val().trim();
    var iRowIndex = $(ele).closest("tr").index();

    if (!code) {
        return;
    }

    $.ajax({
        type: "GET",
        url: "/Purchase/GetItem",
        data: { code: code },
        success: function (res) {

            if (!res || res.length === 0) {

                var msg = (language === "en")
                    ? "Record Not Found"
                    : "السجل غير موجود";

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

            var item = res[0];

            var dupRow = findDuplicateRow($row, item.BarCode);

            if (dupRow && !dupRow.is($row)) {

                var dupMsg = (language === "en")
                    ? "Duplicate Item Not allowed"
                    : "Duplicate Item Not allowed";

                swal({
                    text: dupMsg,
                    icon: "error",
                    button: "OK",
                    timer: 2000
                });

                clearRow($row);
                $row.find('input[name="txtItemCode"]').focus();
                return;
            }

            var productNo = item.Product_No;
            var uomid = item.UOM_ID;
            var groupcode = item.GROUP_CODE;

            var cost = toNum(item.Product_CostPrice);
            var sale = toNum(item.Product_SalePrice);
            var profit = toNum(item.ProfitPer);
            var wholeSale = toNum(item.WholeSalePrice);

            if (profit <= 0 && cost > 0 && sale > 0) {
                profit = ((sale - cost) / cost) * 100;
            }

            if (sale <= 0 && cost > 0 && profit > 0) {
                sale = cost + ((cost * profit) / 100);
                //sale = toNum(salePriceConverter(sale));
            }

            if (wholeSale <= 0) {
                wholeSale = sale;
            }

            var qty = toNum($row.find('input[name="txtQty"]').val());
            if (qty <= 0) {
                qty = 1;
            }

            $row.find('input[name="txtLN"]').val(parseInt(iRowIndex) + 1);
            $row.find('input[name="txtfreeQty"]').val("0.000");
            //$row.find('input[name="txtfreeQty"]').val("0.0");

            $row.find('input[name="txtItemCode"]').val(item.BarCode);
            $row.find('input[name="txtItemName"]').val(item.Product_NameArb);
            $row.find('input[name="txtUOM"]').val(item.UOM);



            set3($row.find('input[name="txtQty"]'), qty);
            // $row.find('input[name="txtQty"]').val(qty);
            set3($row.find('input[name="txtUnitCost"]'), cost);
            set3($row.find('input[name="txtUnitPrice"]'), sale);
            set3($row.find('input[name="txtProfitPer"]'), profit);
            set3($row.find('input[name="txtWholesalePrice"]'), wholeSale);

            $row.find('input[name="lblbarcodehide"]').val(productNo);
            $row.find('input[name="lblUOMid"]').val(uomid);
            $row.find('input[name="lblgridGroupcode"]').val(groupcode);
            $row.find('input[name="lblgridcostForCal"]').val(cost.toFixed(3));

            //calculatePurchaseRow($row, "");
            calculateRowTotal($row, "");

            var totalRows = $("#PurchaseTable tbody tr").length;
            if (iRowIndex === totalRows - 1) {
                addRows(1);
            }

            $row.find('input[name="txtQty"]').focus().select();
        },
        error: function () {

            swal({
                text: "Item fetch failed",
                icon: "error",
                button: "OK",
                timer: 2000
            });
        }
    });
}

function clearRow($row) {
    $row.find("input").val("");
    $row.find('input[name="txtItemCode"]').focus();
}
function OnSaveItemsValidation() {
    let msg = '';
    var language = $("#hdnLanguage").val();


    /* ---------- GRID VALIDATION ---------- */
    let hasItem = false;
    let $rows = $('#PurchaseTable tbody tr');

    for (let i = 0; i < $rows.length; i++) {

        let $row = $($rows[i]);
        let itemCode = $row.find('.txtItemCode').val();

        // Empty row → skip
        if (!itemCode || itemCode.trim() === '') {
            continue;
        }

        hasItem = true;

        let qty = parseFloat($row.find('.txtQty').val()) || 0;
        let unitCost = parseFloat($row.find('.txtUnitCost').val()) || 0;
        let unitsale = parseFloat($row.find('.txtUnitPrice').val()) || 0;

        if (qty <= 0) {
            msg = (language === "en") ? 'Qty must be greater than zero!' : 'يجب أن تكون الكمية أكبر من الصفر!';
            swal({

                text: msg,
                icon: "error",
                button: "OK",
                timer: 2000
            });

            $row.find('.txtQty').focus();
            return false;
        }

        if (unitCost <= 0) {
            msg = (language === "en") ? 'Unit cost missing!' : 'تكلفة الوحدة مفقودة!';
            swal({

                text: msg,
                text: "Unit cost missing!",
                icon: "error",
                button: "OK",
                timer: 2000
            });

            $row.find('.txtUnitCost').focus();
            return false;
        }
        if (unitsale <= 0) {
            msg = (language === "en") ? 'Unit Sale missing!' : 'بيع الوحدة مفقود!';
            swal({

                text: msg,
                icon: "error",
                button: "OK",
                timer: 2000
            });

            $row.find('.txtUnitPrice').focus();
            return false;
        }
    }

    if (!hasItem) {
        msg = (language === "en") ? 'Please add at least one item!' : 'يرجى إضافة عنصر واحد على الأقل!';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        let $row = $($rows[0]);
        $row.find('.txtItemCode').focus();
        return false;
    }

    return true;
}

function savePurchase() {

    let msg = '';
    var language = $("#hdnLanguage").val();
    var tranType = document.getElementById("hdnTrantype").value;
    let invDate = $("#txtInvDate").val(); // YYYY-MM-DD
    let txtInvNo = $("#txtInvNo").val(); // YYYY-MM-DD

    let storeCode =
        $.trim($('#txtStoreCode').val());

    let storeName =
        $.trim($('#txtStoreName').val());

    if (!storeCode) {

        msg = language === 'en'
            ? 'Please select Store!'
            : 'الرجاء اختيار المخزن';

        swal({
            text: msg,
            icon: 'error',
            button: 'OK',
            timer: 2000
        });

        $('#txtStoreCode').focus();
        return false;
    }

    if (!storeName) {

        msg = language === 'en'
            ? 'Invalid Store Code. Please bind Store Name.'
            : 'رمز المخزن غير صحيح';

        swal({
            text: msg,
            icon: 'error',
            button: 'OK',
            timer: 2000
        });

        $('#txtStoreCode').focus();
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

        StoreCode: $('#txtStoreCode').val().trim(),
        StoreName: $('#txtStoreName').val().trim(),
        SUPP_CODE: $.trim($("#txtSuppCode").val()),
        SUPP_NAME: $.trim($("#txtSuppName").val()),
        //Supp_Code: $("#txtSuppCode").val(),
        //Supp_Name: $("#txtSuppName").val(),
        Phone: $("#txtMobileNo").val(),
        InvType: $("#ddnInvoiceType").val(),
        Ds_InvoiceNo: $("#txtInvNo").val(),
        Ds_Date: $("#txtInvDate").val(),
        Ds_TransNo: $("#txtTransNo").val(),
        Tran_Date: $("#txtTransactionDate").val(),
        DiscAmt: parseFloat($("#txtDiscAmt").val()) || 0,
        DiscPer: parseFloat($("#txtDiscPer").val()) || 0,
        FreeAmt: parseFloat($("#txtFreeAmt").val()) || 0,
        FreePer: parseFloat($("#txtFreePer").val()) || 0,
        NetTotal: parseFloat($("#txtNetTotalCost").val()) || 0,
        NetTotalSale: parseFloat($("#txtNetTotalSale").val()) || 0,
        NetTotalWholeSale: parseFloat($("#txtGrandTotalWholesale").val()) || 0,

        TransType: tranType,
    };
    //let details = [];

    //let isDetailValid = true;
    //let detailErrorMsg = "";

    //$("#PurchaseTable tbody tr").each(function () {

    //    let $tr = $(this);
    //    let itemCode = $tr.find(".txtItemCode").val();
    //    if (!itemCode) return;

    //    details.push({
    //        Sno: $tr.find(".txtLN").val(),
    //        Ds_ProdID: $tr.find(".lblbarcodehide").val(),
    //        Ds_PName: $tr.find(".txtItemName").val(),
    //        Ds_Qty: Number($tr.find(".txtQty").val() || 0),
    //        Freeqty: Number($tr.find(".txtfreeQty").val() || 0),
    //        Product_CostPrice: Number($tr.find(".txtUnitCost").val() || 0),
    //        Ds_Rate: Number($tr.find(".txtUnitPrice").val() || 0),
    //        UOM: $tr.find(".txtUOM").val(),
    //        Ds_BarCode: itemCode,
    //        UOM_ID: $tr.find(".lblUOMid").val(),
    //        group_code: $tr.find(".lblgridGroupcode").val(),
    //        Ds_Total: Number($tr.find(".txttotalcost").val() || 0),
    //        TotalSale: Number($tr.find(".txttotalsale").val() || 0),
    //        costforCal: Number($tr.find(".lblgridcostForCal").val() || 0)
    //        //new fields
    //        ProfitPer: Number($tr.find(".txtProfitPer").val() || 0),
    //        WholeSalePrice: Number($tr.find(".txtWholesalePrice").val() || 0),
    //        TotalWholeSale: Number($tr.find(".txttotalWholesale").val() || 0),
    //    });
    //});


    let details = [];
    let isDetailValid = true;
    let detailErrorMsg = "";

    $("#PurchaseTable tbody tr").each(function (index) {

        let $tr = $(this);

        let itemCode = $.trim($tr.find(".txtItemCode").val() || "");
        if (itemCode === "") {
            return true; // empty row skip
        }

        let productNo = $.trim($tr.find(".lblbarcodehide").val() || "");
        let uomId = $.trim($tr.find(".lblUOMid").val() || "");

        if (productNo === "") {
            isDetailValid = false;
            detailErrorMsg = "Row " + (index + 1) + ": Product No missing. Please select item again.";
            return false;
        }

        if (uomId === "") {
            isDetailValid = false;
            detailErrorMsg = "Row " + (index + 1) + ": UOM missing. Please select item again.";
            return false;
        }

        details.push({
            Sno: Number($tr.find(".txtLN").val() || (index + 1)),

            // Important:
            // Ds_ProdID = Product_No
            // Ds_BarCode = Barcode
            Ds_ProdID: productNo,
            Ds_BarCode: itemCode,

            Ds_PName: $tr.find(".txtItemName").val() || "",

            Ds_Qty: Number($tr.find(".txtQty").val() || 0),
            FreeQty: Number($tr.find(".txtfreeQty").val() || 0),

            Product_CostPrice: Number($tr.find(".txtUnitCost").val() || 0),
            Ds_Rate: Number($tr.find(".txtUnitPrice").val() || 0),

            ProfitPer: Number($tr.find(".txtProfitPer").val() || 0),
            WholeSalePrice: Number($tr.find(".txtWholesalePrice").val() || 0),

            Ds_Total: Number($tr.find(".txttotalcost").val() || 0),
            TotalSale: Number($tr.find(".txttotalsale").val() || 0),
            TotalWholeSale: Number($tr.find(".txttotalWholesale").val() || 0),



            UOM_ID: Number(uomId),
            group_code: $tr.find(".lblgridGroupcode").val() || "",
            costforCal: Number($tr.find(".lblgridcostForCal").val() || 0),

            NetTotal: Number($("#txtNetTotalCost").val() || 0)
        });
    });

    if (!isDetailValid) {
        swal({
            text: detailErrorMsg,
            icon: "error",
            button: "OK",
            timer: 2500
        });
        return;
    }


    if (details.length === 0) {

        msg = (language === "en") ? 'No items entered' : 'لم يتم إدخال أي عناصر';
        swal({

            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        return;
    }

    header.listDetailViewModel = details;

    $.ajax({
        type: "POST",
        url: "/Purchase/Index",
        contentType: "application/json",
        data: JSON.stringify(header),
        success: function (result) {
            if (result.success) {
                $("#txtTransNo").val(result.tranNo);
                // Saved transaction prints through the RDLC endpoint, using persisted data.
                if (typeof openPurchasePrint === 'function') {
                    openPurchasePrint(result.tranNo, $("#txtSuppCode").val(),
                        $("#txtSuppName").val(), $("#txtTransactionDate").val(), $("#txtStoreCode").val());
                }

                swal({
                    title: result.message,
                    icon: "success",
                    //timer: 2000
                    timer: 1500,
                    buttons: false
                });
                //setTimeout(function () {
                //    window.location.reload();
                //}, 1600);



            } else {
                btn.prop('disabled', false);
                swal({
                    title: "Failed: " + result.message,
                    icon: "error",
                    timer: 2000
                });
            }

            //if (result.success) {
            //    $("#txtTransNo").val(result.tranNo);
            //    swal({
            //        title: result.message,
            //        icon: "success",
            //        timer: 1200
            //    }).then(function () {
            //        // Auto print naye A5 format me
            //        var suppcode = $("#txtSuppCode").val();
            //        var suppname = $("#txtSuppName").val();
            //        var invno = result.tranNo;
            //        window.open(
            //            "/Purchase/PrintInvoiceA5?invno=" + encodeURIComponent(invno) +
            //            "&suppcode=" + encodeURIComponent(suppcode),
            //            "_blank"
            //        );
            //    });
            //    btn.prop('disabled', true); // dubara save na ho jab tak New na dabaye
            //} else {
            //    btn.prop('disabled', false);
            //    swal({ title: "Failed: " + result.message, icon: "error", timer: 2000 });
            //}
        },
        error: function () {
            btn.prop('disabled', false);
            msg = (language === "en") ? 'Save failed' : 'Save failed';
            swal({
                title: msg,
                icon: "error",
                timer: 2000
            });
        }
    });
}

function numeric(evt) {
    let code = evt.which || evt.keyCode;
    return code >= 48 && code <= 57;
}

$(document).on('keydown', '#txtSuppCode', function (e) {
    if (e.key === 'Enter') {
        e.preventDefault();
        e.stopImmediatePropagation();
        searchSupplier(true);
    }
}).on('blur', '#txtSuppCode', function () {
    if ($.trim(this.value) && !$.trim($('#txtSuppName').val())) searchSupplier(false);
});

function searchSupplier(moveNext) {
    if (purchaseSupplierSearching) return;

    let language = $('#hdnLanguage').val();
    let suppCode = $.trim($('#txtSuppCode').val());
    if (!suppCode) {
        $('#txtSuppName,#txtMobileNo').val('');
        if (moveNext) purchaseAlert(language === 'arb' ? 'أدخل كود المورد' : 'Enter Supplier Code.', '#txtSuppCode');
        return;
    }

    purchaseSupplierSearching = true;
    $.ajax({
        type: 'GET',
        url: '/Purchase/GetSuppCode',
        data: { SuppCode: suppCode },
        cache: false
    }).done(function (data) {
        if (!data || data === 'NoRecord') {
            $('#txtSuppCode,#txtSuppName,#txtMobileNo').val('');
            purchaseAlert(language === 'arb' ? 'السجل غير موجود' : 'Supplier not found.', '#txtSuppCode');
            return;
        }

        let name = language === 'arb'
            ? (data.SUPP_NAME || data.SUPP_NAME_ENG || '')
            : (data.SUPP_NAME_ENG || data.SUPP_NAME || '');

        $('#txtSuppCode').val(data.SUPP_CODE);
        $('#txtSuppName').val(name);
        $('#txtMobileNo').val(data.Phone || '');

        BindMaxInvoiceNo(function () {
            if (moveNext !== false) purchaseFocus('#txtInvNo');
        });
    }).fail(function () {
        purchaseAlert(language === 'arb' ? 'تعذر تحميل بيانات المورد' : 'Unable to load Supplier.', '#txtSuppCode');
    }).always(function () {
        purchaseSupplierSearching = false;
    });
}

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
        url: '/Purchase/SupplierSearch',
        success: function (data) {

            let tbody = $('#SupplierTable tbody');
            tbody.empty();

            if (!data || data.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                tbody.append(`<tr><td colspan="3" class="text-center">${msg}</td></tr>`);
                return;
            }

            $.each(data, function (i, item) {
                let name = (language === "en")
                    ? item.SUPP_NAME_ENG
                    : item.SUPP_NAME;
                tbody.append(`
        <tr class="supplier-row text-center"
            data-code="${item.SUPP_CODE}"
            data-name="${name}"
            data-phone="${item.Phone}">
            
            <td>
                <input type="text"
                       class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${item.SUPP_CODE}"
                       readonly />
            </td>

            <td> <input type="text"
                       class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${name}"           readonly />
           </td>
            <td> <input type="text"
                       class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${item.Phone}"           readonly />
           </td>
        </tr>
    `);
            });
        }
    });

});

function triggerInvoiceSearch(done) {
    let invoiceno = $.trim($('#txtTransNo').val());
    let suppcode = $.trim($('#txtSuppCode').val());
    let storeCode = $.trim($('#txtStoreCode').val());

    if (!storeCode || !invoiceno || !suppcode) {
        purchaseLoadedTransactionNo = '';
        $('#btnEdit').prop('disabled', true);
        if (typeof done === 'function') done(false);
        purchaseAlert('Store, Transaction No and Supplier are required to load Purchase.', '#txtTransNo');
        return;
    }

    if (purchaseInvoiceSearchRequest && purchaseInvoiceSearchRequest.readyState !== 4) {
        purchaseInvoiceSearchRequest.abort();
    }

    purchaseInvoiceSearchRequest = $.ajax({
        type: 'GET',
        url: '/Purchase/GetPurchaseInvoice',
        data: {
            suppcode: suppcode,
            Invoiceno: invoiceno,
            storeCode: storeCode
        },
        dataType: 'json',
        cache: false
    }).done(function (data) {
        if (!data || !data.length) {
            purchaseLoadedTransactionNo = '';
            $('#btnEdit').prop('disabled', true);
            if (typeof done === 'function') done(false);
            purchaseAlert('Purchase data not found for selected Store and Transaction No.', '#txtTransNo');
            return;
        }

        bindInvoiceItems(data);
        $('#txtTransNo').val(invoiceno);
        purchaseLoadedTransactionNo = invoiceno;
        $('#hdnTrantype').val('New');
        $('#btnEdit').prop('disabled', false);

        if (typeof done === 'function') done(true);
    }).fail(function (xhr, status) {
        if (status === 'abort') return;

        purchaseLoadedTransactionNo = '';
        $('#btnEdit').prop('disabled', true);

        var message = xhr && xhr.responseJSON && xhr.responseJSON.message
            ? xhr.responseJSON.message
            : 'Unable to load Purchase data.';

        if (typeof done === 'function') done(false);
        purchaseAlert(message, '#txtTransNo');
    });
}

function searchInvoiceno() {
    triggerInvoiceSearch();
}

function formatPurchaseScreenDate(value) {
    if (!value) return '';

    if (typeof value === 'string' && value.indexOf('/Date(') === 0) {
        var ticks = parseInt(value.replace('/Date(', '').replace(')/', ''), 10);
        var mvcDate = new Date(ticks);
        if (!isNaN(mvcDate.getTime())) {
            return String(mvcDate.getDate()).padStart(2, '0') + '-' +
                String(mvcDate.getMonth() + 1).padStart(2, '0') + '-' +
                mvcDate.getFullYear();
        }
    }

    var text = $.trim(String(value));
    var iso = /^(\d{4})-(\d{1,2})-(\d{1,2})/.exec(text);
    if (iso) {
        return String(parseInt(iso[3], 10)).padStart(2, '0') + '-' +
            String(parseInt(iso[2], 10)).padStart(2, '0') + '-' + iso[1];
    }

    var normal = /^(\d{1,2})[-\/](\d{1,2})[-\/](\d{4})/.exec(text);
    if (normal) {
        return String(parseInt(normal[1], 10)).padStart(2, '0') + '-' +
            String(parseInt(normal[2], 10)).padStart(2, '0') + '-' + normal[3];
    }

    return text.substring(0, 10);
}

function bindInvoiceItems(data) {

    let language = $('#hdnLanguage').val();
    let $tbody = $('#PurchaseTable tbody');
    $tbody.find('tr:gt(0)').remove();
    if (!data || data.length === 0) return;

    //Template row ko chhod ke baaki sab remove karo


    //Jitne data rows chahiye utne add karo
    let existingRows = $tbody.find('tr').length;
    let requiredRows = data.length + 1;

    if (requiredRows > existingRows) {
        addRows(requiredRows - existingRows);
    }

    let header = data[0];
    $("#txtInvNo").val(header.Ds_InvoiceNo || '');
    $('#txtSuppCode').val(header.SUPP_CODE || $('#txtSuppCode').val());
    $('#txtSuppName').val(header.SUPP_NAME || $('#txtSuppName').val());
    $('#txtMobileNo').val(header.Phone || '');
    $('#txtInvDate').val(formatPurchaseScreenDate(header.Ds_Date) || $('#txtInvDate').val());
    $('#txtTransactionDate').val(formatPurchaseScreenDate(header.Ds_Date) || $('#txtTransactionDate').val());
    $('#ddnInvoiceType').val(header.InvType);
    $('#txtDiscPer').val(header.DiscPer);
    $('#txtDiscAmt').val(header.DiscAmt);
    $('#txtFreePer').val(header.FreePer);
    $('#txtFreeAmt').val(header.FreeAmt);
    $('#txtNetTotalCost').val(
        (parseFloat(header.NetTotal) || 0).toFixed(3)
    );

    $('#txtNetTotalSale').val(
        (parseFloat(header.NetTotalSale) || 0).toFixed(3)
    );

    $('#txtGrandTotalWholesale').val(
        (parseFloat(header.NetTotalWholeSale) || 0).toFixed(3)
    );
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

        let profit = parseFloat(item.ProfitPer) || 0;
        let wholesalePrice =
            parseFloat(item.WholeSalePrice) || sale;

        let totalWholesale =
            parseFloat(item.TotalWholeSale);

        if (isNaN(totalWholesale)) {
            totalWholesale = qty * wholesalePrice;
        }

        // ============== SET VALUES =================
        $row.find('input[name="txtLN"]').val(i + 1);
        $row.find('input[name="txtfreeQty"]').val(item.Freeqty);
        $row.find('input[name="txtItemCode"]').val(item.BarCode);
        $row.find('input[name="txtItemName"]').val(name);
        $row.find('input[name="txtUOM"]').val(item.UOM);
        $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
        $row.find('input[name="lblgridcostForCal"]').val(costforCal.toFixed(3));
        $row.find('input[name="txtUnitPrice"]').val(sale.toFixed(3));
        $row.find('input[name="txtQty"]').val(qty);
        $row.find('input[name="txtProfitPer"]').val(profit.toFixed(3));
        $row.find('input[name="txtWholesalePrice"]').val(wholesalePrice.toFixed(3));
        $row.find('input[name="txttotalWholesale"]').val(totalWholesale.toFixed(3));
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
    $tbody.find('tr:last input[name="txtItemCode"]').focus();
}

function BindMaxInvoiceNo(done) {
    var storeCode = $.trim($('#txtStoreCode').val());
    var storeName = $.trim($('#txtStoreName').val());

    if (!storeCode || !storeName) {
        $('#txtTransNo').val('');
        if (typeof done === 'function') done(false);
        return;
    }

    if (purchaseNextNoRequest && purchaseNextNoRequest.readyState !== 4) {
        purchaseNextNoRequest.abort();
    }

    var requestedStoreCode = storeCode;
    $('#txtTransNo').val('');
    purchaseLoadedTransactionNo = '';
    $('#hdnTrantype').val('New');
    $('#btnEdit').prop('disabled', true);

    purchaseNextNoRequest = $.ajax({
        type: 'GET',
        url: '/Purchase/MaxInvoiceNo',
        data: { id: 1, storeCode: requestedStoreCode },
        cache: false,
        success: function (data) {
            // Old/stale store response ko current store par bind nahi karna.
            if ($.trim($('#txtStoreCode').val()).toLowerCase() !== requestedStoreCode.toLowerCase()) return;

            if (data && (data.success === true || data.Success === true)) {
                var nextNo = data.nextNo !== undefined ? data.nextNo : data.NextNo;
                $('#txtTransNo').val(nextNo);
                if (typeof done === 'function') done(true);
                return;
            }

            // Backward-safe in case server still returns a plain number.
            if (typeof data === 'number' || /^\d+$/.test(String(data || ''))) {
                $('#txtTransNo').val(data);
                if (typeof done === 'function') done(true);
                return;
            }

            $('#txtTransNo').val('');
            purchaseAlert(data && data.message ? data.message : 'Unable to fetch Transaction No.', '#txtStoreCode');
            if (typeof done === 'function') done(false);
        },
        error: function (xhr, status) {
            if (status === 'abort') return;
            if ($.trim($('#txtStoreCode').val()).toLowerCase() !== requestedStoreCode.toLowerCase()) return;

            $('#txtTransNo').val('');
            purchaseAlert('Unable to fetch Transaction No.', '#txtStoreCode');
            if (typeof done === 'function') done(false);
        }
    });
}
function BindSupplierList() {
    let language = $('#hdnLanguage').val();
    $("#txSupplierSearch").val('');
    $('#SupplierModal').modal('show');
    $.ajax({
        type: 'GET',
        url: '/Purchase/GetSupplierList',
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
        <tr class="supplier-row text-center"  data-code="${item.SUPP_CODE}"   data-name="${name}"    data-phone="${item.Phone}">            
            <td>
                <input type="text"  class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${item.SUPP_CODE}"  readonly />
            </td>
            <td> <input type="text"  class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${name}"   readonly />
           </td>
            <td> <input type="text"  class="form-control form-control-sm supp-code-input shadow-none border-0 bg-transparent text-center"
                       value="${item.Phone}"     readonly />
           </td>
        </tr>
    `);
            });
            $('#SupplierModal').on('shown.bs.modal', function () {
                $('#txSupplierSearch').focus();
            });
        }
    });
}

$(document).on('dblclick', '.supplier-row', function () {
    $('#txtSuppCode').val($(this).data('code'));
    $('#txtSuppName').val($(this).data('name'));
    $('#txtMobileNo').val($(this).data('phone'));
    $('#SupplierModal').modal('hide');
    BindMaxInvoiceNo(function () {
        purchaseFocus('#txtInvNo');
    });
});

function ItemSearchClick(btn) {

    currentPurchaseRow = $(btn).closest('tr');
    var rowIndex = currentPurchaseRow.index();
    $("#hdnrowIndex").val(rowIndex);
    var language = $("#hdnLanguage").val();
    var suppcode = $("#txtSuppCode").val();
    $("#txItemSearch").val('');
    $.ajax({
        type: 'GET',
        url: '/Purchase/ItemSearch',
        data: { suppcode: suppcode },
        dataType: 'json',

        success: function (data) {

            var table = $("#PurchaseItemSearchTable tbody");
            table.empty();

            if (!data || data.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
                tbody.append(`<tr><td colspan="6" class="text-center">${msg}</td></tr>`);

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
            swal({
                title: "Record Not Found",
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
        url: '/Purchase/ItemSearch',
        data: {
            suppcode: suppcode,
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
    ;

    var rowindex = $("#hdnrowIndex").val();

    //  index 
    currentPurchaseRow = $("#PurchaseTable tbody tr").eq(rowindex);

    var row = $(e.target).closest('tr');

    var itemCode = row.children('td').eq(1).text().trim();

    $("#txtbarcode").val(itemCode);

    currentPurchaseRow.find(".txtItemCode").val(itemCode).focus();
    currentPurchaseRow.find(".txtQty").focus();

    $('#PurchaseItemSearchModal').modal('hide');
});

$('#txItemSearch').on('input', function (evt) {

    var language = $("#hdnLanguage").val();
    var search = $("#txItemSearch").val().trim();
    var suppcode = $("#txtSuppCode").val();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { suppcode: suppcode, search: search },
        url: '/Purchase/ItemBarcodeSearch',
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
                var Costprice = parseFloat(data[i].Product_SalePrice || 0).toFixed(3);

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
            msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
            swal({
                title: msg,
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


// Wait until DOM is loaded
$(document)
    .off('click.purchaseEdit', '#btnEdit')
    .on('click.purchaseEdit', '#btnEdit', function () {
        var transNo = $.trim($('#txtTransNo').val());
        var hasGridData = $('#PurchaseTable tbody input[name="txtItemCode"]').filter(function () {
            return $.trim($(this).val()) !== '';
        }).length > 0;

        if (!transNo || purchaseLoadedTransactionNo !== transNo || !hasGridData) {
            purchaseAlert('Select and load a Purchase transaction before Edit.', '#BtnTrans');
            return;
        }

        $('#hdnTrantype').val('Edit');
        $('#btnSave').prop('disabled', false);
        purchaseFocus('#txtInvNo');
    });

$('input[type=text]:visible:not([readonly]), select:visible').on("keydown", function (e) {

    if (e.which === 13) {


        if ($.inArray($(this).attr('id'), ['txtStoreCode', 'txtSuppCode', 'txtInvNo', 'txtInvDate']) >= 0) return;

        e.preventDefault();

        var $inputs = $('input[type=text]:visible:not([readonly]), select:visible');
        var index = $inputs.index(this);

        $inputs.eq(index + 1).focus().select();
    }
});
$(document).on('keydown', '#PurchaseTable input[type=text]:visible:not([readonly]):not(:disabled)', function (e) {

    if (e.key === "Enter") {
        e.preventDefault();

        let $inputs = $('#PurchaseTable input[type=text]:visible:not([readonly]):not(:disabled)');
        let index = $inputs.index(this);

        if (index + 1 < $inputs.length) {
            $inputs.eq(index + 1).focus().select();
        }
    }
}
);

function selectPurchaseTransactionRow($row) {
    var code = $.trim($row.find('td:eq(0)').text());
    var suppcode = $.trim($row.find('td:eq(2)').text());
    var suppname = $.trim($row.find('td:eq(3)').text());

    if (!code) return;

    $('#txtTransNo').val(code);
    $('#txtSuppCode').val(suppcode);
    $('#txtSuppName').val(suppname);
    purchaseLoadedTransactionNo = '';
    $('#hdnTrantype').val('New');
    $('#btnEdit').prop('disabled', true);

    var modalClosed = false;
    var loadFinished = false;
    var loadOk = false;

    function finishTransactionSelection() {
        if (!modalClosed || !loadFinished) return;
        purchaseFocus(loadOk ? '#btnEdit' : '#txtTransNo', false);
    }

    $('#ModalTransactionNumbers')
        .off('hidden.bs.modal.purchaseTransactionSelect')
        .one('hidden.bs.modal.purchaseTransactionSelect', function () {
            modalClosed = true;
            finishTransactionSelection();
        });

    // Grid load modal hidden event par depend nahi karega.
    triggerInvoiceSearch(function (ok) {
        loadOk = ok === true;
        loadFinished = true;
        finishTransactionSelection();
    });

    $('#ModalTransactionNumbers').modal('hide');

    window.setTimeout(function () {
        if (!$('#ModalTransactionNumbers').is(':visible')) {
            modalClosed = true;
            finishTransactionSelection();
        }
    }, 350);
}

$(document).on('click', '.row_tranno', function () {
    $(this).addClass('table-warning').siblings().removeClass('table-warning');
});

$(document).on('dblclick', '.row_tranno', function () {
    selectPurchaseTransactionRow($(this));
});

$(document).on('keydown', '.row_tranno', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        selectPurchaseTransactionRow($(this));
    }
});

$('#BtnTrans').on('click', function (e) {
    e.preventDefault();

    if (!$.trim($('#txtStoreCode').val()) || !$.trim($('#txtStoreName').val())) {
        purchaseAlert('Please select Store first.', '#txtStoreCode');
        return;
    }

    $('#searchSuppCode,#searchtranSuppName,#searchTranNo,#searchInvoiceNo').val('');

    purchaseLoadedTransactionNo = '';
    $('#hdnTrantype').val('New');
    $('#btnEdit').prop('disabled', true);

    // Project Bootstrap 4.6 use karta hai, isliye jQuery modal API hi use hogi.
    $('#ModalTransactionNumbers')
        .off('shown.bs.modal.purchaseTransaction')
        .one('shown.bs.modal.purchaseTransaction', function () {
            purchaseFocus('#searchTranNo');
        })
        .modal('show');

    searchTransactions(1, false);
});

$(document).on('keydown', '#searchTranNo,#searchInvoiceNo,#searchSuppCode,#searchtranSuppName', function (e) {
    if (e.key === 'Enter' || e.which === 13) {
        e.preventDefault();
        searchTransactions(1, true);
    }
});

function searchTransactions(page, focusFirstRow) {
    page = page || 1;

    if (!$.trim($('#txtStoreCode').val()) || !$.trim($('#txtStoreName').val())) {
        purchaseAlert('Please select Store first.', '#txtStoreCode');
        return;
    }

    if (purchaseTransactionSearchRequest && purchaseTransactionSearchRequest.readyState !== 4) {
        purchaseTransactionSearchRequest.abort();
    }

    purchaseTransactionSearchRequest = $.ajax({
        url: '/Purchase/SearchTransactions',
        type: 'GET',
        data: {
            tranNo: $.trim($('#searchTranNo').val()),
            suppCode: $.trim($('#searchSuppCode').val()),
            SuppName: $.trim($('#searchtranSuppName').val()),
            invoiceNo: $.trim($('#searchInvoiceNo').val()),
            storeCode: $.trim($('#txtStoreCode').val()),
            page: page,
            pageSize: 10
        },
        success: function (result) {
            $('#transactionTableDiv').html(result);

            var $rows = $('#transactionTableDiv .row_tranno');
            $rows.attr('tabindex', '0');

            if (!$('#ModalTransactionNumbers').hasClass('show')) {
                $('#ModalTransactionNumbers').modal('show');
            }

            if (focusFirstRow === true && $rows.length) {
                $rows.first().addClass('table-warning');
                purchaseFocus($rows.first(), false);
            }
        },
        error: function (xhr, status) {
            if (status === 'abort') return;
            purchaseAlert('Error loading purchase transactions.', '#searchTranNo');
        }
    });
}

$('#txtInvNo').on('change', function () {
    var language = $("#hdnLanguage").val();
    var invoiceNo = $(this).val().trim();
    var suppcode = $('#txtSuppCode').val().trim();

    //  Empty check (important)
    if (invoiceNo === '' || suppcode === '') {
        return;
    }

    $.ajax({
        url: '/Purchase/CheckInvoiceDuplicate',
        type: 'GET',
        data: {
            supplierCode: suppcode,
            invoiceNo: invoiceNo,
            storeCode: $.trim($('#txtStoreCode').val())

        },
        success: function (res) {


            if (res.data >= 1) {
                message = language == "arb"
                    ? "رقم الفاتورة مكررة...!!!"
                    : "Duplicate invoice number..!!!";
                swal({
                    text: res.message,
                    icon: "error",
                    button: "OK",
                    closeOnClickOutside: false,
                    closeOnEsc: false,
                    timer: 2000
                }).then(function () {

                    $('#txtInvNo').val('');

                    //  slight delay (focus issue fix)
                    setTimeout(function () {
                        $('#txtInvNo').focus();
                    }, 100);
                });

            } else {

                //  smooth focus shift
                setTimeout(function () {
                    $('#txtDiscPer').focus().select();
                }, 100);
            }
        },
        error: function () {

            swal({
                title: 'Error',
                text: 'Error checking invoice.',
                icon: "error",
                button: "OK",
                closeOnClickOutside: false,
                closeOnEsc: false,
                timer: 2000
            }).then(function () {

                $('#txtInvNo').val('');

                //  slight delay (focus issue fix)
                setTimeout(function () {
                    $('#txtInvNo').focus().select();
                }, 100);
            });

        }
    });
});
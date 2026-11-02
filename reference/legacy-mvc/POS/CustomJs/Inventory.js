
let currentPurchaseRow = null;


function initPurchase() {
    today();
   
    $("#txtTransactionDate").val(today());
    addRows(10);
    bindEvents();
    BindMaxInvoiceNo();
    $("#btnEdit").prop('disabled', true);
    setTimeout(function () {
        $('#PurchaseTable tbody tr:first')
            .find('input[name="txtItemCode"]')
            .focus();
    }, 100);
}
function today() {
    let d = new Date();
    let day = String(d.getDate()).padStart(2, '0');
    let month = String(d.getMonth() + 1).padStart(2, '0');
    let year = d.getFullYear();
    return `${day}-${month}-${year}`;
}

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
} function BindMaxInvoiceNo() {
    var id = 1;
    $.ajax({

        type: 'GET',
        url: '/Inventory/MaxInvoiceNo',
        data: { id },
        cache: false,
        success: function (data) {

            $('#txtTransNo').val(data);
        },
        error: function (xhr) {
            console.log(xhr.responseText);
            alert("Unable to fetch Invoice No");
        }
    });
}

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

    // 🔥 MAX LIMIT (99%)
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

            // 🔥 99% se upar allow nahi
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
    // ✅ Final Net Total
    let netTotal = grandTotal - discAmt;

    $('#txtNetTotalCost').val(netTotal.toFixed(3));
    $('#txtNetTotalSale').val(grandTotalsale);
}

$(document).on('input focusout', 'input[name="txtQty"]', function () {
    let $row = $(this).closest('tr');
    let ItemCode = $row.find('input[name="txtItemCode"]').val();

    if (!ItemCode) return;
    let qty = parseFloat($row.find('input[name="txtQty"]').val());
    if (qty == 0) {
        $row.find('input[name="txtQty"]').val('');
        calculateGrandTotal();
        return;
    }
    if (isNaN(qty)) {
        $row.find('input[name="txttotalcost"]').val("0.000");
        $row.find('input[name="txttotalsale"]').val("0.000");
        calculateGrandTotal();
        return;
    }
    calculateRowTotal($row);
});
function calculateRowTotal($row) {
    
    let qty = parseFloat($row.find('input[name="txtQty"]').val()) || 0;
    let freeQty = parseFloat($row.find('input[name="txtfreeQty"]').val()) || 0;
    let cost = parseFloat($row.find('input[name="lblgridcostForCal"]').val()) || 0;
    if (freeQty > 0) {
        cost = ((cost * qty) / (qty + freeQty)).toFixed(3);
        $row.find('input[name="txtUnitCost"]').val(cost);
    } else {
        cost = parseFloat($row.find('input[name="txtUnitCost"]').val()) || 0;
    }
    let sale = parseFloat($row.find('input[name="txtUnitPrice"]').val()) || 0;
    let total = (qty  * cost);
    let totalsale = qty * sale;  
    $row.find('.txttotalcost').val(total.toFixed(3));
    $row.find('input[name="txttotalsale"]').val(totalsale.toFixed(3));
    let freePer = parseFloat($('#txtFreePer').val()) || 0;
    let freeAmt = parseFloat($('#txtFreeAmt').val()) || 0;
   calculateGrandTotal();
}
function calculateGrandTotal() {
    
    let grandTotal = 0;
    let grandTotalsale = 0;
    let grandTotalFreeamt = 0;
    let grandTotalCost = 0;
    let grandTotalFreePer = 0;
    
    $('#PurchaseTable tbody tr').each(function () {
        let rowqty = parseFloat($(this).find('input[name="txtQty"]').val()) || 0;
        let rowfreeqty = parseFloat($(this).find('input[name="txtfreeQty"]').val()) || 0;
        let rowTotal = parseFloat($(this).find('input[name="txttotalcost"]').val()) || 0;
        let rowTotalsale = parseFloat($(this).find('input[name="txttotalsale"]').val()) || 0;
        let rowTotalcost = parseFloat($(this).find('input[name="txtUnitCost"]').val()) || 0;
        let rowTotalcostForCal = parseFloat($(this).find('input[name="lblgridcostForCal"]').val()) || 0;
        let totalQty = rowqty + rowfreeqty;
        grandTotal += rowTotal;
        grandTotalsale += rowTotalsale;
        grandTotalFreeamt += (rowTotalcostForCal - rowTotalcost) * totalQty;
        grandTotalCost += (rowTotalcostForCal * totalQty);
    });

    //grandTotalsale = salePriceConverter(grandTotalsale);
    grandTotalFreePer = (grandTotalFreeamt / grandTotalCost) * 100;
    $('#txtGrandTotalCost').val(grandTotal.toFixed(3));
    $('#txtGrandTotalSale').val(grandTotalsale.toFixed(3));
    $('#txtFreeAmt').val(grandTotalFreeamt.toFixed(3));
    $('#txtFreePer').val(grandTotalFreePer.toFixed(3));

    // dicount
    let discPer = parseFloat($('#txtDiscPer').val()) || 0;
    let discAmt = parseFloat($('#txtDiscAmt').val()) || 0;
    if (grandTotal > 0) {
        discPer = (discAmt / grandTotal) * 100;
        $('#txtDiscPer').val(discPer.toFixed(3));

        discAmt = (grandTotal * discPer) / 100;
        $('#txtDiscAmt').val(discAmt.toFixed(3));
    }
    let netTotal = grandTotal - discAmt;
    $('#txtNetTotalCost').val(netTotal.toFixed(3));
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
    let $row = $(ele).closest("tr");
    let code = $(ele).val().trim();
    var iRowIndex = $(ele).closest("tr").index();
    if (!code) return;

    $.ajax({
        type: "GET",
        url: "/Inventory/GetItem",
        data: { code: code },   // ✅ FIX
        success: function (res) {

            if (!res || res.length === 0) {
                let msg = (language === "en") ? 'Record Not Found' : 'السجل غير موجود';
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
            let dupRow = findDuplicateRow($row, item.BarCode);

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
            $row.find('input[name="txtLN"]').val(parseInt(iRowIndex) + 1);
            $row.find('input[name="txtItemCode"]').val(item.BarCode);
            $row.find('input[name="txtItemName"]').val(item.Product_NameArb);
            $row.find('input[name="txtUOM"]').val(item.UOM);
            $row.find('input[name="txtUnitCost"]').val(cost.toFixed(3));
            $row.find('input[name="lblgridcostForCal"]').val(cost.toFixed(3));
            $row.find('input[name="txtUnitPrice"]').val(sale.toFixed(3));
            $row.find('input[name="txtQty"]').focus();
            let qty = parseFloat($row.find('input[name="txtQty"]').val());
            $row.find('input[name="lblbarcodehide"]').val(barcode);
            $row.find('input[name="lblUOMid"]').val(uomid);
            $row.find('input[name="lblgridGroupcode"]').val(groupcode);
            // Qty ya Cost null / NaN ho to
            if (isNaN(qty) || qty <= 0 || isNaN(cost)) {
                $row.find('input[name="txttotalcost"]').val('0.000');
                $row.find('input[name="txttotalsale"]').val('0.000');
                let totalRows = $("#PurchaseTable tbody tr").length;
                if (iRowIndex === totalRows - 1) {
                    addRows(1);
                }
                return;
            }

            let total = qty * cost;
            let totalsale = qty * sale;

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
 
  
    if (!OnSaveItemsValidation()) {
        return false;
    }
    var btn = $(this);

    btn.prop('disabled', true);   // Disable button
    let header = {
        Ds_TransNo: $("#txtTransNo").val(),
        Tran_Date: $("#txtTransactionDate").val(),
        NetTotal: parseFloat($("#txtNetTotalCost").val()) || 0,
        NetTotalSale: parseFloat($("#txtNetTotalSale").val()) || 0,
        TransType: tranType,
    };
    let details = [];

    $("#PurchaseTable tbody tr").each(function () {

        let $tr = $(this);
        let itemCode = $tr.find(".txtItemCode").val();
        if (!itemCode) return;

        details.push({
            Sno: $tr.find(".txtLN").val(),
            Ds_ProdID: $tr.find(".lblbarcodehide").val(),
            Ds_PName: $tr.find(".txtItemName").val(),
            Ds_Qty: Number($tr.find(".txtQty").val() || 0),
            Product_CostPrice: Number($tr.find(".txtUnitCost").val() || 0),
            Ds_Rate: Number($tr.find(".txtUnitPrice").val() || 0),
            UOM: $tr.find(".txtUOM").val(),
            Ds_BarCode: itemCode,
            UOM_ID: $tr.find(".lblUOMid").val(),
            group_code: $tr.find(".lblgridGroupcode").val(),
            Ds_Total: Number($tr.find(".txttotalcost").val() || 0),
            TotalSale: Number($tr.find(".txttotalsale").val() || 0),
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
        return;
    }

    header.listDetailViewModel = details;

    $.ajax({
        type: "POST",
        url: "/Inventory/Index",
        contentType: "application/json",
        data: JSON.stringify(header),
        success: function (result) {
            if (result.success) {
                $("#txtTransNo").val(result.tranNo);
                swal({
                    title: result.message,
                    icon: "success",
                    timer: 2000
                });
                
            } else {
                btn.prop('disabled', false);
                swal({
                    title: "Failed: " + result.message,
                    icon: "error",
                    timer: 2000
                });               
            }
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

let isSearching = false;
function triggerInvoiceSearch() {
    if (isSearching) return; // prevent double call
    isSearching = true;
    searchInvoiceno();
    setTimeout(() => {
        isSearching = false;
    }, 500);
}
function searchInvoiceno() {    
    let invoiceno = $('#txtTransNo').val().trim();
    if (!invoiceno ) return;
    $.ajax({
        type: 'GET',
        url: '/Inventory/GetPurchaseInvoice',
        data: {
            Invoiceno: invoiceno
        },
        dataType: 'json',
        success: function (data) {
            if (!data || data.length === 0) {
                return;
            }
            bindInvoiceItems(data);
            $('#txtTransNo').val(invoiceno);
        },
        error: function () {
            //swal({
            //    title: "Record Not Found",
            //    icon: "error",
            //    button: "OK",
            //    timer: 2000
            //});
        }
    });
}
function bindInvoiceItems(data) {
    
    let language = $('#hdnLanguage').val();
    let $tbody = $('#PurchaseTable tbody');
    $tbody.find('tr:gt(0)').remove();
    if (!data || data.length === 0) return;

    // 🔹 Template row ko chhod ke baaki sab remove karo


    // 🔹 Jitne data rows chahiye utne add karo
    let existingRows = $tbody.find('tr').length;
    let requiredRows = data.length + 1;

    if (requiredRows > existingRows) {
        addRows(requiredRows - existingRows);
    }
    
    let header = data[0];
    // 🔹 Ab safely data bind karo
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
        let total = parseFloat(item.Ds_Total) || 0;
        let totalsale = parseFloat(item.TotalSale) || 0;

        // ============== SET VALUES =================
        $row.find('input[name="txtLN"]').val(i + 1);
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
    $tbody.find('tr:last input[name="txtItemCode"]').focus();
}

function ItemSearchClick(btn) {
    
    currentPurchaseRow = $(btn).closest('tr');
    var rowIndex = currentPurchaseRow.index();      
    $("#hdnrowIndex").val(rowIndex);
    var language = $("#hdnLanguage").val();
    var suppcode = "0001";    
    $("#txItemSearch").val('');
    $.ajax({
        type: 'GET',
        url: '/Inventory/ItemSearch',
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

$("#PurchaseItemSearchTable").dblclick(function (e) {   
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
    var suppcode = "0001";
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { suppcode: suppcode, search: search },
        url: '/Inventory/ItemBarcodeSearch',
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
document.addEventListener("DOMContentLoaded", function () {
    document.getElementById("btnEdit").addEventListener("click", function () {
        // Set the hidden input value
        document.getElementById("hdnTrantype").value = "Edit";      
        
        $("#btnSave").prop('disabled', false);
        // Optional: check in console
        console.log("Hidden input value set to:", document.getElementById("hdnTrantype").value);
    });
});

$('input[type=text]:visible:not([readonly]), select:visible').on("keydown", function (e) {

    if (e.which === 13) {

       
        if ($(this).attr('id') === 'txtInvNo') return;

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

$(document).on('dblclick', '.row_tranno', function () {
    var code = $(this).find("td:eq(0)").text().trim();
    var suppcode = $(this).find("td:eq(2)").text().trim();
    var suppname = $(this).find("td:eq(3)").text().trim();
    $('#txtTransNo').val(code);
    $("#txtSuppCode").val(suppcode);
    $("#txtSuppName").val(suppname);
    $('#ModalTransactionNumbers').modal('hide');
    $('#btntransclose').trigger('click');
    triggerInvoiceSearch();
    $("#btnEdit").prop('disabled', false);
});


$("#BtnTrans").on("click", function (e) {

    e.preventDefault();   // agar form ke andar hai to reload roke   
    $("#searchTranNo").val('');  
    searchTransactions(1);
    $('#ModalTransactionNumbers').on('shown.bs.modal', function () {
        $('#searchTranNo').focus();
    });
  
});
function searchTransactions(page = 1) {
    $.ajax({
        url: '/Inventory/SearchTransactions',
        type: 'GET',
        data: {
            tranNo: $('#searchTranNo').val(),
            page: page,
            pageSize: 10
        },
        success: function (result) {
            // Modal show only if not already visible
            if (!$('#ModalTransactionNumbers').hasClass('show')) {
                var modal = new bootstrap.Modal(document.getElementById('ModalTransactionNumbers'));
                modal.show();               
            }
            $('#transactionTableDiv').html(result);
            $('#searchTranNo').focus();
        },
        error: function () {
            alert("Error loading transactions");
        }
    });
}
$('#searchTranNo').on('input', function (evt) {
    searchTransactions(1);
})

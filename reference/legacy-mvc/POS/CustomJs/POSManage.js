var selectionMode = false;
var selectedRow = -1;
var currentElement = '';
var isModalActive = false;
var currentTableID = '';
var isNumClicked = false;
var isGenItemClicked = false;

$(document).ready(function () {
    $("#txtbarcode").focus();
    autoCompleteOff();
    RowCLICK();
    NetTotal();
    Enterdate();
    BindShiftNo();
    BindInvoiceNo();
    $('#BindItemSearchModal').on('hidden.bs.modal', function () {
        currentTableID = '';
        selectedRow = -1;
        $("#txtbarcode").focus();
    });
    $('#BindReprintInvoiceModal').on('hidden.bs.modal', function () {
        currentTableID = '';
        selectedRow = -1;
        $("#txtRepInvPosno").focus();
    });
    $('#BindReturnInvoiceModal').on('hidden.bs.modal', function () {
        currentTableID = '';
        selectedRow = -1;
        $("#txtRetInvPosno").focus();
    });
    $('#BindZReadingModal').on('hidden.bs.modal', function () {
        currentTableID = '';
        selectedRow = -1;
        $("#txtRepzPosno").focus();
    });
});

// Handle ALL keypad buttons
$(document).on('pointerdown', '.numBtn, #btnBackspace', function () {
    isNumClicked = true;
});
$(document).on('pointerup pointercancel', function () {
    isNumClicked = false;
});

document.addEventListener('keydown', function (event) {

    var isCustNameFocused = ($('#txtCustomerName').is(":focus"));
    if (!isModalActive) {
        if (!isCustNameFocused) {
            if (event.code == 'Enter') {
                if ($('#txtbarcode').is(":focus")) {
                    ChangeBarcode();
                }
                else if ($('#txtqty').is(":focus")) {
                    $('#txtbarcode').focus();
                    $('#txtbarcode').select();
                }
                //else if ($('#txtcustno').is(":focus")) {
                else if ($('#txtCustMobNo').is(":focus")) {
                    //ShareholderlimtChecker();
                    //var Custno = $('#txtcustno').val();
                    var Custno = $('#txtCustMobNo').val();
                    BindCustomerNo(Custno)
                }
            }
            else if (event.code == 'KeyR') {
                $('#txtbarcode').focus();
                $('#txtbarcode').select();
            }
            else if (event.code == 'KeyQ') {
                $('#txtqty').focus();
                $('#txtqty').select();
            }
            else if (event.code == 'KeyM') {
                //$('#txtcustno').focus();
                $('#txtCustMobNo').focus();
                //$('#txtcustno').select();
                $('#txtCustMobNo').select();
            }
            else if (event.code == 'KeyL') {
                $('#mytable').find("tr")[selectedRow + 1].click();
                //selectionMode = true;
            }
            else if (event.code == 'KeyA') {
                $('#repeatItem').click();
            }
            else if (event.code == 'KeyT') {
                $('#cancelItem').click();
            }
            else if (event.code == 'KeyI') {

                $('#cancelInv').click();
            }
            else if (event.code == 'KeyJ') {
                // alert("HOLD INVOICE 1 click");
                $('#hold1').click();
            }
            else if (event.code == 'KeyN') {
                // alert("HOLD INVOICE 2 click");
                $('#hold2').click();
            }
            else if (event.code == 'KeyO') {
                // alert("HOLD INVOICE 3 click");
                $('#hold3').click();
            }
            else if (event.code == 'KeyX') {
                //alert("Invoice Return click");
                $('#returnInv').click();
            }
            else if (event.code == 'KeyW') {
                //   alert("Open Cash click");
                $('#openCash').click();
            }
            else if (event.code == 'KeyP') {
                // alert("Reprint Invoice click");
                $('#rePrintInv').click();
            }
            else if (event.code == 'KeyY') {
                //alert(" Reprint Z click");
                $('#rePrintZ').click();
            }
            else if (event.code == 'KeyS') {
                //alert("Price checker click");
                $('#priceCheck').click();
            }
            else if (event.code == 'KeyG') {
                //alert("Price checker click");
                $('#GeneralItem').click();
            }
            //else if (event.code == 'KeyF') {
            //    //alert("Price checker click");
            //    $('#labour').click();
            //}
            else if (event.code == 'F12') {
                // alert("logout click");
                $('#btnLogout').click();
            }
            else if (event.code == 'PageUp') {
                // alert("Xreading click");
                $('#xReading').click();
            }
            else if (event.code == 'PageDown') {
                //alert("Zreading click");
                $('#zReading').click();
            }
            else if (event.code == 'End') {
                //alert("Payment click"); 
                paymentmodal();
            }
        }
        else {
            if (event.code == 'Enter') {
                $('#txtbarcode').focus();
                $('#txtbarcode').select();
            }
        }
    }
    else {
        if (event.code == 'Enter' && (currentTableID == 'ItemSearchTable' || currentTableID == 'RetinvTable' || currentTableID == 'ReprintinvTable' || currentTableID == 'DaySummaryTable')) {
            if (currentTableID == 'ItemSearchTable') {
                if (selectedRow > 1) {
                    var row = document.getElementById(currentTableID).children[1].children[selectedRow];
                    //alert(row.children[1].innerHTML.trim());
                    $("#txtbarcode").val(row.children[1].innerHTML.trim());
                    $('#BindItemSearchModal').modal('hide');
                    selectedRow = -1;
                    ChangeBarcode();
                }
            } else if (currentTableID == 'RetinvTable') {
                
                var row = document.getElementById(currentTableID).children[1].children[selectedRow];
                $("#txRetbarcode").val(row.children[1].innerHTML.trim());
                $("#txtretqty").val(row.children[3].innerHTML.trim());
                $("#lblRetqty").val(row.children[3].innerHTML.trim());
                $("#lblSno").val(row.children[0].innerHTML.trim());
                var retbarcode = $("#txRetbarcode").val();
                var retqty = $("#txtretqty").val();
                var sno = row.children[0].innerHTML.trim();
                var retflag = row.children[8].innerHTML.trim();
                if (retflag != 0) {

                    // alert("This Invoice is not Valid for Return..!!!??");
                    swal({
                        title: "This Invoice is not Valid for Return..!!!??",
                        icon: "success",
                        button: "OK",
                        timer: 2000
                    })
                    return;
                }
                if (retqty > 1) {
                    //alert("Enter how much quantity do you want to return ??");
                    swal({
                        title: "Enter how much quantity do you want to return ?? ",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                    $("#txtretqty").select(); $("#txtretqty").focus(); return;
                } else {
                    RetInsertToTempDayTran(retbarcode, retqty, sno);
                }
            }
            else if (currentTableID == 'ReprintinvTable') {
                var row = document.getElementById(currentTableID).children[1].children[selectedRow];
                $("#txtRepInvno").val(row.children[2].innerHTML.trim());
                $('#BindReprintInvoiceModal').modal('hide');
                $("#txtRepInvno").focus();
                currentTableID = '';
                selectedRow = -1;
                $('#iconbtnReprntInv').click();
            }
            else if (currentTableID == 'DaySummaryTable') { }
            else { }
        }
        else if (event.code == 'KeyL' && currentTableID != '') {
            $('#' + currentTableID).find("tr")[selectedRow + 1].click();
        }
    }
});
$('.nav-tabs').click(function () {
    $('.nav-link').on('shown.bs.tab', function (e) {
        var currId = $(e.target).attr("id");
        //alert(currId)
        if (currId = 'CompanyInfotab') {
            $("#txtCompanyName").focus()
        }
        if (currId = 'lblHardwareSetup') {
            $("#txtQuantityLimit").focus()

        }
        if (currId = 'lblOtherSetup') {
            $("#txtReprintInv").focus()
        }
    })
});
$(":input:not([readonly='readonly'])").on('focus', function () {
    currentElement = this.id;
});
$('#btnClear').on('click', function () {
    var value = document.getElementById(currentElement).value;
    document.getElementById(currentElement).value = value.substr(0, value.length - 1);
    $('#' + currentElement).focus();
});
//$('#btnBackspace').on('click', function (e) {
//    var value = document.getElementById(currentElement).value;
//    document.getElementById(currentElement).value = value.substr(0, value.length - 1);
//    $('#' + currentElement).focus();
//});
$(document).on('pointerdown', '#btnBackspace', function (e) {
    isNumClicked = true;
    e.preventDefault();

    var $store = $('#' + currentElement);
    var input = $store[0];

    var start = input.selectionStart;
    var end = input.selectionEnd;
    var value = $store.val();

    if (start !== end) {
        value = value.substring(0, start) + value.substring(end);
        input.setSelectionRange(start, start);
    } else if (start > 0) {
        value = value.substring(0, start - 1) + value.substring(end);
        input.setSelectionRange(start - 1, start - 1);
    }

    $store.val(value);
    $store.focus();

    // RESET
    setTimeout(() => isNumClicked = false, 0);
});

$(document).on('click', '.numBtn', function (e) {
    isNumClicked = true;

    var $store = $('#' + currentElement);
    var input = $store[0];
    var dialed = $(this).text();

    var start = input.selectionStart;
    var end = input.selectionEnd;
    var value = $store.val();

    // APPLY ONLY FOR MOBILE FIELD
    if (currentElement === "txtCustMobNo") {

        // calculate new length after insert
        var newLength = value.length - (end - start) + dialed.length;

        if (newLength > 8) {
            $('#' + currentElement).focus();
            return; // stop if exceeds 8 digits
        }
    }

    var newValue = value.substring(0, start) + dialed + value.substring(end);

    $store.val(newValue);

    var pos = start + dialed.length;
    input.setSelectionRange(pos, pos);

    $store.focus();

    setTimeout(() => isNumClicked = false, 0);
});

$('#btnOK').on('click', function () {
    if (currentElement == 'txtbarcode') {
        ChangeBarcode();
    }
    else if (currentElement == 'txtqty') {
        $('#txtbarcode').focus();
        $('#txtbarcode').select();
        QuantityChecker();
    }
    //else if (currentElement == 'txtitembarcode') {
    //    GetPrice();
    //}
    //else if (currentElement == 'txtcustno') {
    else if (currentElement == 'txtCustMobNo') {
        $('#txtCustBalance').val('');
        $('#txtCustomerName').val('')
        //ShareholderlimtChecker();
        //var Custno = $('#txtcustno').val();
        var Custno = $('#txtCustMobNo').val();
        BindCustomerNo(Custno);
    }
    else if (currentElement == 'txtCustomerName') {
        $('#txtbarcode').focus();
        $('#txtbarcode').select();
    }
});

//$('#txtCustMobNo').on('blur', function () {
//    if (this.value.length === 8) {
//        $('#txtCustBalance').val('');
//        $('#txtCustomerName').val('')
//        var Custno = $('#txtCustMobNo').val();
//        BindCustomerNo(Custno);
//    }
//});

$('#txtCustMobNo').on('input', function () {
    if (this.value.length > 8) {
        this.value = this.value.slice(0, 8);
    }
});

function UpDownArrow() {
    
    //if (isModalActive) {
    //    var rows = document.getElementById(currentTableID).children[1].children;
    //} else {
    //    var rows = document.getElementById("mytable").children[1].children;
    //}

    var table = document.getElementById(isModalActive && currentTableID ? currentTableID : "mytable");
    if (!table || !table.tBodies || !table.tBodies.length) return; var rows = table.tBodies[0].rows;


    document.body.onkeydown = function (e) {
        if (selectionMode) {
            //Prevent page scrolling on keypress
            e.preventDefault();
            //Clear out old row's color
            for (i = 0; i < rows.length; i++) {
                rows[i].style.backgroundColor = "#FFFFFF";
            }
            //Calculate new row
            if (e.keyCode == 38) {
                selectedRow--;
            } else if (e.keyCode == 40) {
                selectedRow++;
            } else { selectionMode = false; }
            if (selectedRow >= rows.length) {
                selectedRow = -1;
            } else if (selectedRow < 0) {
                selectedRow = rows.length - 1;
            }
            //Set new row's color
            rows[selectedRow].style.backgroundColor = "#AED6F1";
            //rows[selectedRow].scrollIntoView(0, 0);
            rows[selectedRow].scrollIntoView({
                behavior: 'smooth',
                block: 'center'
            });
        }
    };
}
function numeric(evt) {
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)))
        return true;
    else {
        //alert('Please Enter Numeric values.');
        return false;
    }
}
//FOR AMOUNT VALIDATION
var specialKeys = new Array();
specialKeys.push(8); //Backspace
function ValidAmount(evt, obj) {
    var charCode = (evt.which) ? evt.which : event.keyCode
    var value = obj.value;
    var dotcontains = value.indexOf(".") != -1;
    if (dotcontains)
        if (charCode == 46) return false;
    if (charCode == 46) return true;
    if (charCode > 31 && (charCode < 48 || charCode > 57))
        return false;
    return true;
}
function RowCLICK() {
    $(" tr").on("click", function () {
        $(this).parents("table").find("tr").not(':first').each(function () {
            $(this).attr("style", "BACKGROUND-COLOR: white;");
        });
        $(this).attr('style', 'background-color:#AED6F1');
        $(this).parents("table").find("tr:first").attr('style', 'background-color:#006699');
        selectedRow = $(this).index();
        selectionMode = true;
        UpDownArrow();
    });
}


function TableScroll() {
    const element = document.getElementById('tableDiv');
    var height = element.scrollHeight;
    element.scrollTo(0, height);
}

function BindShiftNo() {
    var language = $("#hdnLanguage").val();
    var posno = $("#lblposno").text().trim();
    var storecode = $("#lblStorecode").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, posno: posno },
        url: '/POSManageCommand/BindShiftNo',
        success: function (data) {
            if (data != null) {

                $("#shift").text(data);
            }
        },
        error: function () {
            // alert("Record Not Found");
            swal({
                title: "Record Not Found ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            Reset();
        }
    });
}
function BindInvoiceNo() {
    var language = $("#hdnLanguage").val();
    var posno = $("#lblposno").text().trim();
    var storecode = $("#lblStorecode").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, posno: posno },
        url: '/POSManageCommand/BindInvNo',
        success: function (data) {
            if (data != null) {

                $("#invNo").text(data);
            }
        },
        error: function () {
            // alert("Record Not Found");
            swal({
                title: "Record Not Found ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            Reset();
        }
    });
}
function BindCustomerNo(Custno) {
    var language = $("#hdnLanguage").val();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { Custno: Custno },
        url: '/POSManageCommand/BindCustomerNo',
        success: function (data) {
            
            if (data.Customername != null) {

                //$("#txtcustno").val(data.Customerno);
                $("#txtCustMobNo").val(data.MobileNo);
                $("#txtCustomerName").val(data.Customername);
                $("#txtCustBalance").val(data.amt.toFixed(3));
                $("#txtCustomerName").prop("readonly", true);
                //$("#txtcustno").focus();
                $('#txtbarcode').focus();
                $('#txtbarcode').select();
            } else {
                //$("#txtcustno").val('');
                $("#txtCustomerName").val('');
                $("#txtCustBalance").val('0.000');
                //$("#txtcustno").focus();
                $("#txtCustomerName").prop("readonly", false);
                $("#txtCustomerName").focus();
            }
            autoCompleteOff();
        },
        error: function () {
            swal({
                title: "Record Not Found ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            //$("#txtcustno").val('');
            $("#txtCustMobNo").val('');
            $("#txtCustomerName").val('');
            $("#txtCustBalance").val('');
            //$("#txtcustno").focus();
            $("#txtCustMobNo").focus();
        }
    });
}
function AmountConvert(blurBoxID) {
    var Amtv = $('#' + blurBoxID).val();
    if (!Amtv) return;
    var isDecimal = Amtv.includes('.');
    // If isDrcimal is true, return 'Number has a decimal place.'; otherwise, return 'It is a whole number.'
    if (isDecimal) { Amtv = Math.round(Amtv * 1000); }
    else {
        Amtv = Amtv;
    }
    var iTemp = Amtv.toString().replace(/^0+/, ''); // Remove the leading zeros
    Amtv = iTemp;
    if (Amtv.length < 2) {
        if (iTemp > 0) {
            $('#' + blurBoxID).val(parseFloat(Amtv / 1000).toFixed(3));
        }
        else {
            $('#' + blurBoxID).val(parseFloat(Amtv / 1000));
        }
    }
    else if (Amtv.length < 3) {
        $('#' + blurBoxID).val(parseFloat(Amtv / 1000).toFixed(3));
    }
    else {
        if (Amtv.length > 3) {
            $('#' + blurBoxID).val(Amtv.toString().replace(/\B(?=(\d{3})+(?!\d))/g, "."));  // Insert the decimal point
        }
        else {
            Amtv = "0" + Amtv;
            $('#' + blurBoxID).val(Amtv.toString().replace(/\B(?=(\d{3})+(?!\d))/g, "."));  // Insert the decimal point
        }
    }
}
function ChangeBarcode() {

    var ItemType = 0;
    autoCompleteOff();
    selectedRow = -1;
    $("#txtChange").val('0.000');
    $("#txtPaid").val('0.000');
    var language = $("#hdnLanguage").val();
    var barcode = $("#txtbarcode").val();
    var Qty = $("#txtqty").val();
    var storecode = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim()
    var Cashier = $("#lblusername").text().trim()
    //var Custno = $("#txtcustno").val();
    var Custno = $("#txtCustMobNo").val();
    var shift = $("#shift").text().trim();
    var invNo = $("#invNo").text().trim()
    var total = $("#txtTotal").val();
    if (total < 0) {
        $("#txtbarcode").focus();
        $("#txtbarcode").select();
        return;
    }
    if (isGenItemClicked == true) {
        
        AmountConvert('txtbarcode');
        var productSale = $("#txtbarcode").val();

        if (Math.round(productSale * 1000) % 5 !== 0) {

            swal({
                title: "Invailid Amount ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            $("#txtbarcode").focus();
            $("#txtbarcode").select();
            return;
        }
        ItemType = 1;
        barcode = productSale;
    }
    var str = $("#Message").data("value");
    if (str == "ReturnSuccess") {
        // alert("You Can not purchse new item");
        swal({
            title: "You Can not purchse new item ",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        return
    }
    if (Qty <= 0) {
        // alert("Enter  Valid Quantity");
        swal({
            title: "Enter  Valid Quantity ",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtbarcode").val(''); $("#txtqty").val(''); $("#txtqty").focus(); return
    }
    if ($.isNumeric(barcode)) {
        $.ajax({
            type: "POST",
            dataType: "html",
            contentType: 'application/json; charset=utf-8',
            url: "/POSManageCommand/ItemPurchase",
            data: JSON.stringify({
                barcode: barcode.trim(),
                quantity: Qty.trim(),
                storecode: storecode.trim(),
                posno: posno.trim(),
                Cashier: Cashier.trim(),
                Custno: Custno.trim(),
                shift: shift.trim(),
                invNo: invNo.trim(),
                ItemType: ItemType
            }),
            success: function (response) {
                $("#txtbarcode").val('');
                $("#txtbarcode").focus();
                $("#txtqty").val(1);
                isGenItemClicked = false;
                $("#ItemOrderList").html(response);
                RowCLICK();
                UpDownArrow();
                NetTotal();
                TableScroll();
                var str = $("#Message").data("value");
                if (str == "Item Not Found") {
                    swal({
                        title: "Item Not In System Please Contact to Market Manager ",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "Not More Price Limit") {
                    swal({
                        title: "Not More Price Limit",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "NotEnoughStock") {
                    swal({
                        title: "Not Enough Stock",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                }
                let input = document.getElementById("txtbarcode");
                input.onkeypress = null;
                input.onkeypress = function (event) {
                    return numeric(event);
                };
                $('#txtbarcode').focus();
                $('#txtbarcode').select();
            },

            failure: function (response) {
                alert(response.responseText);
            },
            error: function (response) {
                alert(response.responseText);
            }
        });
    }
}

function NetTotal() {
    var table = document.getElementById("mytable");
    sumVal = 0;
    for (var i = 1; i < table.rows.length; i++) {
        sumVal = sumVal + parseFloat(table.rows[i].cells[5].innerHTML);
    }
    var total = parseFloat(sumVal).toFixed(3);
    $("#txtTotal").val(total);
}
function HoldInvoice(i) {
    var language = $("#hdnLanguage").val();
    var storecode = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim();
    if (i != null) {
        $.ajax({
            type: "POST",
            url: "/POSManageCommand/HoldInvoice",
            data: { id: i, storecode: storecode, posno: posno },
            success: function (response) {
                $("#txtbarcode").focus();
                $("#ItemOrderList").html(response);
                RowCLICK();
                UpDownArrow();
                NetTotal();
                TableScroll();

                var str = $("#Message").data("value");
                if (str == "hold" + i + "") {
                    $("#lblHold" + i + "").text('UnHold ' + i + '')
                    swal({
                        title: "Invoice Hold  Successfull!!!",
                        icon: "success",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "Unhold" + i + "") {
                    $("#lblHold" + i + "").text('Hold ' + i + '')
                    swal({
                        title: "Invoice UnHold  Successfull!!!",
                        icon: "success",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "No Item Scan") {
                    swal({
                        title: "No Item Scan",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "One Invoice Already Hold") {
                    swal({
                        title: "One Invoice Already Hold",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                } else if (str == "Permission Denied") {
                    swal({
                        title: "Permission Denied",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    })
                }
                $('#txtbarcode').focus();
                $('#txtbarcode').select();
            }
            ,
            failure: function (response) {
                alert(response.responseText);
            },
            error: function (response) {
                alert(response.responseText);
            }
        });
    }
}

function ItemRepeat() {

    if (!posManageStateLoaded) {
        RunWhenPOSManageStateReady(function () {
            ItemRepeat();
        });

        return;
    }
    var language = $("#hdnLanguage").val();
    var table = document.getElementById("mytable");
    var row = table.rows.length
    if (row <= 1) {
        swal({
            title: "No Item Scan ",
            icon: "error",
            button: "OK",
            timer: 2000
        })
       /* alert("No Item Scan!! ");*/ $("#txtbarcode").val('');
        $("#txtbarcode").focus(); return
    }
    var storecode = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim();
    var total = $("#txtTotal").val();
    if (total < 0) {
        return;
    }
    $.ajax({
        type: "POST",
        url: "/POSManageCommand/ItemRepeat",
        data: { storecode: storecode, posno: posno },
        //  contentType: "application/json; charset=utf-8",
        // dataType: "json",
        success: function (response) {
            autoCompleteOff();
            $("#txtbarcode").focus();
            $("#ItemOrderList").html(response);
            RowCLICK();
            UpDownArrow();
            NetTotal();
            TableScroll();
        }, failure: function (response) {
            alert(response.responseText);
        },
        error: function (response) {
            alert(response.responseText);
        }
    });

}
//Start whole password enter modal section 

var invoiceReprintPolicyBusy = false;
function requestInvoiceReprintPolicy() {
    if (invoiceReprintPolicyBusy) return;
    invoiceReprintPolicyBusy = true;
    $.getJSON('/POSManageCommand/ReprintPasswordPolicy').done(function(policy) {
        if (!policy || !policy.success) {
            swal({ title: (policy && policy.message) || 'Permission Denied', icon: 'error' });
            return;
        }
        if (policy.askPassword !== false) {
            buttonClick('Reprint Invoice', true);
            return;
        }
        $.ajax({ type: 'POST', url: '/POSManageCommand/ReprintInvoice', data: {
            storecode: $('#lblStorecode').text().trim(), posno: $('#lblposno').text().trim(),
            password: '', Sno: 0, Username: $('#lblusername').text().trim(),
            shift: $('#shift').text().trim(), Userid: $('#lbluserid').text().trim()
        }}).done(function(response) {
            if (response !== 'Success') { swal({ title: response || 'Permission Denied', icon: 'error' }); return; }
            $('#hiddenvalue').val('Reprint Invoice');
            currentTableID = '';
            ResetReprintInv();
            $('#ReprintInvoiceModal').off('shown.bs.modal.reprintNoPassword')
                .one('shown.bs.modal.reprintNoPassword', function() {
                    var isAdmin = $('#hdnReprintIsAdmin').val() === '1';
                    $('#txtRepInvStoreno').val($('#lblStorecode').text().trim()).prop('readonly', !isAdmin);
                    $('#txtRepInvPosno').val($('#lblposno').text().trim()).prop('readonly', !isAdmin);
                    if (isAdmin) $('#txtRepInvStoreno').focus().select(); else $('#txtRepInvno').focus();
                    selectedRow = -1;
                }).modal('show');
        }).fail(function() { swal({ title: 'Unable to open invoice reprint. Please retry.', icon: 'error' }); });
    }).fail(function() { swal({ title: 'Unable to read reprint setting. Please retry.', icon: 'error' }); })
      .always(function() { invoiceReprintPolicyBusy = false; });
}

function buttonClick(value, reprintPolicyChecked) {
    if (value === 'Reprint Invoice' && reprintPolicyChecked !== true) {
        requestInvoiceReprintPolicy();
        return;
    }

    if ((value === 'Cancel Invoice' ||
        value === 'Cancel Item') &&
        !posManageStateLoaded) {

        RunWhenPOSManageStateReady(function () {
            buttonClick(value);
        });

        return;
    }
    var language = $("#hdnLanguage").val();
    $("#hiddenvalue").val(value);
    var hiddenvalue = $("#hiddenvalue").val();
    $("#lblmodalheading").text('');
    $("#lblmodalheading").text(value);
    if (language == "arb") {
        if (hiddenvalue == 'Cancel Invoice') {
            $("#lblmodalheading").text(value);
        }
        else if (hiddenvalue == 'Cancel Item') {
            $("#lblmodalheading").text('إلغاء العنصر');
        }
        else if (hiddenvalue == 'XReading') {
            $("#lblmodalheading").text(value);
        }
        else if (hiddenvalue == 'ZReading') {
            $("#lblmodalheading").text(value);
        }
        else if (hiddenvalue == 'Reprint ZReading') {
            $("#lblmodalheading").text(value);
        }
        else if (hiddenvalue == 'Company Info') {
            $("#lblmodalheading").text(value);
            $('#rowUserName').removeAttr("style");
        }
    }
    if (hiddenvalue == 'Company Info') {
        $('#rowUserName').removeAttr("style");
    } else {
        $('#rowUserName').attr("style", "display:none;");
    }
    if (hiddenvalue == 'Cancel Invoice') {
        var table = document.getElementById("mytable");
        var row = table.rows.length
        if (row <= 1) {
            swal({
                title: "No Item Scan",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            /*alert("No Item Scan!! ");*/ $("#txtbarcode").val('');
            $("#txtbarcode").focus(); return
        }
    } else if (hiddenvalue == 'Cancel Item') {
        // var Sno = selectedRow + 1;
        // alert(selectedRow)
        if (selectedRow < 0) {
            swal({
                title: "Please Select Item ..!!!",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            $("#txtbarcode").focus(); return
        }
        var Sno = '';
        var table = document.getElementById("mytable");
        var row = table.rows.length

        if (row <= 1) {
            swal({
                title: "No Item Scan ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
           /* alert("No Item Scan!! ");*/ $("#txtbarcode").val('');
            $("#txtbarcode").focus(); return
        }
    }
    else if (hiddenvalue == 'Return Invoice') {
        var table = document.getElementById("mytable");
        var row = table.rows.length
        if (row > 1) {
            swal({
                title: "Item Grid Must be Empty ",
                icon: "error",
                button: "OK",
                timer: 2000
            })
        /*    alert("Item Grid Must be Empty....!!!");*/ $("#txtbarcode").val('');
            $("#txtbarcode").focus(); return
        }
    }
    $('#PasswordModal').modal('show');
    currentTableID = '';
    $('#PasswordModal').on('shown.bs.modal', function () {
        if (hiddenvalue == 'Company Info') {
            //// ye  remove
            //CompanyInfoClick();
            //$('#PasswordModal').modal('hide');
            //$('#CompanyInfoModal').modal('show');
            //$('#CompanyInfoModal').on('shown.bs.modal', function () {
            //    $('#txtCompanyName').focus();
            //    $('#txtCompanyName').select();
            //})
            //// ye
            $('#txtUserName').val('');
            $('#txtUserName').focus();
        }
        else {
            $('#txtpassword').val('');
            $('#txtpassword').focus();
        }
    });
}

$("#btnSend").click(function () {

    var Sno = selectedRow + 1;
    var modalheading = $("#hiddenvalue").val();
    var storecode = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim();
    var pwd = $("#txtpassword").val();
    var Username = $("#lblusername").text().trim();
    var Userid = $("#lbluserid").text().trim();
    var shift = $("#shift").text().trim();
    if (modalheading == 'Cancel Invoice') {
        var url = "/POSManageCommand/InvoiceCancel";
    } else if (modalheading == 'Cancel Item') {
        //alert(currentTableID);
        if (currentTableID != '') {
            return;
        }
        else {
            var url = "/POSManageCommand/ItemCancel";
            if (selectedRow < 0) {
                swal({
                    title: "Please Select Item ..!!!",
                    icon: "error",
                    button: "OK",
                    timer: 2000
                })
                //alert("Please Item  Select ");
                $('#PasswordModal').modal('hide');
                return;
            }
        }
    } else if (modalheading == 'XReading') {
        var url = "/POSManageCommand/XReading";
    } else if (modalheading == 'ZReading') {
        var url = "/POSManageCommand/ZReading";
    } else if (modalheading == 'Reprint ZReading') {
        var url = "/POSManageCommand/ReprintZReading";
    } else if (modalheading == 'Company Info') {
        Username = $("#txtUserName").val().trim();
        var url = "/POSManageCommand/CheckingPwd";
    } else if (modalheading == 'Reprint Invoice') {
        var url = "/POSManageCommand/ReprintInvoice";
    } else if (modalheading == 'Return Invoice') {
        var url = "/POSManageCommand/ReturnInvoice";
    }
    if (pwd != '') {
        $.ajax({
            type: "POST",
            url: url,
            data: { storecode: storecode, posno: posno, password: pwd, Sno: Sno, Username: Username, shift: shift, Userid: Userid },
            //  contentType: "application/json; charset=utf-8",
            // dataType: "json",
            success: function (response) {
                autoCompleteOff();
                $("#txtbarcode").focus();
                if (modalheading == "Cancel Invoice") {
                    $("#ItemOrderList").html(response);
                    $('#PasswordModal').modal('hide');
                    var str = $("#Message").data("value");
                    if (str == "Wrong Password") {
                        swal({
                            title: "Wrong Password ",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Record Not found") {
                        swal({
                            title: "Wrong Password ",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Invoice Cancel") {
                        swal({
                            title: "Invoice Cancel",
                            icon: "success",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Permission Denied") {
                        swal({
                            title: "Permission Denied",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    }
                    NetTotal();
                    $("#txtbarcode").focus();
                } else if (modalheading == "Cancel Item") {
                    $("#ItemOrderList").html(response);
                    $('#PasswordModal').modal('hide');
                    selectedRow = -1;
                    var str = $("#Message").data("value");
                    if (str == "Wrong Password") {
                        swal({
                            title: "Wrong Password ",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Record Not found") {
                        swal({
                            title: "Wrong Password ",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Item Cancel") {
                        swal({
                            title: "Item Cancel",
                            icon: "success",
                            button: "OK",
                            timer: 2000
                        })
                    } else if (str == "Permission Denied") {
                        swal({
                            title: "Permission Denied",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    }
                    NetTotal();
                    $("#txtbarcode").focus();

                } else if (modalheading == "Reprint ZReading") {
                    if (response == 'Success') {
                        $('#PasswordModal').modal('hide');
                        $('#ReprintZModal').modal('show');
                        currentTableID = '';
                        ResetReprintZ();
                        $('#ReprintZModal').on('shown.bs.modal', function () {
                            var storecode = $("#lblStorecode").text().trim();
                            $('#txtRepzStoreno').val(storecode);
                            $('#txtRepzPosno').focus();
                            selectedRow = -1;
                        })
                    } else {
                        alert(response);
                        $("#txtpassword").focus();
                        $("#txtpassword").select();
                    }
                } else if (modalheading == "Reprint Invoice") {
                    if (response == 'Success') {
                        $('#PasswordModal').modal('hide');
                        $('#ReprintInvoiceModal').modal('show');
                        currentTableID = '';
                        ResetReprintInv();
                        $('#ReprintInvoiceModal').on('shown.bs.modal', function () {
                            var storecode = $("#lblStorecode").text().trim();
                            var posno = $("#lblposno").text().trim();
                            var isAdmin = $('#hdnReprintIsAdmin').val() === '1';

                            $('#txtRepInvStoreno')
                                .val(storecode)
                                .prop('readonly', !isAdmin);

                            $('#txtRepInvPosno')
                                .val(posno)
                                .prop('readonly', !isAdmin);

                            if (isAdmin) {
                                $('#txtRepInvStoreno').focus().select();
                            } else {
                                $('#txtRepInvno').focus();
                            }

                            selectedRow = -1;
                        });
                    } else {
                        //alert(response);
                        if (response == "Error") {
                            swal({
                                title: "Wrong Password..!!!",
                                icon: "error",
                                button: "OK",
                                timer: 2000
                            })
                        } else if (response == "Not Data Found") {
                            swal({
                                title: "Invalid User..!!!",
                                icon: "warning",
                                button: "OK",
                                timer: 2000
                            })
                        } else if (response == "Permission Denied") {
                            swal({
                                title: "Permission Denied..!!!",
                                icon: "error",
                                button: "OK",
                                timer: 2000
                            })
                        }
                        $("#txtpassword").focus();
                        $("#txtpassword").select();
                    }
                } else if (modalheading == "Company Info") {
                    if (response == 'Success') {
                        $('#PasswordModal').modal('hide');
                        CompanyInfoClick();
                        $('#CompanyInfoModal').modal('show');
                        currentTableID = '';
                        $('#CompanyInfoModal').on('shown.bs.modal', function () {
                            $('#txtCompanyName').focus();
                            $('#txtCompanyName').select();
                        });
                    } else {
                        alert(response);
                        $("#txtpassword").focus();
                        $("#txtpassword").select();
                    }
                } else if (modalheading == "Return Invoice") {
                    if (response == 'Success') {
                        $('#PasswordModal').modal('hide');
                        $('#ReturnInvoiceModal').modal('show');
                        currentTableID = '';
                        $('#ReturnInvoiceModal').on('shown.bs.modal', function () {

                            selectedRow = -1;
                            ResetRetInv();
                            var storecode = $("#lblStorecode").text().trim();
                            $('#txtRetInvStoreno').val(storecode);
                            $('#txtRetInvPosno').focus();
                        })
                    } else {
                        alert(response);
                        $("#txtpassword").focus();
                        $("#txtpassword").select();
                    }
                }
                else if (modalheading == 'XReading') {
                    
                    $("#ItemOrderList").html(response);
                    var str = $("#Message").data("value");
                    if (str == "Success") {
                        swal({
                            title: "Success",
                            icon: "success",
                            button: "OK",
                            timer: 2000
                        }).then(function () {
                            $('#frmPDF').attr('src', '/TempFiles/XReading.pdf');
                            setTimeout(function () {
                                frame = document.getElementById("frmPDF");
                                framedoc = frame.contentWindow;
                                framedoc.focus();
                                framedoc.print();
                            }, 1000);
                        });
                    } else if ((str == "Wrong Password") || (str == "No Invoice(s) found In this Shift")) {
                        swal({
                            title: str,
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    }

                    $('#txtpassword').focus();
                    $('#txtpassword').select();
                } else if (modalheading == 'ZReading') {
                    $("#ItemOrderList").html(response);
                    var str = $("#Message").data("value");
                    if (str == "Success") {
                        swal({
                            title: "Success",
                            icon: "success",
                            button: "OK",
                            timer: 2000
                        }).then(function () {
                            $('#frmPDF').attr('src', '/TempFiles/ZReading.pdf');
                            setTimeout(function () {
                                frame = document.getElementById("frmPDF");
                                framedoc = frame.contentWindow;
                                framedoc.focus();
                                framedoc.print();
                            }, 1000);
                        });
                        BindShiftNo();
                    } else if (str == "Wrong Password") {
                        swal({
                            title: "Wrong Password",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    }
                    else if (str == "Allready Z Reading Taken") {
                        swal({
                            title: "Already Z Reading Taken",
                            icon: "error",
                            button: "OK",
                            timer: 2000
                        })
                    }

                    $('#txtpassword').focus();
                    $('#txtpassword').select();
                }
                RowCLICK();
                UpDownArrow();
                NetTotal();
                TableScroll();
            },
            failure: function (response) {
                alert(response.responseText);
            },
            error: function (response) {
                alert(response.responseText);
            }
        });
    } else {
        $("#txtpassword").focus();
        //alert("Enter Password!!!");
        swal({
            title: "Wrong Password..!!!",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        return
    }
});
//End whole password enter modal section 
//Start Price checker  section 
function PricecheckerClick() {
    Reset();
    $('#PriceCheckerModal').modal('show');
    currentTableID = '';
    $('#PriceCheckerModal').on('shown.bs.modal', function () {
        Reset();
    });
}
function Reset() {
    $("#txtitemname").val('');
    $("#txtitemname").val('');
    $("#txtitemcode").val('');
    $("#txtitemSalePrice").val('');
    $("#txtitemSupplierName").val('');
    $('#txtitembarcode').val('');
    $('#txtitembarcode').focus();
}
function ResetReprintZ() {
    $("#txtRepzStoreno").val('');
    $("#txtRepzPosno").val('');
    $("#txtRepzShift").val('');
    $('#txtRepzStoreno').focus();
}
function ResetReprintInv() {
    $("#txtRepInvStoreno").val('');
    $("#txtRepInvPosno").val('');
    $("#txtRepInvno").val('');
    $("#txtRepInvCust_No").val('');
    $('#txtRepInvStoreno').focus();
}
function ResetRetInv() {
    $("#txtRetInvStoreno").val('');
    $("#txtRetInvPosno").val('');
    $("#txtRetInvno").val('');
    $('#txtRetInvStoreno').focus();
}
let barcodeTimer = null;

$('#txtitembarcode')
    .on('keydown', function (e) {
        if (e.keyCode === 13) {   // ENTER
            e.preventDefault();
            GetPrice();
        }
    })

    .on('input', function () {   // typing / barcode scan
        clearTimeout(barcodeTimer);

        barcodeTimer = setTimeout(function () {
            GetPrice();
        }, 300);   // debounce (important)
    });

function GetPrice() {
    var language = $("#hdnLanguage").val();

    var barcode = $("#txtitembarcode").val();
    var storecode = $("#lblStorecode").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, itembarcode: barcode },
        url: '/POSManageCommand/CheckitemPrice',
        success: function (data) {
            if (data != null) {                // 
                if (language == "en") {
                    $("#txtitemname").val(data.Product_NameEng);
                } else {
                    $("#txtitemname").val(data.Product_NameArb);
                }
                $("#txtitemcode").val(data.Product_No);
                $("#txtitemSalePrice").val(data.Product_SalePrice.toFixed(3));
                $("#txtitemSupplierName").val(data.SUPP_NAME);

                $('#txtitembarcode').select();
                $('#txtitembarcode').focus();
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
            Reset();
            $("#txtitembarcode").focus();
        }
    });
}
//end Price checker  section 
//Start OpenCashDrawer section 
function OpenCashDrawer() {
    //var printWindow = window.open('', '', 'height=500,width=1000');
    //printWindow.document.write('</style>');
    //printWindow.document.write('</head>');
    //printWindow.document.write('<body>');
    //printWindow.document.write("<center>Open Cash Drawer</center>");
    //printWindow.document.write('</body>');
    //printWindow.document.write('</html>');
    //printWindow.document.close();
    //printWindow.print();

    var storecode = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim();
    var Username = $("#lblusername").text().trim();
    var Userid = $("#lbluserid").text().trim();
    var shift = $("#shift").text().trim();
    $.ajax({
        type: 'POST',
        data: { storecode: storecode, posno: posno, Username: Username, shift: shift, Userid: Userid },
        url: '/POSManageCommand/OpenCashDrawer',
        success: function (response) {
        },
        error: function (response) { }
    });
}
//End OpenCashDrawer section

$('#btnRePrintzReading').on('click', function () {
    var storecode = $("#txtRepzStoreno").val();
    var posno = $("#txtRepzPosno").val();
    var repzshift = $('#txtRepzShift').val();
    if (storecode == '') { $('#txtRepzStoreno').focus(); return; }
    if (posno == '') { $('#txtRepzPosno').focus(); return; }
    if (repzshift == '') {
        var fromdate = $('#txtRepzShift').val();
        var todate = $('#txtRepzShift').val();
        $('#BindZReadingModal').modal('show');
        currentTableID = '';
        $('#BindZReadingModal').on('shown.bs.modal', function () {
            currentTableID = 'DaySummaryTable';
            selectedRow = -1;
        });
        BindDaySummary(storecode, posno);
    } else {
        $.ajax({
            type: 'POST',
            data: { storecode: storecode, posno: posno, shift: repzshift },
            url: '/POSManageCommand/ZReadingReprint',
            success: function (response) {
                

                swal({
                    title: "Success",
                    icon: "success",
                    button: "OK",
                    timer: 2000
                }).then(function () {
                    $('#frmPDF').attr('src', '/TempFiles/ZReading.pdf');
                    setTimeout(function () {
                        frame = document.getElementById("frmPDF");
                        framedoc = frame.contentWindow;
                        framedoc.focus();
                        framedoc.print();
                    }, 1000);
                });


            },
            error: function (response) { }
        });
    }
});
function BindDaySummary(storecode, posno) {
    var language = $("#hdnLanguage").val();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, posno: posno },
        url: '/POSManageCommand/BindDaySummary',
        success: function (data) {
            if (data != null) {
                var table = $("#DaySummaryTableBody");
                table.empty();
                var tr;
                //Append each row to html table 
                for (var i = 0; i < data.length; i++) {
                    tr = $('<tr/>');
                    tr.append("<td>" + data[i].Ds_RecNo + "</td>");
                    tr.append("<td>" + data[i].Store_No + "</td>");
                    tr.append("<td>" + data[i].Ds_PosNo + "</td>");
                    tr.append("<td>" + data[i].Ds_Date + "</td>");
                    tr.append("<td>" + data[i].Ds_Time + "</td>");
                    tr.append("<td>" + data[i].Ds_InvFrom + "</td>");
                    tr.append("<td>" + data[i].Ds_InvTo + "</td>");
                    tr.append("<td>" + data[i].Ds_UserNo + "</td>");
                    $(table).append(tr);
                }
            }
            RowCLICK();
            UpDownArrow();
        },
        error: function () {
            //  alert("Record Not Found");
            swal({
                title: "Record Not Found",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            Reset();
        }
    });
}
$("#DaySummaryTable").dblclick(function (e) {
    var row = $(e.target).closest('tr');
    $("#txtRepzShift").val(row.children('td')[0].innerHTML.trim());
    $('#BindZReadingModal').modal('hide');
    currentTableID = '';
    $("#txtRepzShift").focus();
    selectedRow = -1;
    $('#iconbtnRePrintzReading').click();
})

$('#btnReprntInv').on('click', function (event) {
    event.preventDefault();
    
    var storecode = $("#txtRepInvStoreno").val();
    var posno = $("#txtRepInvPosno").val();
    var RepInvno = $('#txtRepInvno').val();
    var RepInvCust_No = $('#txtRepInvCust_No').val();
    if (storecode == '') { $('#txtRepInvStoreno').focus(); return; }
    if (posno == '') { $('#txtRepInvPosno').focus(); return; }
    if (RepInvno == '' && RepInvCust_No == '') {
        var fromdate = $('#txtRepInvFromdate').val();
        var todate = $('#txtRepInvTodate').val();
        $('#BindReprintInvoiceModal').modal('show');
        currentTableID = '';
        $('#BindReprintInvoiceModal').on('shown.bs.modal', function () {
            currentTableID = 'ReprintinvTable';
            selectedRow = -1;
        });
        BindInvoice(storecode, posno);
    } else {
        // Preview opens in the current top-level page after invoice generation succeeds.
       // $('#frmPDF').attr('src', 'about:blank');
        $.ajax({
            type: 'POST',
            data: { storecode: storecode, posno: posno, RepInvno: RepInvno, RepInvCustNo: RepInvCust_No },
            url: '/POSManageCommand/InvoiceReprint',
            success: function (response) {

                if (response === "DataNotFound") {

                   // $('#frmPDF').attr('src', 'about:blank');

                    swal({
                        title: "Data Not Found",
                        text: "Invoice not found for selected Store and POS.",
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });

                    $('#txtRepInvno').focus().select();
                    return;
                }

                if (response !== "success") {
                    return;
                }

                window.InvoicePrintPreview.open('/TempFiles/Invoice.pdf?v=' + Date.now());

                $('#txtRepInvno,#txtRepInvCust_No').val('');

                $('#BindReprintInvoiceModal').modal('hide');

                RowCLICK();
                UpDownArrow();
            },
            error: function (response) { }
        });
    }
});
function BindInvoice(storecode, posno) {
    var language = $("#hdnLanguage").val();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, posno: posno },
        url: '/POSManageCommand/BindAllInvoice',
        success: function (data) {

            if (data === "SessionExpired") {
                window.top.location.href = "/Home/Index";
                return;
            }

            if (data === "DataNotFound") {

                $('#BindReprintInvoiceModal').modal('hide');

                swal({
                    title: "Data Not Found",
                    icon: "warning",
                    button: "OK",
                    timer: 2000
                });

                $('#txtRepInvno').focus();
                return;
            }
            if (data != null) {
                var table = $("#ReprintinvTableBody")
                table.empty();
                var tr;

                //Append each row to html table 
                for (var i = 0; i < data.length; i++) {
                    tr = $('<tr/>');
                    tr.append("<td>" + data[i].Store_No + "</td>");
                    tr.append("<td>" + data[i].Ds_PosNo + "</td>");
                    tr.append("<td>" + data[i].Ds_InvoiceNo + "</td>");
                    tr.append("<td>" + data[i].Ds_Date + "</td>");
                    tr.append("<td>" + data[i].Ds_Time + "</td>");
                    tr.append("<td>" + data[i].Ds_CustCode + "</td>");
                    $(table).append(tr);
                }
            }
            RowCLICK();
            UpDownArrow();
        },
        error: function () {
            //alert("Record Not Found");
            swal({
                title: "Record Not Found",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            Reset();
        }
    });
}
$("#ReprintinvTable").dblclick(function (e) {
    var row = $(e.target).closest('tr');
    $("#txtRepInvno").val(row.children('td')[2].innerHTML.trim());
    $('#BindReprintInvoiceModal').modal('hide');
    currentTableID = '';
    $("#txtRepInvno").focus();
    selectedRow = -1;
    $('#iconbtnReprntInv').click();
})
//start return invoice section 
$('#btnRetInv').on('click', function () {
    BindRetInv();
});
$('#txtretqty').on('keydown', function (e) {
    if (e.keyCode == 13) {
        ;
        var lblRetqty = $("#lblRetqty").val();
        var txtretqty = $("#txtretqty").val();
        if (parseInt(lblRetqty) < parseInt(txtretqty)) {
            alert("false")
            return
        } else {
            var row = $(e.target).closest('tr');
            var retbarcode = $("#txRetbarcode").val();
            var retqty = $("#txtretqty").val();
            var sno = $("#lblSno").val();
            RetInsertToTempDayTran(retbarcode, retqty, sno);
        }
    }
});

function BindRetInv() {
    var storecode = $("#txtRetInvStoreno").val();
    var posno = $("#txtRetInvPosno").val();
    var RetInvno = $('#txtRetInvno').val();
    if (storecode == '') { $('#txtRetInvStoreno').focus(); return; }
    if (posno == '') { $('#txtRepInvPosno').focus(); return; }
    if (RetInvno == '') { $('#txtRetInvno').focus(); return; }
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, posno: posno, RetInvno: RetInvno },
        url: '/POSManageCommand/BindPreviousInvoice',
        success: function (data) {
            if (data == 'This Invoice is not Valid for Return') {
                swal({
                    title: "This Invoice is not Valid for Return",
                    icon: "error",
                    button: "OK",
                    timer: 2000
                })
                return;
            }
            $("#txtPreRetInvStoreno").val(storecode);
            $("#txtPreRetInvPosno").val(posno);
            $("#txtPreRetInvInvno").val(RetInvno);
            if (data != null) {

                $('#ReturnInvoiceModal').modal('hide');
                $('#BindReturnInvoiceModal').modal('show');
                currentTableID = '';
                $('#BindReturnInvoiceModal').on('shown.bs.modal', function () {
                    currentTableID = 'RetinvTable';
                    selectedRow = -1;
                });
                var table = $("#RetinvTableBody")
                table.empty();
                var tr;

                //Append each row to html table 
                for (var i = 0; i < data.length; i++) {
                    tr = $('<tr/>');
                    tr.append("<td>" + data[i].Sno + "</td>");
                    tr.append("<td>" + data[i].Ds_BarCode + "</td>");
                    tr.append("<td>" + data[i].Ds_PName + "</td>");
                    tr.append("<td>" + data[i].Ds_Qty + "</td>");
                    tr.append("<td>" + data[i].Ds_Rate.toFixed(3) + "</td>");
                    tr.append("<td>" + data[i].Store_No + "</td>");
                    tr.append("<td>" + data[i].Ds_PosNo + "</td>");
                    tr.append("<td>" + data[i].Ds_InvoiceNo + "</td>");
                    tr.append("<td>" + data[i].Ds_RetFlag + "</td>");
                    $(table).append(tr);
                }
            }
            RowCLICK();
            UpDownArrow();
        },
        error: function (response) { }
    });
}
$("#RetinvTable").dblclick(function (e) {
    selectedRow = -1;
    BindRetInv();
    var row = $(e.target).closest('tr');
    $("#txRetbarcode").val(row.children('td')[1].innerHTML.trim());
    $("#txtretqty").val(row.children('td')[3].innerHTML.trim());
    $("#lblRetqty").val(row.children('td')[3].innerHTML.trim());
    $("#lblSno").val(row.children('td')[0].innerHTML.trim());
    var retbarcode = $("#txRetbarcode").val();
    var retqty = $("#txtretqty").val();
    var sno = row.children('td')[0].innerHTML.trim();
    var retflag = row.children('td')[8].innerHTML.trim();
    if (retflag != 0) {
        // alert("This Invoice is not Valid for Return..!!!??");
        swal({
            title: "This Invoice is not Valid for Return..!!!??",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        return;
    }
    if (retqty > 1) {
        // alert("Enter how much quantity do you want to return ??");
        swal({
            title: "Enter how much quantity do you want to return",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtretqty").select(); $("#txtretqty").focus(); return;
    } else {
        RetInsertToTempDayTran(retbarcode, retqty, sno);
    }
    NetTotal();
    BindRetInv();


});
function RetInsertToTempDayTran(retbarcode, retqty, sno) {
    var storecode = $("#txtPreRetInvStoreno").val();
    var Preposno = $("#txtPreRetInvPosno").val();
    var PreinvNo = $("#txtPreRetInvInvno").val();
    var Cashier = $("#lblusername").text().trim();
    var Custno = $("#txtPreRetInvInvno").val();
    var shift = $("#shift").text().trim();
    var posno = $("#lblposno").text().trim();
    var invNo = $("#invNo").text().trim()
    var Userid = $("#lbluserid").text().trim();

    var empdata = {
        Store_No: storecode,
        Ds_PosNo: Preposno,
        Retqty: retqty,
        Retbarcode: retbarcode,
        Ds_InvoiceNo: invNo,
        Userid: Userid,
        UserName: Cashier,
        Ds_Shift: shift,
        Sno: sno,
        Pre_InvoiceNo: PreinvNo,
        Pre_PosNo: Preposno
    }
    $.ajax({
        type: 'POST',
        url: '/POSManageCommand/RetInsertToTempDayTran',
        data: empdata,
        success: function (response) {
            $("#ItemOrderList").html(response);
            NetTotal();
            BindRetInv();
            RowCLICK();
            UpDownArrow();
            TableScroll();

        }
    });
}

//End return invoice section

// start Item Search section
function ItemSearchClick() {
    var language = $("#hdnLanguage").val();
    var storecode = $("#lblStorecode").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode },
        url: '/POSManageCommand/ItemSearch',
        success: function (data) {

            $('#BindItemSearchModal').modal('show');
            currentTableID = '';
            $('#BindItemSearchModal').on('shown.bs.modal', function () {
                $("#txItemSearch").val('');
                $("#txItemSearch").focus();
                currentTableID = 'ItemSearchTable';
                selectedRow = -1;
            })
            if (data != null) {
                var table = $("#ItemSearchTableBody")
                table.empty();
                var tr;
                for (var i = 0; i < data.length; i++) {
                    var sno = parseInt(i) + 1;
                    tr = $('<tr/>');
                    tr.append("<td> " + sno + "</td>");
                    tr.append("<td>" + data[i].BarCode + "</td>");
                    if (language == "en") {
                        tr.append("<td>" + data[i].Product_NameEng + "</td>");
                    } else {
                        tr.append("<td>" + data[i].Product_NameArb + "</td>");
                    }
                    tr.append("<td>" + data[i].Product_SalePrice.toFixed(3) + "</td>");
                    if (language == "en") {
                        tr.append("<td>" + data[i].UOM + "</td>");
                    } else {
                        tr.append("<td>" + data[i].UOM_AR + "</td>");
                    }
                    tr.append("<td>" + data[i].Packing + "</td>");
                    $(table).append(tr);
                }
            }
            RowCLICK();
            UpDownArrow();
            NetTotal();
            TableScroll();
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
}
$("#ItemSearchTable").dblclick(function (e) {
    var row = $(e.target).closest('tr');
    $("#txtbarcode").val(row.children('td')[1].innerHTML.trim());
    $('#BindItemSearchModal').modal('hide');
    ChangeBarcode();
});

$('#txItemSearch').on('input', function (evt) {
    var language = $("#hdnLanguage").val();
    var seacrh = $("#txItemSearch").val().trim();
    var storecode = $("#lblStorecode").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { storecode: storecode, seacrh: seacrh },
        url: '/POSManageCommand/ItemBarcodeSearch',
        success: function (data) {
            ;
            if (data != null) {
                var table = $("#ItemSearchTableBody")
                table.empty();
                var tr;
                for (var i = 0; i < data.length; i++) {
                    var sno = parseInt(i) + 1;
                    tr = $('<tr/>');
                    tr.append("<td>" + sno + "</td>");
                    tr.append("<td>" + data[i].BarCode + "</td>");
                    if (language == "en") {
                        tr.append("<td>" + data[i].Product_NameEng + "</td>");
                    } else {
                        tr.append("<td>" + data[i].Product_NameArb + "</td>");
                    }
                    tr.append("<td>" + data[i].Product_SalePrice.toFixed(3) + "</td>");
                    if (language == "en") {
                        tr.append("<td>" + data[i].UOM + "</td>");
                    } else {
                        tr.append("<td>" + data[i].UOM_AR + "</td>");
                    }
                    tr.append("<td>" + data[i].Packing + "</td>");
                    $(table).append(tr);

                }
            }
            RowCLICK();
            UpDownArrow();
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
// end Item Search section

// Start Labour section
function LabourClick() {
    var language = $("#hdnLanguage").val();
    var storecode = $("#lblStorecode").text().trim();
    $('#LabourModal').modal('show');
    currentTableID = '';
    $('#LabourModal').on('shown.bs.modal', function () {

        ResetLabour();
    })
}
$('#txtLabourid').on('keyup', function (evt) {
    var language = $("#hdnLanguage").val();
    var Labourid = $("#txtLabourid").val().trim();
    var storecode = $("#lblStorecode").text().trim();
    if (Labourid != '') {
        $.ajax({
            async: true,
            type: 'GET',
            dataType: 'JSON',
            contentType: 'application/json; charset=utf-8',
            data: { storecode: storecode, Labourid: Labourid },
            url: '/POSManageCommand/GetLabour',
            success: function (data) {
                if (data != null) {
                    $('#txtLabourid').val(data.leborno);
                    $('#txtLabourName').val(data.leborname);
                    //$('#txtLabourAmt').val(data.leborAmt);
                    $('#txtLabourAmt').select();
                    $('#txtLabourAmt').focus();
                } else { ResetLabour(); }

            },
            error: function () {
                ResetLabour();
                // alert("Record Not Found");
                swal({
                    title: "Record Not Found",
                    icon: "error",
                    button: "OK",
                    timer: 2000
                })
            }
        });
    }
});

function ResetLabour() {
    $('#txtLabourid').val('');
    $('#txtLabourName').val('');
    $('#txtLabourAmt').val('');
    $('#txtLabourid').focus();
}
$('#btnLabourdetailsClear').on('click', function () { ResetLabour(); });
$('#btnLabourdetails').on('click', function () {
    var storecode = $("#lblStorecode").text().trim();
    var Labourid = $("#txtLabourid").val();
    var LabourName = $("#txtLabourName").val();
    var LabourAmt = $("#txtLabourAmt").val();
    var username = $("#lblusername").text().trim();
    var shift = $("#shift").text().trim();
    var Userid = $("#lbluserid").text().trim();
    if (Labourid == '') {
        // alert("Enter  Labour ID");

        swal({
            title: "Enter  Labour ID",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtLabourid").focus(); return;
    }
    if (LabourName == '') {
        // alert("Enter Labour Name");
        swal({
            title: "Enter Labour Name",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtLabourName").focus(); return;
    }
    if (LabourAmt == '') {
        // alert("Enter Amount");
        swal({
            title: "Enter Amount",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtLabourAmt").focus(); return;
    }
    ;
    if (LabourAmt != '') {
        var amt = (LabourAmt * 1000) % 5;
        if (amt != 0) {
            // alert("Enter Valid Amount");
            swal({
                title: "Enter Valid Amount",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            $("#txtLabourAmt").select();
            $("#txtLabourAmt").focus();
            return;
        }
    }
    var lbrdata = {
        Store_no: storecode,
        leborno: Labourid,
        leborname: LabourName,
        leborAmt: LabourAmt,
        UserNo: Userid,
        UserName: username,
        Ds_RecNo: shift
    }
    $.ajax({
        type: 'POST',
        url: '/POSManageCommand/SaveLabour',
        data: lbrdata,
        success: function (response) {
            // alert(response);
            if (response == "Success") {
                swal({
                    title: "Success",
                    icon: "success",
                    button: "OK",
                    timer: 2000
                })
            }
            RowCLICK();
            UpDownArrow();
            NetTotal();
            TableScroll();
            BindRetInv();
            ResetLabour();
        }
    });
});
// end Labour section 

function Enterdate() {
    $('.EnterDate').keyup(function (e) {
        var key = String.fromCharCode(e.keyCode);
        if (!(key >= 0 && key <= 9)) $(this).val($(this).val().substr(0, $(this).val().length - 1));
        var value = $(this).val();
        if (value.length == 2 || value.length == 5) $(this).val($(this).val() + '-');
    });
}
function datepicker() {
    $('.Date').datepicker({
        format: 'dd-mm-yyyy',

        onSelect: function () {
            $(this).off("focus");
        }, autoclose: true,
    });
    $(".Date").datepicker({
        onSelect: function () {
            $(this).off("focus");
        }
    });
    $(this).focus();
}

function alphaYN(event) {
    ;;
    var key = (event.which) ? event.which : event.keyCode
    if (key == 13) {
        $(this).next('input').focus();
    }
    else if (key == 89 || key == 78 || key == 8) {
        return true;
    }
    else {
        return false;
    }
};
$('.alphaYN').bind('keydown', function (e) {
    $('.alphaYN').attr('style', 'text-transform:uppercase');
    return alphaYN(e);
});


$("#mytable").on("keydown", function (e) {
    if (e.keyCode == 38) {

        // up arrow
        var idx = start.cellIndex;
        var nextrow = start.parentElement.previousElementSibling;
        if (nextrow != null) {
            var sibling = nextrow.cells[idx];
            dotheneedful(sibling);
        }
    } else if (e.keyCode == 40) {

        // down arrow
        var idx = start.cellIndex;
        var nextrow = start.parentElement.nextElementSibling;
        if (nextrow != null) {
            var sibling = nextrow.cells[idx];
            dotheneedful(sibling);
        }
    }
});
function dotheneedful(sibling) {
    if (sibling != null) {
        start.focus();
        start.style.backgroundColor = '';
        start.style.color = '';
        sibling.focus();
        sibling.style.backgroundColor = 'green';
        sibling.style.color = 'white';
        start = sibling;
    }
}
//Start Payment section 
function paymentmodal() {
    var table = document.getElementById("mytable");
    var row = table.rows.length
    if (row <= 1) {
        // alert("No Item Scan!! ");
        swal({
            title: "No Item Scan!!",
            icon: "error",
            button: "OK",
            timer: 2000
        })
        $("#txtbarcode").val('');
        $("#txtbarcode").focus(); return
    }
    $('#PaymentModal').modal('show');
    currentTableID = '';
    $('#PaymentModal').on('shown.bs.modal', function () {
        var total = $("#txtTotal").val();
        if (total < 0) {
            $("#txtPayTotal").val(total);
            $("#txtCash").val(total);
            $("#txtCash").attr('readonly', 'readonly');
            $("#txtCash").addClass('bg-light');
            $("#txtKnet").val(0);
            $("#txtKnet").attr('readonly', 'readonly');
            $("#txtKnet").addClass('bg-light');
            $("#txtMaster").val(0);
            $("#txtMaster").attr('readonly', 'readonly');
            $("#txtMaster").addClass('bg-light');
            $("#txtVisa").val(0);
            $("#txtVisa").attr('readonly', 'readonly');
            $("#txtVisa").addClass('bg-light');
            $("#txtAmex").val(0);
            $("#txtAmex").attr('readonly', 'readonly');
            $("#txtAmex").addClass('bg-light');
            $("#txtCoupon").val(0);
            $("#txtCoupon").attr('readonly', 'readonly');
            $("#txtCoupon").addClass('bg-light');
            $("#txtReturn").val(total);
            $("#txtPayChange").val('0.000');
            $("#txtCash").select();
            $("#txtCash").focus();
        }
        else {
            $("#txtPayTotal").val(total);
            $("#txtCash").val(total);
            $("#txtKnet").val(0);
            $("#txtMaster").val('0');
            $("#txtVisa").val('0');
            $("#txtAmex").val('0');
            $("#txtCoupon").val('0');
            $("#txtReturn").val('0');
            $("#txtPayChange").val('0.000');
            $("#txtCash").select();
            $("#txtCash").focus();
        }
    });
}
$('#btnPayment').on('click', function () {
    paymentmodal();
});
function focusInvalidPayment() {

    const fields = [
        { id: '#txtCash', val: $('#txtCash').val() },
        { id: '#txtKnet', val: $('#txtKnet').val() },
        { id: '#txtVisa', val: $('#txtVisa').val() },
        { id: '#txtMaster', val: $('#txtMaster').val() },
        { id: '#txtAmex', val: $('#txtAmex').val() },
        { id: '#txtCoupon', val: $('#txtCoupon').val() }
    ];

    for (let i = 0; i < fields.length; i++) {

        let amount = parseFloat(fields[i].val);

        if (!isNaN(amount) && amount > 0) {

            if (Math.round(amount * 1000) % 5 !== 0) {

                setTimeout(() => {
                    $(fields[i].id).focus().select();
                }, 10);
                return false; // stop at first invalid field
            }
        }
    }

    return true; // all valid
}

$('#ButtonPay').on('click', function () {
    isNumClicked = false;
    if (!focusInvalidPayment()) {
        swal({
            title: "Invalid Amount",
            text: "Amount must be in multiples of 0.005 (last digit 0 or 5)",
            icon: "error",
            timer: 2000
        });
        return;
    }
    FindLength();
    CardPay();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    if ((parseFloat(subTotal) + 30) >= parseFloat(sumvalue)) {
        if (parseFloat(subTotal) == parseFloat(sumvalue)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :")
            PaymentClick();
        }
        else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
            if (parseFloat(subTotal) <= parseFloat(cash)) {
                $('#txtPayChange').val(change);
                $('#lblPayChange').text("Change :");
                PaymentClick();
            }
            else {
                $('#lblPayChange').text("Balance :");
                $('#txtPayChange').val(balance);
                // alert("Not more than Balance " + balance);
                swal({
                    title: "Not more than Balance " + balance,
                    icon: "error",
                    button: "OK",
                    timer: 2000
                })
                return;
            }
        }
        else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
            $('#lblPayChange').text("Balance :");
            $('#txtPayChange').val(balance)
            //alert("Not more than Balance " + balance);
            $('#txtKnet').val(balance);
            $('#txtKnet').focus();
            $('#txtKnet').select();
            return;
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});


function PaymentClick() {
    NetTotal();
    //alert('clicked');
    //return;
    var formdata = {};
    var language = $("#hdnLanguage").val();
    formdata.PaymentTypeId = $("#PaymentType").val();
    formdata.CustomerId = $("#Customer").val();
    formdata.Ds_PosNo = $("#lblposno").text().trim()
    formdata.Ds_InvoiceNo = $("#invNo").text().trim();
    //formdata.Ds_CustCode = $("#txtcustno").val();
    formdata.Ds_CustCode = $("#txtCustMobNo").val();
    formdata.Ds_CustName = $("#txtCustomerName").val();
    formdata.Ds_CustBalance = $("#txtCustBalance").val();
    formdata.Userid = $("#lblusername").text().trim();
    formdata.Ds_Cashier = $("#lblusername").text().trim();
    formdata.Ds_Change = $("#txtPayChange").val();
    formdata.Ds_Shift = $("#shift").text().trim();
    formdata.Ds_Cash = $("#txtCash").val();
    formdata.Ds_Knet = $("#txtKnet").val();
    formdata.Ds_Visa = $("#txtVisa").val();
    formdata.Ds_Master = $("#txtMaster").val();
    formdata.Ds_AmEx = $("#txtAmex").val();
    formdata.Ds_Coupon = $("#txtCoupon").val();
    formdata.Ds_RetAmt = $("#txtReturn").val();
    formdata.Store_No = $("#lblStorecode").text().trim();
    formdata.Ds_Total = $("#txtTotal").val();
    formdata.Pre_PosNo = $("#lblpreposno").val();
    formdata.Pre_InvoiceNo = $("#lblpreinvno").val();
    //formdata.Ds_Amount = $("#txtcustno").val();
    // formdata.Ds_Amount1 = $("#txtcustno").val();
    //formdata.Ds_Amount2 = $("#txtcustno").val();
    // formdata.Ds_PayMode = $("#txtcustno").val();
    // formdata.Ds_PayMode2 = $("#txtcustno").val();
    ;
    var paydata = JSON.stringify(formdata);
    $.ajax({
        type: 'POST',
        contentType: 'application/json; charset=utf-8',
        data: paydata,
        url: '/POSManageCommand/Payment',
        success: function (data) {
            $('#PaymentModal').modal('hide');
            window.InvoicePrintPreview.open('/TempFiles/Invoice.pdf?v=' + Date.now());
            $('#ShowPaymentModal').modal('show');
            currentTableID = '';
            $("#txtShowPayTotal").val($("#txtPayTotal").val());
            $("#txtShowCash").val($("#txtCash").val());
            $("#txtShowKnet").val($("#txtKnet").val());
            $("#txtShowVisa").val($("#txtVisa").val());
            $("#txtShowMaster").val($("#txtMaster").val());
            $("#txtShowAmex").val($("#txtAmex").val());
            $("#txtShowCoupon").val($("#txtCoupon").val());
            $("#txtShowReturn").val($("#txtReturn").val());
            $("#txtShowPayChange").val($("#txtPayChange").val());
            $("#ItemOrderList").html(data);
            $("#txtChange").val($("#txtPayChange").val());
            $("#txtPaid").val(sumvalue);
            //$("#txtcustno").val(0);
            $("#txtCustMobNo").val('');
            $("#txtCustomerName").val('');
            $("#txtCustBalance").val('');

            BindInvoiceNo();
            $("#txtbarcode").focus();
        },
        error: function () {
            //  alert("Something Problem");
            swal({
                title: "Something Problem",
                icon: "error",
                button: "OK",
                timer: 2000
            })
        }
    });
}


//End Payment section

// start payment calculation validation



// end payment calculation validation

//company info saving
function CompanyInfoClick() {
    
    var store = $("#lblStorecode").text().trim();
    var posno = $("#lblposno").text().trim();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { store: store, posno: posno },
        url: '/POSManageCommand/BindCompany',
        success: function (data) {
            if (data != null) {

                $("#txtCompanyName").val(data.CompanyName);
                $("#txtCompanyNameArb").val(data.CompanyNameArb);
                $("#txtAddressEng").val(data.Address1);
                $("#txtAddressArb").val(data.AddressArb1);
                $("#txtStoreCode").val(data.Store_Code);
                $("#txtBranchNameEng").val(data.BranchName);
                $("#txtBranchNameArb").val(data.BranchNameArb);
                $("#txtPhoneNo").val(data.Phone);
                $("#txtWhatsAppNo").val(data.Whatsapp_no);
                $("#txtEmail").val(data.Email);
                $("#txtMachineNo").val(data.PosNo);
                $("#txtQuantityLimit").val(data.QtyLimit);
                $("#txtLastInvNo").val(data.LastInv);
                $("#txtShareholderLimit").val(data.SHolderLimit);
                $("#txtServerSource").val(data.ServerPath);
                $("#txtPriceLimit").val(data.PriceLimit);
                $("#txtServerDB").val(data.ServerDatabase);
                $("#txtWithCustBal").val(data.CustBal_Ans);
                $("#txtItemDirectory").val(data.ItemDirectory);
                $("#txtArabicInv").val(data.ArabicInv);
                $("#txtServerIP").val(data.ServerIP);
                $("#txtServerPWD").val(data.ServerPWD);
                $("#txtInvoiceMsg1").val(data.InvMes1);
                $("#txtInvoiceMsg2").val(data.InvMes2);
                $("#txtPoleDisplay").val(data.PoleYn);
                $("#txtPoleDisplayPort").val(data.PolePort);
                $("#txtPoleDisplayMsg").val(data.PoleMes1);
                $("#txtCashDrawer").val(data.Opencash);
                $("#txtPrinterModel").val(data.PrinterType);
                $("#txtReprintInv").val(data.ReprintInv);
                $("#txtOpenCashDrawer").val(data.Opencash);
                $("#txtItemCancellation").val(data.itemcancel);
                $("#txtInvCancellation").val(data.invoice_cancel);
                $("#txtHoldInv1").val(data.hold1);
                $("#txtHoldInv2").val(data.hold2);
                $("#txtHoldInv3").val(data.hold3);
                $("#txtPrefix").val(data.Prefix);
                $("#txtBarcodeType").val(data.BARCODE_TYPE_CODE);
                $("#txtValidityDays").val(data.ValidityDays);
                $("#txtPriceChecker").val(data.Price_Check);
                $("#txtInvoiceType").val(data.Invoice_type);
                $("#txtStock").val(data.Stock);
                $("#txtAllowFullDiscount").val(data.AllowFullDiscount || "N");
                $("#txtPerItemDiscountInGrid").val(data.PerItemDiscountInGrid || "N");
                $("#txtAskPwdForInvoiceReprint").val(data.AskPwdForInvoiceReprint || "Y");

                // var imageUrl = URL.createObjectURL(data.Image1); // Create object URL for the blob
                // Convert the ArrayBuffer response to a Uint8Array
                var uint8Array = new Uint8Array(data.Image1);

                // Create a binary string from the Uint8Array
                var binaryString = uint8Array.reduce(function (data, byte) {
                    return data + String.fromCharCode(byte);
                }, '');

                // Create a data URL from the binary string
                var imageUrl = 'data:image/jpeg;base64,' + btoa(binaryString);
                var logo = imageUrl;
                var uint8Array = new Uint8Array(data.Image2);

                // Create a binary string from the Uint8Array
                var binaryString = uint8Array.reduce(function (data, byte) {
                    return data + String.fromCharCode(byte);
                }, '');
                var imageUrl1 = 'data:image/jpeg;base64,' + btoa(binaryString);
                var marketlogo = imageUrl1;
                $("#imagePreviewCmplogo").attr('src', logo);
                $("#imagePreviewMarketLogo").attr('src', marketlogo);

                $('#txtCompanyName').select();
                $('#txtCompanyName').focus();
            }
        },
        error: function (xhr, status) {
            var message = xhr.responseJSON && xhr.responseJSON.message;

            alert(message ||
                "Company info load failed. HTTP " +
                xhr.status + " — " + status);
        }
    });
    $('#CompanyInfoModal').modal('show');
    currentTableID = '';
}
function BlankCompanyIfo() {
    $("#txtCompanyName").val('');
    $("#txtCompanyNameArb").val('');
    $("#txtAddressEng").val('');
    $("#txtAddressArb").val('');
    $("#txtStoreCode").val('');
    $("#txtBranchNameEng").val('');
    $("#txtBranchNameArb").val('');
    $("#txtPhoneNo").val('');
    $("#txtWhatsAppNo").val('');
    $("#txtEmail").val('');
    $("#txtMachineNo").val('');
    $("#txtQuantityLimit").val('');
    $("#txtLastInvNo").val('');
    $("#txtShareholderLimit").val('');
    $("#txtServerSource").val('');
    $("#txtPriceLimit").val('');
    $("#txtServerDB").val('');
    $("#txtWithCustBal").val('');
    $("#txtItemDirectory").val('');
    $("#txtArabicInv").val('');
    $("#txtServerIP").val('');
    $("#txtServerPWD").val('');
    $("#txtInvoiceMsg1").val('');
    $("#txtInvoiceMsg2").val('');
    $("#txtPoleDisplay").val('');
    $("#txtPoleDisplayPort").val('');
    $("#txtPoleDisplayMsg").val('');
    $("#txtCashDrawer").val('');
    $("#txtPrinterModel").val('');
    $("#txtReprintInv").val('');
    $("#txtOpenCashDrawer").val('');
    $("#txtItemCancellation").val('');
    $("#txtInvCancellation").val('');
    $("#txtHoldInv1").val('');
    $("#txtHoldInv2").val('');
    $("#txtHoldInv3").val('');
    $("#txtPrefix").val('');
    $("#txtBarcodeType").val('');
    $("#txtValidityDays").val('');
    $("#txtPriceChecker").val('');
    $("#txtInvoiceType").val('');
    $("#txtStock").val('');
    $("#txtAllowFullDiscount").val("N");
    $("#txtPerItemDiscountInGrid").val("N");
    $("#txtAskPwdForInvoiceReprint").val("Y");
    $('#txtCompanyName').select();
    $('#txtCompanyName').focus();
}

$('#btnSaveCompanyInfo').on('click', function () {

    var formData = new FormData($('#SaveCompanyform')[0]);
    var fullDiscountSetting = ($("#txtAllowFullDiscount").val() || "N").trim().toUpperCase();
    if (fullDiscountSetting !== "Y" && fullDiscountSetting !== "N") {
        swal({ text: ($("#hdnLanguage").val() || "en").toLowerCase().indexOf("ar") === 0 ? "أدخل Y أو N للسماح بالخصم الكامل." : "Allow Full Discount must be Y or N.", icon: "error" });
        $("#txtAllowFullDiscount").focus();
        return;
    }
    $("#txtAllowFullDiscount").val(fullDiscountSetting);
    formData.set("AllowFullDiscount", fullDiscountSetting);

    var perItemDiscount = ($("#txtPerItemDiscountInGrid").val() || "N").trim().toUpperCase();
    if (perItemDiscount !== "Y" && perItemDiscount !== "N") {
        swal({ text: ($("#hdnLanguage").val() || "en").toLowerCase().indexOf("ar") === 0 ? "أدخل Y أو N لخصم الصنف في الجدول." : "Per Item Discount in Grid must be Y or N.", icon: "error" });
        $("#txtPerItemDiscountInGrid").focus();
        return;
    }
    $("#txtPerItemDiscountInGrid").val(perItemDiscount);
    formData.set("PerItemDiscountInGrid", perItemDiscount);
    var askReprintPwd = ($("#txtAskPwdForInvoiceReprint").val() || "Y").trim().toUpperCase();
    if (askReprintPwd !== "Y" && askReprintPwd !== "N") {
        swal({ text: "Ask Pwd For Invoice Reprint must be Y or N.", icon: "error" });
        $("#txtAskPwdForInvoiceReprint").focus();
        return;
    }
    $("#txtAskPwdForInvoiceReprint").val(askReprintPwd);
    formData.set("AskPwdForInvoiceReprint", askReprintPwd);

    // var formData = new FormData(this);
    var fileInput = document.getElementById("file1");
    var file = fileInput.files[0];
    formData.append("MyImages", file);
    var language = $("#hdnLanguage").val().trim();

    formData.append = ("CompanyName", $("#txtCompanyName").val().trim());
    formData.append = ("CompanyNameArb", $("#txtCompanyNameArb").val().trim());
    formData.append = ("Address1", $("#txtAddressEng").val().trim());
    formData.append = ("AddressArb1", $("#txtAddressArb").val().trim());
    formData.append = ("Store_Code", $("#txtStoreCode").val().trim());
    formData.append = ("BranchName", $("#txtBranchNameEng").val().trim());
    formData.append = ("BranchNameArb", $("#txtBranchNameArb").val().trim());
    formData.append = ("Phone", $("#txtPhoneNo").val().trim());
    formData.append = ("Whatsapp_no", $("#txtWhatsAppNo").val().trim());
    formData.append = ("Email", $("#txtEmail").val().trim());
    //formData.Invoice_type", $("#txtInvoiceType").val().trim());
    formData.append = ("Ds_PosNo", $("#lblposno").text().trim());
    formData.append = ("PosNo", $("#txtMachineNo").val().trim());
    formData.append = ("QtyLimit", $("#txtQuantityLimit").val().trim());
    formData.append = ("LastInv", $("#txtLastInvNo").val().trim());
    formData.append = ("SHolderLimit", $("#txtShareholderLimit").val().trim());
    formData.append = ("ServerPath", $("#txtServerSource").val().trim());
    formData.append = ("PriceLimit", $("#txtPriceLimit").val().trim());
    formData.append = ("ArabicInv", $("#txtArabicInv").val().trim());
    formData.append = ("ServerIP", $("#txtServerIP").val().trim());
    formData.append = ("ServerPWD", $("#txtServerPWD").val().trim());
    formData.append = ("InvMes1", $("#txtInvoiceMsg1").val().trim());
    formData.append = ("InvMes2", $("#txtInvoiceMsg2").val().trim());
    formData.append = ("ServerDatabase", $("#txtServerDB").val().trim());
    formData.append = ("CustBal_Ans", $("#txtWithCustBal").val().trim());
    formData.append = ("ItemDirectory", $("#txtItemDirectory").val().trim());
    formData.append = ("PoleYn", $("#txtPoleDisplay").val().trim());
    formData.append = ("PolePort", $("#txtPoleDisplayPort").val().trim());
    formData.append = ("PoleMes1", $("#txtPoleDisplayMsg").val().trim());
    formData.append = ("CashDrawer", $("#txtCashDrawer").val().trim());
    formData.append = ("PrinterType", $("#txtPrinterModel").val().trim());
    formData.append = ("ReprintInv", $("#txtReprintInv").val().trim());
    formData.append = ("Opencash", $("#txtOpenCashDrawer").val().trim());
    formData.append = ("itemcancel", $("#txtItemCancellation").val().trim());
    formData.append = ("invoice_cancel", $("#txtInvCancellation").val().trim());
    formData.append = ("hold1", $("#txtHoldInv1").val().trim());
    formData.append = ("hold2", $("#txtHoldInv2").val().trim());
    formData.append = ("hold3", $("#txtHoldInv3").val().trim());
    formData.append = ("Prefix", $("#txtPrefix").val().trim());
    formData.append = ("BARCODE_TYPE_CODE", $("#txtBarcodeType").val().trim());
    formData.append = ("ValidityDays", $("#txtValidityDays").val().trim());
    formData.append = ("Price_Check", $("#txtPriceChecker").val().trim());

    var data = formData;
    $.ajax({
        type: 'POST',
        data: data,
        processData: false,
        contentType: false,
        url: '/POSManageCommand/SaveCompany',
        success: function (data) {
            if (data == "Success") {
                swal({
                    title: "Success",
                    icon: "success",
                    button: "OK",
                    timer: 2000
                })
                CompanyInfoClick();
                if (window.parent !== window) window.parent.postMessage({ action: 'companySetupSaved' }, window.location.origin);
            }
        },
        error: function () {
            // alert("Something Problem");
            swal({
                title: "Something Problem",
                icon: "error",
                button: "OK",
                timer: 2000
            })
        }
    });
});
function convertImageToByteArray(file, callback) {
    var reader = new FileReader();
    reader.onload = function (event) {
        var binaryString = event.target.result;
        var bytes = new Uint8Array(binaryString.length);

        for (var i = 0; i < binaryString.length; i++) {
            bytes[i] = binaryString.charCodeAt(i);
        }

        if (callback && typeof callback === "function") {
            callback(bytes);
        }
    };

    reader.readAsBinaryString(file);
}

$('#CompanyInfoModal').on('keydown', 'input, select', function (e) {
    //$('#txtCompanyName').focus();
    //$('#txtCompanyName').select();
    //;;
    if (e.which === 13) {
        var self = $(this), form = self.parents('#tabContainer'), focusable, next;
        focusable = form.find('input'); //.filter(':visible')
        next = focusable.eq(focusable.index(this) + 1);
        if (next.length) {
            next.focus();
            next.select();
        }
        return false;
    }
});

$(".focusOnEnter").keydown(function (event) {
    if (event.keyCode == 13) {
        textboxes = $("input.focusOnEnter, select.focusOnEnter");
        currentBoxNumber = textboxes.index(this);
        if (textboxes[currentBoxNumber + 1] != null) {
            nextBox = textboxes[currentBoxNumber + 1]
            nextBox.focus();
            nextBox.select();
            event.preventDefault();
            return false;
        }
    }
    else if (event.keyCode == 37) {
        textboxes = $("input.focusOnEnter, select.focusOnEnter");
        currentBoxNumber = textboxes.index(this);
        if (textboxes[currentBoxNumber - 1] != null) {
            nextBox = textboxes[currentBoxNumber - 1]
            nextBox.focus();
            nextBox.select();
            event.preventDefault();
            return false;
        }
    }
    else if (event.keyCode == 39) {
        textboxes = $("input.focusOnEnter, select.focusOnEnter");
        currentBoxNumber = textboxes.index(this);
        if (textboxes[currentBoxNumber + 1] != null) {
            nextBox = textboxes[currentBoxNumber + 1]
            nextBox.focus();
            nextBox.select();
            event.preventDefault();
            return false;
        }
    }
});
$('#txtpassword').keydown(function (event) {
    if (event.keyCode == 13) {
        $('#iconbtnSend').click();
    }
});
$('#txtRepInvCust_No').keydown(function (event) {
    if (event.keyCode == 13) {
        $('#iconbtnReprntInv').click();
    }
});
$('#txtRepzShift').keydown(function (event) {
    if (event.keyCode == 13) {
        $('#iconbtnRePrintzReading').click();
    }
});
$('#txtRetInvno').keydown(function (event) {
    if (event.keyCode == 13) {
        $('#iconbtnRetInv').click();
    }
});

//FOR VALID IP ADDRESS
$('.validIP').keydown(function (e) {
    var key = (e.which) ? e.which : e.keyCode
    if (key == 13) {
        $(this).next('input').focus();
    }
    else if ((key > 31 && ((key >= 48 && key <= 57))) || key == 190 || key == 8) {
        return true;
    }
    else {
        return false;
    }
});
function ShowImagePreview(imageUploader, imagePreviewCmplogo) {


    if (imageUploader.files && imageUploader.files[0]) {
        var reader = new FileReader();
        reader.onload = function (e) {
            $(imagePreviewCmplogo).attr('src', e.target.result);

        }
        reader.readAsDataURL(imageUploader.files[0]);
    }
}
function ShowImagePreview1(imageUploader, lblMarketLogo) {
    if (imageUploader.files && imageUploader.files[0]) {
        var reader = new FileReader();
        reader.onload = function (e) {
            $(lblMarketLogo).attr('src', e.target.result);
        }
        reader.readAsDataURL(imageUploader.files[0]);
    }
}

// alert section
var str = $('#Message').val();
if (str != '') {
    //;

    if (str == "error") {
        swal({
            title: "Wrong password or Userid",
            icon: "success",
            button: "OK",
            timer: 2000
        })
        $('#txtUserName').focus();
    }
}
//

$(".UpDownFocus").keydown(function (event) {
    if ((event.keyCode >= 35 && event.keyCode <= 40) || (event.keyCode >= 48 && event.keyCode <= 57) || (event.keyCode >= 96 && event.keyCode <= 105) || event.keyCode == 13 || event.keyCode == 8 || event.keyCode == 38 || event.keyCode == 40 || event.keyCode == 37 || event.keyCode == 39 || event.keyCode == 75 || event.keyCode == 71 || event.keyCode == 72) {
        //if (event.keyCode == 13) {
        //    textboxes = $("input.UpDownFocus:not([readonly]), select.UpDownFocus");
        //    currentBoxNumber = textboxes.index(this);
        //    if (textboxes[currentBoxNumber + 1] != null) {
        //        nextBox = textboxes[currentBoxNumber + 1]
        //        nextBox.focus();
        //        nextBox.select();
        //        event.preventDefault();
        //        return false;
        //    }
        //}
        //else
        if (event.keyCode == 38) {
            textboxes = $("input.UpDownFocus:not([readonly]), select.UpDownFocus");
            currentBoxNumber = textboxes.index(this);
            if (textboxes[currentBoxNumber - 1] != null) {
                nextBox = textboxes[currentBoxNumber - 1]
                nextBox.focus();
                nextBox.select();
                event.preventDefault();
                return false;
            }
        }
        else if (event.keyCode == 40) {
            textboxes = $("input.UpDownFocus:not([readonly]), select.UpDownFocus");
            currentBoxNumber = textboxes.index(this);
            if (textboxes[currentBoxNumber + 1] != null) {
                nextBox = textboxes[currentBoxNumber + 1]
                nextBox.focus();
                nextBox.select();
                event.preventDefault();
                return false;
            }
        }
    } else { return false; }
});
$('.UpDownFocus').on('input', function (e) {
    $(this).val($(this).val().replace(/[^a-z0-9]/gi, ''));      //to remove special characters
    var value = $(this).val();
    var lastChar = value.charAt(value.length - 1);
    if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
        value = value.substring(0, value.length - 1);
        $(this).val(value);
    }
});

function QuantityChecker() {
    var qtyLimit = $('#hdnQtyLimit').val();
    var qty = $('#txtqty').val();
    if (parseFloat(qtyLimit) < parseFloat(qty)) {
        $('#txtqty').val(1);

        swal({
            title: "Not More than Quantity Limit ..!!!",
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtqty').focus();
        $('#txtqty').select();
        return;
    }
}
$('#txtqty').on('input', function (e) { autoCompleteOff(); QuantityChecker(); });
function ShareholderlimtChecker() {
    var shareholdernoLimit = $('#hdnshareholdernoLimit').val();
    //var custno = $('#txtcustno').val();
    var custno = $('#txtCustMobNo').val();
    if (parseFloat(shareholdernoLimit) < parseFloat(custno)) {
        //$('#txtcustno').val(0);
        $('#txtCustMobNo').val(0);

        swal({
            title: "Not More than Customer Limit ..!!!",
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        //$('#txtcustno').focus();
        //$('#txtcustno').select();
        $('#txtCustMobNo').focus();
        $('#txtCustMobNo').select();
        return;
    }
}

let custTimer = null;

$('#txtcustno')
    .on('keydown', function (e) {
        if (e.keyCode === 13) {   // ENTER
            e.preventDefault();
            //ShareholderlimtChecker();
        }
    })
    .on('change', function () {    // focus out
        //ShareholderlimtChecker();
    })
    .on('input', function () {   // typing / card / barcode
        autoCompleteOff();

        clearTimeout(custTimer);
        custTimer = setTimeout(function () {
            //ShareholderlimtChecker();
        }, 300);   // debounce (important)
    });


$(document).on('click', '#mytable tbody tr', function () {

    selectionMode = true;
    selectedRow = $(this).index();

    $('#mytable tbody tr').css('backgroundColor', '#FFFFFF');
    $(this).css('backgroundColor', '#AED6F1');

    //Force keyboard focus
    $('#keyboardFocusHelper').focus();
});


function GeneralItemClick() {
 
    isGenItemClicked = true;
    let input = document.getElementById("txtbarcode");
    //input.onkeypress = null;    
    //input.onkeypress = function (event) {
    //    return ValidAmount(event, this);
    //};
    input.focus();
}



// -----------------------------------------------------------------------------
// Standalone header POS Manage integration
// -----------------------------------------------------------------------------
function POSManageResize(mode) {
    try {
        window.parent.postMessage({ source: 'POSManage', mode: mode }, window.location.origin);
    } catch (e) { }
}

function POSManageCancelItem() {
    var table = document.getElementById('mytable');
    if (!table || table.rows.length <= 1) {
        swal({
            title: 'No Item Scan',
            icon: 'error',
            button: 'OK',
            timer: 2000
        });
        return;
    }

    selectedRow = -1;
    RowCLICK();
    $('#CurrentSaleModal').modal('show');
}

$(document).on('click', '#btnPMCancelSelected', function () {
    if (selectedRow < 0) {
        swal({
            title: 'Please Select Item ..!!!',
            icon: 'error',
            button: 'OK',
            timer: 2000
        });
        return;
    }

    $('#CurrentSaleModal').modal('hide');
    setTimeout(function () {
        buttonClick('Cancel Item');
    }, 250);
});

function POSManageGeneralItem() {
    $('#pmGeneralAmount').val('');
    $('#pmGeneralQty').val('1');
    $('#GeneralItemModal').modal('show');
    $('#GeneralItemModal').one('shown.bs.modal', function () {
        $('#pmGeneralAmount').focus();
    });
}

$(document).on('click', '#btnPMSaveGeneralItem', function () {
    var amount = $.trim($('#pmGeneralAmount').val());
    var qty = $.trim($('#pmGeneralQty').val());

    if (!$.isNumeric(amount) || parseFloat(amount) <= 0) {
        swal({ title: 'Enter Valid Amount', icon: 'error', button: 'OK', timer: 2000 });
        $('#pmGeneralAmount').focus();
        return;
    }

    if (!$.isNumeric(qty) || parseFloat(qty) <= 0) {
        swal({ title: 'Enter Valid Quantity', icon: 'error', button: 'OK', timer: 2000 });
        $('#pmGeneralQty').focus();
        return;
    }

    var amountInFils = Math.round(parseFloat(amount) * 1000);
    //if (amountInFils % 5 !== 0) {
    //    swal({ title: 'Invalid Amount', icon: 'error', button: 'OK', timer: 2000 });
    //    $('#pmGeneralAmount').focus();
    //    return;
    //}

    $('#txtbarcode').val(String(amountInFils));
    $('#txtqty').val(qty);
    isGenItemClicked = true;
    $('#GeneralItemModal').modal('hide');
    ChangeBarcode();
});

$(document).on('show.bs.modal', '.modal', function () {
    POSManageResize('wide');
});

$(document).on('hidden.bs.modal', '.modal', function () {
    setTimeout(function () {
        if ($('.modal.show').length === 0) {
            POSManageResize('compact');
        }
    }, 50);
});

$(function () {
    POSManageResize('compact');
});
var posManageStateLoaded = true;

var posManageStateRequest = null;
var posManageStateRefreshPending = false;
var posManageStateWaiters = [];

function FlushPOSManageStateWaiters() {
    if (!posManageStateLoaded ||
        posManageStateRequest ||
        posManageStateRefreshPending) {
        return;
    }

    var waiters =
        posManageStateWaiters.slice(0);

    posManageStateWaiters = [];

    $.each(waiters, function (_, callback) {
        if (typeof callback === 'function') {
            callback();
        }
    });
}

function RefreshPOSManageState(forceRefresh) {
    if (forceRefresh === true) {
        posManageStateLoaded = false;
    }

    if (posManageStateRequest) {
        if (forceRefresh === true) {
            posManageStateRefreshPending = true;
        }

        return posManageStateRequest;
    }

    var stateUrl =
        $('#posManageStateUrl').val();

    if (!stateUrl) {
        posManageStateLoaded = true;
        FlushPOSManageStateWaiters();
        return null;
    }

    posManageStateRequest = $.ajax({
        type: 'GET',
        url: stateUrl,
        cache: false,
        dataType: 'json'
    });

    posManageStateRequest.done(function (response) {
        if (!response ||
            response.success !== true) {
            return;
        }

        // Sirf current order table replace hogi.
        // Tile buttons aur complete POS Manage page reload nahi hogi.
        $('#ItemOrderList').html(
            response.orderHtml || ''
        );

        $('#hdnQtyLimit').val(
            response.qtyLimit == null
                ? 0
                : response.qtyLimit
        );

        $('#hdnshareholdernoLimit').val(
            response.shareholderLimit == null
                ? 0
                : response.shareholderLimit
        );

        selectedRow = -1;
        selectionMode = false;
        currentTableID = '';

        if (document.getElementById('mytable')) {
            if (typeof RowCLICK === 'function') {
                RowCLICK();
            }

            if (typeof UpDownArrow === 'function') {
                UpDownArrow();
            }

            if (typeof NetTotal === 'function') {
                NetTotal();
            }

            if (typeof TableScroll === 'function') {
                TableScroll();
            }
        }

        posManageStateLoaded = true;
    });

    posManageStateRequest.fail(function () {
        // Refresh fail ho to buttons permanently block nahi honge.
        // Existing already-loaded state continue karegi.
        posManageStateLoaded = true;
    });

    posManageStateRequest.always(function () {
        posManageStateRequest = null;

        // Modal open ke beech purani request chal rahi thi,
        // to ek final fresh request run hogi.
        if (posManageStateRefreshPending) {
            posManageStateRefreshPending = false;
            RefreshPOSManageState(true);
            return;
        }

        FlushPOSManageStateWaiters();
    });

    return posManageStateRequest;
}

function RunWhenPOSManageStateReady(callback) {
    if (posManageStateLoaded &&
        !posManageStateRequest &&
        !posManageStateRefreshPending) {

        callback();
        return;
    }

    posManageStateWaiters.push(callback);

    RefreshPOSManageState(false);
}

$(function () {
    RefreshPOSManageState(false);
});

window.addEventListener('message', function (event) {
    if (event.origin !== window.location.origin ||
        !event.data ||
        event.data.source !== 'POSManageHost' ||
        event.data.action !== 'refreshState') {
        return;
    }

    RefreshPOSManageState(true);
});
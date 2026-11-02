var currentElement = '';
var sumvalue = 0;
var change = 0;
var balance = 0;
var isPaymentModalActive = false;
$(":input:not([readonly='readonly'])").on('focus', function () {
    currentElement = this.id;
});
document.addEventListener('keyup', function (event) {
    if (isPaymentModalActive) {
        if (event.code == 'KeyK') {
            if ($('#txtCash').is('[readonly]')) {
                return;
            }
            $('#txtVisa').val(0);
            $('#txtMaster').val(0);
            $('#txtKnet').focus();
            $('#txtKnet').select();
            var cash = $('#txtCash').val();
            var knet = $('#txtKnet').val();
            if (Math.round(cash * 1000) % 5 == 0) {
                if (Math.round(knet * 1000) % 5 == 0) {
                    ClickKnet();
                    CardPay();
                    CheckKnet();
                }
                else {
                    $('#txtKnet').focus();
                    $('#txtKnet').select();
                }
            }
            else {
                $('#txtCash').focus();
                $('#txtCash').select();
            }
        }
        else if (event.code == 'KeyG') {
            if ($('#txtCash').is('[readonly]')) {
                return;
            }
            $('#txtMaster').val(0);
            $('#txtVisa').focus();
            $('#txtVisa').select();
            var cash = $('#txtCash').val();
            var knet = $('#txtKnet').val();
            var visa = $('#txtVisa').val();
            if (Math.round(cash * 1000) % 5 == 0) {
                if (Math.round(knet * 1000) % 5 == 0) {
                    if (Math.round(visa * 1000) % 5 == 0) {
                        ClickVisa();
                        CardPay();
                        CheckVisa();
                    }
                    else {
                        $('#txtVisa').focus();
                        $('#txtVisa').select();
                    }
                }
                else {
                    $('#txtKnet').focus();
                    $('#txtKnet').select();
                }
            }
            else {
                $('#txtCash').focus();
                $('#txtCash').select();
            }
        }
        else if (event.code == 'KeyH') {
            if ($('#txtCash').is('[readonly]')) {
                return;
            }
            $('#txtMaster').focus();
            $('#txtMaster').select();
            var cash = $('#txtCash').val();
            var knet = $('#txtKnet').val();
            var visa = $('#txtVisa').val();
            var master = $('#txtMaster').val();
            if (Math.round(cash * 1000) % 5 == 0) {
                if (Math.round(knet * 1000) % 5 == 0) {
                    if (Math.round(visa * 1000) % 5 == 0) {
                        if (Math.round(master * 1000) % 5 == 0) {
                            ClickMaster();
                            CardPay();
                            CheckMaster();
                        }
                        else {
                            $('#txtMaster').focus();
                            $('#txtMaster').select();
                        }
                    }
                    else {
                        $('#txtVisa').focus();
                        $('#txtVisa').select();
                    }
                }
                else {
                    $('#txtKnet').focus();
                    $('#txtKnet').select();
                }
            }
            else {
                $('#txtCash').focus();
                $('#txtCash').select();
            }
        }
    }
});
function checkblank() {
    if ($("#txtCash").val() == "") {
        $("#txtCash").val(0);
        $("#txtCash").select();
    }
    else if ($("#txtKnet").val() == "") {
        $("#txtKnet").val(0);
        $("#txtKnet").select();
    }
    else if ($("#txtVisa").val() == "") {
        $("#txtVisa").val(0);
        $("#txtVisa").select();
    }
    else if ($("#txtMaster").val() == "") {
        $("#txtMaster").val(0);
        $("#txtMaster").select();
    }
    else if ($("#txtAmex").val() == "") {
        $("#txtAmex").val(0);
        $("#txtAmex").select();
    }
    else if ($("#txtCoupon").val() == "") {
        $("#txtCoupon").val(0);
        $("#txtCoupon").select();
    }
}
function PayCardCash() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function PayCardKnet() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    cash = cash * 1000;
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function PayCardVisa() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    cash = cash * 1000;
    var knet = $('#txtKnet').val();
    knet = knet * 1000;
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function PayCardMaster() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    cash = cash * 1000;
    var knet = $('#txtKnet').val();
    knet = knet * 1000;
    var visa = $('#txtVisa').val();
    visa = visa * 1000;
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function PayCardAmex() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    cash = cash * 1000;
    var knet = $('#txtKnet').val();
    knet = knet * 1000;
    var visa = $('#txtVisa').val();
    visa = visa * 1000;
    var master = $('#txtMaster').val();
    master = master * 1000;
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function PayCardCoupon() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    cash = cash * 1000;
    var knet = $('#txtKnet').val();
    knet = knet * 1000;
    var visa = $('#txtVisa').val();
    visa = visa * 1000;
    var master = $('#txtMaster').val();
    master = master * 1000;
    var amex = $('#txtAmex').val();
    amex = amex * 1000;
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = sum;
    change = sum - (subTotal * 1000);
    change = (change / 1000).toFixed(3);
    balance = (subTotal * 1000) - sum;
    balance = (balance / 1000).toFixed(3);
}
function CardPay() {
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var payment = [];
    var values = { cash: cash, knet: knet, master: master, visa: visa, amex: amex, coupon: coupon };
    payment.push(values);
    var sum = 0;
    $.each(values, function (k, v) {
        sum += parseFloat(v);
    });
    sumvalue = (sum).toFixed(3);
    change = (sum - subTotal).toFixed(3);
    balance = (subTotal - sum).toFixed(3);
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
function FindLength() {
    var Amtv = $('#txtPayTotal').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    // If isDrcimal is true, return 'Number has a decimal place.'; otherwise, return 'It is a whole number.'
    if (isDecimal) { Amtv = Math.round(Amtv * 1000); }
    else { Amtv = Amtv; }
    //var iTemp = Amtv.replace(/^0+/, ''); // Remove the leading zeros
    //Amtv = iTemp;
    var subtotal1 = Amtv;
    var Amtv2 = $('#txtCash').val();
    var iTemp2 = Amtv2.replace(/^0+/, ''); // Remove the leading zeros
    Amtv2 = iTemp2;
    var cash = Amtv2;
    if ((parseFloat(subtotal1) + 30000) < parseFloat(cash)) {
        //alert('Please Enter Amount within a Limit..!!!');
        swal({
            title: "Please Enter Amount within a Limit..!!!",
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtCash').val($('#txtCash').val());
        $('#txtCash').focus();
        $('#txtCash').select();
        return false;
    } else { return true; }
}
$('#txtCash').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if ((charCode >= 35 && charCode <= 40) || (charCode >= 48 && charCode <= 57) || (charCode >= 96 && charCode <= 105) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39 || charCode == 75 || charCode == 71 || charCode == 72) {
        if (charCode == 75 || charCode == 71 || charCode == 72) {
            var lastChar = cash.charAt(cash.length - 1);
            if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
                cash = cash.substring(0, cash.length - 1);
                $('#txtCash').val(cash);
            }
        }
        else if (charCode == 13) {
            if ($('#txtCash').is('[readonly]')) {
                $('#iconButtonPay').click();
                return;
            }
            $('#lblpaymode').val('CASH');
            checkblank();
            if (FindLength()) {
                if (cash > 0) {
                    AmountConvert('txtCash');
                    cash = $('#txtCash').val();
                }
                if (Math.round(cash * 1000) % 5 == 0) {
                    CardPay();
                    if ((parseFloat(subTotal) + 30) >= parseFloat(sumvalue)) {
                        if (parseFloat(subTotal) <= parseFloat(sumvalue)) {
                            $('#lblPayChange').text("Change :");
                            $('#txtPayChange').val(change);
                            $('#ButtonPay').focus();
                            $('#iconButtonPay').click();
                        }
                        else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                            $('#lblPayChange').text("Balance :");
                            $('#txtKnet').val(balance);
                            $('#txtPayChange').val(balance);
                            $('#txtKnet').focus();
                            $('#txtKnet').select();
                            return;
                        }
                    }
                    else {
                        $('#txtCash').focus();
                        $('#txtCash').select();
                    }
                }
                else {
                    $('#txtCash').focus();
                    $('#txtCash').select();
                }
            }
        }
        else if (charCode == 38) {
            if ($('#txtCash').is('[readonly]')) {
                return;
            }
            AmountConvert('txtCash');
            cash = $('#txtCash').val();
            if (Math.round(cash * 1000) % 5 == 0) {
                ClickCash();
                CardPay();
                CheckCash();
                $('#txtCash').focus();
                $('#txtCash').select();
                return true;
            }
            else {
                $('#txtCash').focus();
                $('#txtCash').select();
            }
        }
        else if (charCode == 40) {
            if ($('#txtCash').is('[readonly]')) {
                return;
            }
            AmountConvert('txtCash');
            cash = $('#txtCash').val();
            if (Math.round(cash * 1000) % 5 == 0) {
                ClickKnet();
                CardPay();
                $('#txtKnet').focus();
                $('#txtKnet').select();
                CheckKnet();
                return true;
            }
            else {
                $('#txtCash').focus();
                $('#txtCash').select();
            }
        }
        //else if (charCode == 37 || charCode == 39) {
        //if (sumvalue < subTotal) {
        //    CardPay();
        //    $('#txtPayChange').val(balance);
        //}
        //else {
        //$('#txtCash').focus();
        //$('#txtCash').select();
        //}
        //}
    }
    else {
        return false;
    }
});
$('#txtCash').blur(function () {
    if ($('#txtCash').is('[readonly]')) {
        return;
    }
    if (isNumClicked) return;
    AmountConvert('txtCash');
});
$('#txtCash').on('input', function (e) {
    checkblank();
    if (FindLength()) {
        var cash = $('#txtCash').val();
        if (cash.includes('.')) {
            cash = cash.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
            $('#txtCash').val(cash);
        }
        //var lastChar = cash.charAt(cash.length - 1);
        //if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
        //    cash = cash.substring(0, cash.length - 1);
        //    $('#txtCash').val(cash);
        //}
        var subTotal = $('#txtPayTotal').val();
        var Amtv = $('#txtCash').val();
        //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
        var isDecimal = Amtv.includes('.');
        // If isDrcimal is true, return 'Number has a decimal place.'; otherwise, return 'It is a whole number.'
        if (isDecimal) {
            CardPay();
            if (parseFloat(subTotal) <= parseFloat(sumvalue)) {
                $('#lblPayChange').text("Change :");
                $('#txtPayChange').val(change);
            }
            else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                $('#lblPayChange').text("Balance :");
                $('#txtPayChange').val(balance);
                return;
            }
        }
        else {
            $('#txtCash').val($('#txtCash').val());;
            PayCardCash();
            if (sumvalue >= Math.round(subTotal * 1000)) {
                $('#txtPayChange').val(change);
                $('#lblPayChange').text("Change :");
            }
            if (sumvalue < Math.round(subTotal * 1000)) {
                $('#txtPayChange').val(balance);
                $('#lblPayChange').text("Balance :");
            }
        }
    }
});
$('#txtCash').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        return;
    }
    var cash = $('#txtCash').val();
    if (cash >= 0) {
        AmountConvert('txtCash');
        cash = $('#txtCash').val();
        if (Math.round(cash * 1000) % 5 == 0) {
            ClickCash();
            CardPay();
            CheckCash();
        }
        else {
            $('#txtCash').focus();
            $('#txtCash').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
function ClickCash() {
    $('#txtCash').val(0);
    $('#txtKnet').val(0);
    $('#txtVisa').val(0);
    $('#txtMaster').val(0);
    $('#txtAmex').val(0);
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtCash').focus();
    $('#txtCash').select();
}
function CheckCash() {
    var cash = $('#txtCash').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (parseFloat(subTotal) <= parseFloat(sumvalue)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtCash').val(balance);
        $('#txtPayChange').val(balance);
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
}
function ClickKnet() {
    $('#txtKnet').val(0);
    $('#txtVisa').val(0);
    $('#txtMaster').val(0);
    $('#txtAmex').val(0);
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtKnet').focus();
    $('#txtKnet').select();
}
function CheckKnet() {
    
    var cash = $('#txtCash').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (parseFloat(subTotal) == parseFloat(sumvalue)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(temp);
        //alert("Not more than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(balance);
        $('#txtKnet').val(balance);
        $('#txtKnet').focus();
        $('#txtKnet').select();
        return;
    }
}
$('#txtKnet').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39) {
        //if (charCode == 75 || charCode == 71 || charCode == 72) {
        //    var lastChar = knet.charAt(knet.length - 1);
        //    if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
        //        knet = knet.substring(0, knet.length - 1);
        //        $('#txtKnet').val(knet);
        //    }
        //}
        //else
        if (charCode == 13) {
            $('#lblpaymode').val('KNET');
            AmountConvert('txtKnet');
            knet = $('#txtKnet').val();
            if (Math.round(knet * 1000) % 5 == 0) {
                CardPay();
                if (parseFloat(subTotal) == parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Change :");
                    $('#txtPayChange').val(change);
                    $('#ButtonPay').focus();
                    $('#iconButtonPay').click();
                }
                else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
                    var temp = subTotal - cash;
                    temp = temp.toFixed(3);
                    $('#lblPayChange').text("Balance :");
                    $('#txtPayChange').val(temp);
                    //alert("Not more than Balance " + temp);
                    swal({
                        title: "Not more than Balance " + temp,
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });
                    //$('#txtKnet').val(temp);
                    $('#txtKnet').focus();
                    $('#txtKnet').select();
                    return false;
                }
                else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Balance :");
                    $('#txtVisa').val(balance);
                    $('#txtPayChange').val(balance);
                    $('#txtVisa').focus();
                    $('#txtVisa').select();
                    return false;
                }
            }
            else {
                $('#txtKnet').focus();
                $('#txtKnet').select();
            }
        }
        else if (charCode == 38) {
            AmountConvert('txtKnet');
            knet = $('#txtKnet').val();
            if (Math.round(knet * 1000) % 5 == 0) {
                ClickCash();
                CardPay();
                CheckCash();
                $('#txtCash').focus();
                $('#txtCash').select();
                return true;
            }
            else {
                $('#txtKnet').focus();
                $('#txtKnet').select();
            }
        }
        else if (charCode == 40) {
            AmountConvert('txtKnet');
            knet = $('#txtKnet').val();
            if (Math.round(knet * 1000) % 5 == 0) {
                ClickVisa();
                CardPay();
                $('#txtVisa').focus();
                $('#txtVisa').select();
                CheckVisa();
                return true;
            }
            else {
                $('#txtKnet').focus();
                $('#txtKnet').select()
            }
        }
    }
});
function ClickVisa() {
    $('#txtVisa').val(0);
    $('#txtMaster').val(0);
    $('#txtAmex').val(0);
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtVisa').focus();
    $('#txtVisa').select();

}
function CheckVisa() {
    
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (parseFloat(subTotal) == parseFloat(sumvalue)) {
        $('#lblPayChange').text("Change :");
        $('#txtPayChange').val(change);
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(temp);
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtKnet').focus();
        $('#txtKnet').select();
        return;
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(balance);
        $('#txtVisa').val(balance);
        $('#txtVisa').focus();
        $('#txtVisa').select();
        return;
    }
}
$('#txtKnet').blur(function () {
    if (isNumClicked) return;
    AmountConvert('txtKnet');
});
$('#txtKnet').on('input', function (e) {
    var knet = $('#txtKnet').val();
    if (knet.includes('.')) {
        knet = knet.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
        $('#txtKnet').val(knet);
    }
    //var lastChar = knet.charAt(knet.length - 1);
    //if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
    //    knet = knet.substring(0, knet.length - 1);
    //    $('#txtKnet').val(knet);
    //}
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var Amtv = $('#txtKnet').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    if (isDecimal) {
        $('#txtCash').val($('#txtCash').val());
        $('#txtKnet').val($('#txtKnet').val());
        CardPay();
        if (sumvalue == subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < subTotal) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
    else {
        PayCardKnet();
        if (sumvalue == Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
});
$('#txtKnet').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    AmountConvert('txtKnet');
    knet = $('#txtKnet').val();
    if (Math.round(cash * 1000) % 5 == 0) {
        if (Math.round(knet * 1000) % 5 == 0) {
            ClickKnet();
            CardPay();
            CheckKnet();
        }
        else {
            $('#txtKnet').focus();
            $('#txtKnet').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
$('#txtVisa').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39) {
        //if (charCode == 75 || charCode == 71 || charCode == 72) {
        //    var lastChar = visa.charAt(visa.length - 1);
        //    if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
        //        visa = visa.substring(0, visa.length - 1);
        //        $('#txtVisa').val(visa);
        //    }
        //}
        //else
        if (charCode == 13) {
            $('#lblpaymode').val('VISA');
            AmountConvert('txtVisa');
            visa = $('#txtVisa').val();
            if (Math.round(visa * 1000) % 5 == 0) {
                CardPay();
                if (parseFloat(subTotal) == parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Change :");
                    $('#txtPayChange').val(change);
                    $('#ButtonPay').focus();
                    $('#iconButtonPay').click();
                }
                else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
                    var temp = subTotal - cash - knet;
                    temp = temp.toFixed(3);
                    $('#lblPayChange').text("Balance :");
                    $('#txtPayChange').val(temp);
                    //alert("Not more than Balance " + temp);
                    swal({
                        title: "Not more than Balance " + temp,
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });
                    //$('#txtVisa').val(temp);
                    $('#txtVisa').focus();
                    $('#txtVisa').select();
                }
                else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Balance :");
                    $('#txtMaster').val(balance);
                    $('#txtPayChange').val(balance);
                    $('#txtMaster').focus();
                    $('#txtMaster').select();
                    return false;
                }
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else if (charCode == 38) {
            AmountConvert('txtVisa');
            visa = $('#txtVisa').val();
            if (Math.round(visa * 1000) % 5 == 0) {
                ClickKnet();
                CardPay();
                CheckKnet();
                $('#txtKnet').focus();
                $('#txtKnet').select();
                return true;
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else if (charCode == 40) {
            AmountConvert('txtVisa');
            visa = $('#txtVisa').val();
            if (Math.round(visa * 1000) % 5 == 0) {
                ClickMaster();
                CardPay();
                $('#txtMaster').focus();
                $('#txtMaster').select();
                CheckMaster();
                return true;
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
    }
});
function ClickMaster() {
    $('#txtMaster').val(0);
    $('#txtAmex').val(0);
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtMaster').focus();
    $('#txtMaster').select();
}
function CheckMaster() {
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (parseFloat(subTotal) == parseFloat(sumvalue)) {
        $('#lblPayChange').text("Change :");
        $('#txtPayChange').val(change);
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
        var temp = subTotal - cash - knet;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtVisa').focus();
        $('#txtVisa').select();
        return;
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(balance);
        $('#txtMaster').val(balance);
        $('#txtMaster').focus();
        $('#txtMaster').select();
        return;
    }
}
$('#txtVisa').blur(function () {
    if (isNumClicked) return;
    AmountConvert('txtVisa');
});
$('#txtVisa').on('input', function (e) {
    var visa = $('#txtVisa').val();
    if (visa.includes('.')) {
        visa = visa.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
        $('#txtVisa').val(visa);
    }
    //var lastChar = visa.charAt(visa.length - 1);
    //if (lastChar == 'k' || lastChar == 'g' || lastChar == 'h' || lastChar == 'K' || lastChar == 'G' || lastChar == 'H') {
    //    visa = visa.substring(0, visa.length - 1);
    //    $('#txtVisa').val(visa);
    //}
    checkblank();
    var subTotal = $('#txtPayTotal').val();
    var Amtv = $('#txtVisa').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    if (isDecimal) {
        $('#txtCash').val($('#txtCash').val());
        $('#txtKnet').val($('#txtKnet').val());
        $('#txtVisa').val($('#txtVisa').val());
        CardPay();
        if (sumvalue == subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < subTotal) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
    else {
        PayCardVisa();
        if (sumvalue == Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
});
$('#txtVisa').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    AmountConvert('txtVisa');
    visa = $('#txtVisa').val();
    if (Math.round(cash * 1000) % 5 == 0) {
        if (Math.round(knet * 1000) % 5 == 0) {
            if (Math.round(visa * 1000) % 5 == 0) {
                ClickVisa();
                CardPay();
                CheckVisa();
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else {
            $('#txtKnet').focus();
            $('#txtKnet').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
$('#txtMaster').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39) {
        if (charCode == 13) {
            $('#lblpaymode').val('MASTER');
            AmountConvert('txtMaster');
            master = $('#txtMaster').val();
            if (Math.round(master * 1000) % 5 == 0) {
                CardPay();
                if (parseFloat(subTotal) == parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Change :");
                    $('#txtPayChange').val(change);
                    $('#ButtonPay').focus();
                    $('#iconButtonPay').click();
                }
                else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
                    var temp = subTotal - cash - knet - visa;
                    temp = temp.toFixed(3);
                    $('#lblPayChange').text("Balance :");
                    $('#txtPayChange').val(temp);
                    //alert("Not more than Balance " + temp);
                    swal({
                        title: "Not more than Balance " + temp,
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });
                    //$('#txtMaster').val(temp);
                    $('#txtMaster').focus();
                    $('#txtMaster').select();
                    return;
                }
                else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Balance :");
                    $('#txtAmex').val(balance);
                    $('#txtPayChange').val(balance);
                    $('#txtAmex').focus();
                    $('#txtAmex').select();
                    return;
                }
            }
            else {
                $('#txtMaster').focus();
                $('#txtMaster').select();
            }
        }
        else if (charCode == 38) {
            AmountConvert('txtMaster');
            master = $('#txtMaster').val();
            if (Math.round(master * 1000) % 5 == 0) {
                ClickVisa();
                CardPay();
                CheckVisa();
                $('#txtVisa').focus();
                $('#txtVisa').select();
                return true;
            }
            else {
                $('#txtMaster').focus();
                $('#txtMaster').select();
            }
        }
        else if (charCode == 40) {
            AmountConvert('txtMaster');
            master = $('#txtMaster').val();
            if (Math.round(master * 1000) % 5 == 0) {
                ClickAmex();
                CardPay();
                $('#txtAmex').focus();
                $('#txtAmex').select();
                CheckAmex();
                return true;
            }
            else {
                $('#txtMaster').focus();
                $('#txtMaster').select();
            }
        }
    }
});
function ClickAmex() {
    $('#txtAmex').val(0);
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtAmex').focus();
    $('#txtAmex').select();
}
function CheckAmex() {
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtMaster').focus();
        $('#txtMaster').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet - visa;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtMaster').focus();
        $('#txtMaster').select();
    }
    else if (parseFloat(subTotal) == parseFloat(sumvalue)) {
        $('#lblPayChange').text("Change :");
        $('#txtPayChange').val(change);
        $('#txtMaster').focus();
        $('#txtMaster').select();
    }
    else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
        var temp = subTotal - cash - knet - visa;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtMaster').focus();
        $('#txtMaster').select();
        return;
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(balance);
        $('#txtAmex').val(balance);
        $('#txtAmex').focus();
        $('#txtAmex').select();
        return;
    }
}
$('#txtMaster').blur(function () {
    if (isNumClicked) return;
    AmountConvert('txtMaster');
});
$('#txtMaster').on('input', function (e) {
    checkblank();
    var master = $('#txtMaster').val();
    if (master.includes('.')) {
        master = master.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
        $('#txtMaster').val(master);
    }
    var subTotal = $('#txtPayTotal').val();
    var Amtv = $('#txtMaster').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    if (isDecimal) {
        $('#txtCash').val($('#txtCash').val());
        $('#txtKnet').val($('#txtKnet').val());
        $('#txtVisa').val($('#txtVisa').val());
        $('#txtMaster').val($('#txtMaster').val());
        CardPay();
        if (sumvalue == subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < subTotal) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
    else {
        PayCardMaster();
        if (sumvalue == Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
});
$('#txtMaster').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    AmountConvert('txtMaster');
    master = $('#txtMaster').val();
    if (Math.round(cash * 1000) % 5 == 0) {
        if (Math.round(knet * 1000) % 5 == 0) {
            if (Math.round(visa * 1000) % 5 == 0) {
                if (Math.round(master * 1000) % 5 == 0) {
                    ClickMaster();
                    CardPay();
                    CheckMaster();
                }
                else {
                    $('#txtMaster').focus();
                    $('#txtMaster').select();
                }
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else {
            $('#txtKnet').focus();
            $('#txtKnet').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
$('#txtAmex').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39) {
        if (charCode == 13) {
            $('#lblpaymode').val('AMEX');
            AmountConvert('txtAmex');
            amex = $('#txtAmex').val();
            if ((amex * 1000) % 5 == 0) {
                CardPay();
                if (parseFloat(subTotal) == parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Change :");
                    $('#txtPayChange').val(change);
                    $('#ButtonPay').focus();
                    $('#iconButtonPay').click();
                }
                else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
                    var temp = subTotal - cash - knet - visa - master;
                    temp = temp.toFixed(3);
                    $('#lblPayChange').text("Balance :");
                    $('#txtPayChange').val(temp);
                    //alert("Not more than Balance " + temp);
                    swal({
                        title: "Not more than Balance " + temp,
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });
                    //$('#txtAmex').val(temp);
                    $('#txtAmex').focus();
                    $('#txtAmex').select();
                    return;
                }
                else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Balance :");
                    $('#txtCoupon').val(balance);
                    $('#txtPayChange').val(balance);
                    $('#txtCoupon').focus();
                    $('#txtCoupon').select();
                    return;
                }
            }
            else {
                $('#txtAmex').focus();
                $('#txtAmex').select();
            }
        }
        else if (charCode == 38) {
            AmountConvert('txtAmex');
            amex = $('#txtAmex').val();
            if ((amex * 1000) % 5 == 0) {
                ClickMaster();
                CardPay();
                CheckMaster();
                $('#txtMaster').focus();
                $('#txtMaster').select();
                return true;
            }
            else {
                $('#txtAmex').focus();
                $('#txtAmex').select();
            }
        }
        else if (charCode == 40) {
            AmountConvert('txtAmex');
            amex = $('#txtAmex').val();
            if ((amex * 1000) % 5 == 0) {
                ClickCoupon();
                CardPay();
                $('#txtCoupon').focus();
                $('#txtCoupon').select();
                CheckCoupon();
                return true;
            }
            else {
                $('#txtAmex').focus();
                $('#txtAmex').select();
            }
        }
    }
});
function ClickCoupon() {
    $('#txtCoupon').val(0);
    $('#txtReturn').val(0);
    $('#txtCoupon').focus();
    $('#txtCoupon').select();
}
function CheckCoupon() {
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var subTotal = $('#txtPayTotal').val();
    if (parseFloat(cash) >= parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtCash').focus();
        $('#txtCash').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtKnet').focus();
        $('#txtKnet').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtVisa').focus();
        $('#txtVisa').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtMaster').focus();
        $('#txtMaster').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet - visa;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtMaster').focus();
        $('#txtMaster').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master) + parseFloat(amex)).toFixed(3)) == parseFloat(subTotal)) {
        $('#txtPayChange').val(change);
        $('#lblPayChange').text("Change :");
        $('#txtAmex').focus();
        $('#txtAmex').select();
    }
    else if (((parseFloat(cash) + parseFloat(knet) + parseFloat(visa) + parseFloat(master) + parseFloat(amex)).toFixed(3)) > parseFloat(subTotal)) {
        var temp = subTotal - cash - knet - visa - amex;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtAmex').focus();
        $('#txtAmex').select();
    }
    else if (parseFloat(subTotal) == parseFloat(sumvalue)) {
        $('#lblPayChange').text("Change :");
        $('#txtPayChange').val(change);
        $('#txtAmex').focus();
        $('#txtAmex').select();
    }
    else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
        var temp = subTotal - cash - knet - visa - master;
        temp = temp.toFixed(3);
        $('#txtPayChange').val(temp);
        $('#lblPayChange').text("Balance :");
        //alert("Not More than Balance " + temp);
        swal({
            title: "Not more than Balance " + temp,
            icon: "warning",
            button: "OK",
            timer: 2000
        });
        $('#txtAmex').focus();
        $('#txtAmex').select();
        return;
    }
    else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
        $('#lblPayChange').text("Balance :");
        $('#txtPayChange').val(balance);
        $('#txtCoupon').val(balance);
        $('#txtCoupon').focus();
        $('#txtCoupon').select();
        return;
    }
}
$('#txtAmex').blur(function () {
    if (isNumClicked) return;
    AmountConvert('txtAmex');
});
$('#txtAmex').on('input', function (e) {
    checkblank();
    var amex = $('#txtAmex').val();
    if (amex.includes('.')) {
        amex = amex.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
        $('#txtAmex').val(amex);
    }
    var subTotal = $('#txtPayTotal').val();
    var Amtv = $('#txtAmex').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    if (isDecimal) {
        $('#txtCash').val($('#txtCash').val());
        $('#txtKnet').val($('#txtKnet').val());
        $('#txtVisa').val($('#txtVisa').val());
        $('#txtMaster').val($('#txtMaster').val());
        $('#txtAmex').val($('#txtAmex').val());
        CardPay();
        if (sumvalue == subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < subTotal) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > subTotal) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
    else {
        PayCardAmex();
        if (sumvalue == Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (sumvalue < Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (sumvalue > Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
});
$('#txtAmex').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    AmountConvert('txtAmex');
    amex = $('#txtAmex').val();
    if (Math.round(cash * 1000) % 5 == 0) {
        if (Math.round(knet * 1000) % 5 == 0) {
            if (Math.round(visa * 1000) % 5 == 0) {
                if (Math.round(master * 1000) % 5 == 0) {
                    if (Math.round(amex * 1000) % 5 == 0) {
                        ClickAmex();
                        CardPay();
                        CheckAmex();
                    }
                    else {
                        $('#txtAmex').focus();
                        $('#txtAmex').select();
                    }
                }
                else {
                    $('#txtMaster').focus();
                    $('#txtMaster').select();
                }
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else {
            $('#txtKnet').focus();
            $('#txtKnet').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
$('#txtCoupon').keydown(function (evt) {
    var subTotal = $('#txtPayTotal').val();
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)) || charCode == 13 || charCode == 8 || charCode == 38 || charCode == 40 || charCode == 37 || charCode == 39) {
        if (charCode == 13) {
            $('#lblpaymode').val('COUPON');
            AmountConvert('txtCoupon');
            coupon = $('#txtCoupon').val();
            if (Math.round(coupon * 1000) % 5 == 0) {
                CardPay();
                if (parseFloat(subTotal) == parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Change :");
                    $('#txtPayChange').val(change);
                    $('#ButtonPay').focus();
                    $('#iconButtonPay').click();
                }
                else if (parseFloat(subTotal) < parseFloat(sumvalue)) {
                    var temp = subTotal - cash - knet - visa - master - amex;
                    temp = temp.toFixed(3);
                    $('#lblPayChange').text("Balance :");
                    $('#txtPayChange').val(temp);
                    //alert("Not more than Balance " + temp);
                    swal({
                        title: "Not more than Balance " + temp,
                        icon: "warning",
                        button: "OK",
                        timer: 2000
                    });
                    //$('#txtCoupon').val(temp);
                    $('#txtCoupon').focus();
                    $('#txtCoupon').select();
                    return;
                }
                else if (parseFloat(subTotal) > parseFloat(sumvalue)) {
                    $('#lblPayChange').text("Balance :");
                    //$('#txtReturn').val(balance);
                    $('#txtPayChange').val(balance);
                    $('#txtCoupon').focus();
                    $('#txtCoupon').select();
                    return;
                }
            }
            else {
                $('#txtCoupon').focus();
                $('#txtCoupon').select();
            }
        }
        else if (charCode == 38) {
            AmountConvert('txtCoupon');
            coupon = $('#txtCoupon').val();
            if (Math.round(coupon * 1000) % 5 == 0) {
                ClickAmex();
                CardPay();
                CheckAmex();
                $('#txtAmex').focus();
                $('#txtAmex').select();
                return true;
            }
            else {
                $('#txtCoupon').focus();
                $('#txtCoupon').select();
            }
        }
        else if (charCode == 40) {
            AmountConvert('txtCoupon');
            coupon = $('#txtCoupon').val();
            if (Math.round(coupon * 1000) % 5 == 0) {
                ClickCoupon();
                CardPay();
                $('#txtCoupon').focus();
                $('#txtCoupon').select();
                CheckCoupon();
                return true;
            }
            else {
                $('#txtCoupon').focus();
                $('#txtCoupon').select();
            }
        }
    }
});
$('#txtCoupon').blur(function () {
    if (isNumClicked) return;
    AmountConvert('txtCoupon');
});
$('#txtCoupon').on('input', function (e) {
    checkblank();
    var coupon = $('#txtCoupon').val();
    if (coupon.includes('.')) {
        coupon = coupon.replace(/(\..*)\./g, '$1').replace(new RegExp("(\\.[\\d]{3}).", "g"), '$1');
        $('#txtCoupon').val(coupon);
    }
    var subTotal = $('#txtPayTotal').val();
    var Amtv = $('#txtCoupon').val();
    //var isDecimal = (Amtv - Math.floor(Amtv)) !== 0;
    var isDecimal = Amtv.includes('.');
    if (isDecimal) {
        $('#txtCash').val($('#txtCash').val());
        $('#txtKnet').val($('#txtKnet').val());
        $('#txtVisa').val($('#txtVisa').val());
        $('#txtMaster').val($('#txtMaster').val());
        $('#txtAmex').val($('#txtAmex').val());
        $('#txtCoupon').val($('#txtCoupon').val());
        CardPay();
        if (parseFloat(sumvalue) == parseFloat(subTotal)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (parseFloat(sumvalue) < parseFloat(subTotal)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (parseFloat(sumvalue) > parseFloat(subTotal)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
    }
    else {
        PayCardCoupon();
        if (parseFloat(sumvalue) == Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");
        }
        if (parseFloat(sumvalue) < Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(balance);
            $('#lblPayChange').text("Balance :");
        }
        else if (parseFloat(sumvalue) > Math.round(subTotal * 1000)) {
            $('#txtPayChange').val(change);
            $('#lblPayChange').text("Change :");;
        }
    }
});
$('#txtCoupon').on('click', function (e) {
    if ($('#txtCash').is('[readonly]')) {
        $('#txtCash').focus();
        $('#txtCash').select();
        return;
    }
    var cash = $('#txtCash').val();
    var knet = $('#txtKnet').val();
    var visa = $('#txtVisa').val();
    var master = $('#txtMaster').val();
    var amex = $('#txtAmex').val();
    var coupon = $('#txtCoupon').val();
    AmountConvert('txtCoupon');
    coupon = $('#txtCoupon').val();
    if (Math.round(cash * 1000) % 5 == 0) {
        if (Math.round(knet * 1000) % 5 == 0) {
            if (Math.round(visa * 1000) % 5 == 0) {
                if (Math.round(master * 1000) % 5 == 0) {
                    if (Math.round(amex * 1000) % 5 == 0) {
                        if (Math.round(coupon * 1000) % 5 == 0) {
                            ClickCoupon();
                            CardPay();
                            CheckCoupon();
                        }
                        else {
                            $('#txtCoupon').focus();
                            $('#txtCoupon').select();
                        }
                    }
                    else {
                        $('#txtAmex').focus();
                        $('#txtAmex').select();
                    }
                }
                else {
                    $('#txtMaster').focus();
                    $('#txtMaster').select();
                }
            }
            else {
                $('#txtVisa').focus();
                $('#txtVisa').select();
            }
        }
        else {
            $('#txtKnet').focus();
            $('#txtKnet').select();
        }
    }
    else {
        $('#txtCash').focus();
        $('#txtCash').select();
    }
});
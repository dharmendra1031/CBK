
$(document).ready(function () {
    $('input:text:first').focus();
    autocopleteOff();
    // Navigation();
    // RowCLICK();
});

//FOR DATE VALIDATION
var specialKeys = new Array();
specialKeys.push(8); //Backspace
function IsNumeric(e) {
    var keyCode = e.which ? e.which : e.keyCode
    var ret = ((keyCode >= 48 && keyCode <= 57 || keyCode == 45) || specialKeys.indexOf(keyCode) != -1);
    //document.getElementById("error").style.display = ret ? "none" : "inline";
    return ret;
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
function Disablekey() {
    $(document).keydown(function (event) {
        var pressedKey = String.fromCharCode(event.keyCode).toLowerCase();

        if (event.ctrlKey && (pressedKey == "u")) {
            // alert('Sorry, This Functionality Has Been Disabled!');
            //disable key press porcessing
            return false;
        }
    });
    if (document.layers) {
        //Capture the MouseDown event.
        document.captureEvents(Event.MOUSEDOWN);

        //Disable the OnMouseDown event handler.
        $(document).mousedown(function () {
            return false;
        });
    }
    else {
        //Disable the OnMouseUp event handler.
        $(document).mouseup(function (e) {
            if (e != null && e.type == "mouseup") {
                //Check the Mouse Button which is clicked.
                if (e.which == 2 || e.which == 3) {
                    //If the Button is middle or right then disable.
                    return false;
                }
            }
        });
    }
    //Disable the Context Menu event.
    $(document).contextmenu(function () {
        return false;
    });
}

$(".focusOnEnter").keydown(function (event) {
    var textboxes = $("input.focusOnEnter, select.focusOnEnter, button.focusOnEnter");
    var currentBoxNumber = textboxes.index(this);

    if (event.keyCode === 13) { // Enter key
        event.preventDefault();
        if (textboxes[currentBoxNumber + 1]) {
            var nextBox = $(textboxes[currentBoxNumber + 1]);
            nextBox.focus();
            if (nextBox.is('select')) {
                // Do nothing special for select elements
            } else if (nextBox.is('input[type="text"]')) {
                nextBox.select();
            }

            return false;
        }
    } else if (event.keyCode === 37) { // Left Arrow key
        if (textboxes[currentBoxNumber - 1]) {
            var prevBox = $(textboxes[currentBoxNumber - 1]);
            prevBox.focus();
            if (prevBox.is('input[type="text"]')) {
                prevBox.select();
            }
            event.preventDefault();
            return false;
        }
    } else if (event.keyCode === 39) { // Right Arrow key
        if (textboxes[currentBoxNumber + 1]) {
            var nextBox = $(textboxes[currentBoxNumber + 1]);
            nextBox.focus();
            if (nextBox.is('input[type="text"]')) {
                nextBox.select();
            }
            event.preventDefault();
            return false;
        }
    }
});
$('input[type=text]').each(function () {
    this.setAttribute("autocomplete", "off");
});

function autocopleteOff() {
    $('input[type=text]').each(function () {
        this.setAttribute("autocomplete", "off");
    });
}
// Global: zero value par focus aaye to complete value select ho
$(document).on('focusin', 'input:text:not([readonly])', function () {
    var input = this;
    var value = $.trim(input.value);

    //if (value !== '' && !isNaN(value) && Number(value) === 0) {
    if (value !== '' && !isNaN(value)) {
        setTimeout(function () {
            if (document.activeElement === input) {
                input.select();
            }
        }, 0);
    }
});
//function BindSuppCode() {
//    id = 1;
//    $.ajax({
//        async: true,
//        type: 'GET',
//        dataType: 'JSON',
//        data: { id: id },
//        url: '/Supplier/BindSuppCode',
//        success: function (data) {
//            if (data != null) {
//                $("#SUPP_CODE").val(data);
//                $('#SUPP_NAME_ENG').val('');
//                $('#SUPP_NAME').val('');
//                $('#Phone').val('');
//                $('#SUPP_NAME_ENG').focus();
//            }
//        },
//        error: function () {
//            alert("Record Not Found");
//        }
//    });
//}
var isEditMode = false;
function BindSuppCode() {

    $.ajax({
        type: 'GET',
        url: '/Supplier/BindSuppCode',
        dataType: 'json',

        success: function (data) {
            if (data) {
                $("#SUPP_CODE").val(data);
                $('#SUPP_NAME_ENG').val('');
                $('#SUPP_NAME').val('');
                $('#Phone').val('');
                $('#SUPP_NAME_ENG').focus();
            }
        },

        error: function () {
            swal({
                title: "Error",
                text: "Code generate failed",
                icon: "error"
            });
        }
    });
}

function rowdoubleclick() {
    $("#SupplierTable tr").not(':first').dblclick(function () {
        var row = $(this).closest("tr")[0];
        isEditMode = true;
        $("#IsEditMode").val("true");
        $('#SUPP_CODE').val(row.cells[1].innerHTML);
        $('#SUPP_NAME').val(row.cells[2].innerHTML);
        $('#SUPP_NAME_ENG').val(row.cells[3].innerHTML);
        $('#Phone').val(row.cells[4].innerHTML);

        $('#SUPP_NAME_ENG').focus();
        selectionMode = false;
    });
}

function Rowclick() {
    $("#SupplierTable tr").on("click", function () {
        $(this).parents("table").find("tr").not(':first').css("background", "white");
        $(this).css('background-color', '#F9E79F');
        selectedRow = $(this).index();
        selectionMode = true;
        UpDownArrow();
    });
}

var selectionMode = false;
var selectedRow = -1;

function UpDownArrow() {
    var rows = document.getElementById("SupplierTable").children.item(0).children;

    document.onkeydown = function (e) {
        if (selectionMode) {
            e.preventDefault();

            for (i = 1; i < rows.length; i++) {
                rows[i].style.backgroundColor = "#FFFFFF";
            }

            if (e.keyCode == 38) selectedRow--;
            else if (e.keyCode == 40) selectedRow++;
            else selectionMode = false;

            if (selectedRow >= rows.length) selectedRow = -1;
            else if (selectedRow < 1) selectedRow = rows.length - 1;

            rows[selectedRow].style.backgroundColor = "#F9E79F";

            if (e.keyCode == 13) {
                var row = rows[selectedRow];

                $("#SUPP_CODE").val(row.children[1].innerHTML.trim());
                $('#SUPP_NAME').val(row.children[2].innerHTML.trim());
                $('#SUPP_NAME_ENG').val(row.children[3].innerHTML.trim());
                $('#Phone').val(row.children[4].innerHTML.trim());

                $('#SUPP_NAME_ENG').focus();
                selectionMode = false;
            }
        }
    };
}

// DELETE
$('#btnDelete').click(function () {
    swal({
        title: 'Are you sure?',
        text: 'Delete this supplier?',
        icon: 'warning',
        buttons: true
    }).then((result) => {
        if (result) {
            var selected = [];
            $("#SupplierTable input:checked").each(function () {
                var row = $(this).closest("tr")[0];
                selected.push(row.cells[1].innerHTML);
            });

            $.post('/Supplier/Delete', { deleteSupp: selected }, function (result) {
                $("#refresh").html(result);
                BindSuppCode();
                rowdoubleclick();
                Rowclick();
                UpDownArrow();

                var msg = $("#Message").data("value");
                swal({
                    title: msg,
                    icon: iconType,
                    button: "OK",
                    timer: 2000
                });
            });
        }
    });
});

// CLEAR
$('#Clear').click(function () {
    BindSuppCode();
    isEditMode = false;
    $("#IsEditMode").val("false"); // ADD THIS
});

// SAVE
$('#Submit').click(function () {
    
    let msg = '';
    var language = $("#hdnLanguage").val();

    var code = $('#SUPP_CODE').val();
    var name = $('#SUPP_NAME').val();
    var nameEng = $('#SUPP_NAME_ENG').val();
    var phone = $('#Phone').val();

    if (code == '') {
        $('#SUPP_CODE').focus();
        return;
    }

    if (name == '') {
        $('#SUPP_NAME').focus();
        return;
    }

    if (nameEng == '') {
        $('#SUPP_NAME_ENG').focus();
        return;
    }

    if (phone == '') {
        $('#Phone').focus();
        return;
    }

    // 8 digit validation
    if (!/^\d{8}$/.test(phone)) {
        msg = (language === "en") ? 'Enter exactly 8 digit number' : 'دخل رقمًا مكونًا من 8 أرقام بالضبط';
        swal({
            title: "Invalid Mobile",
            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        $('#Phone').focus();
        return;
    }

    var supplier = {
        SUPP_CODE: code,
        SUPP_NAME: name,
        SUPP_NAME_ENG: nameEng,
        Phone: phone,
        IsEditMode: $("#IsEditMode").val() // ADD THIS
    };

    $.ajax({
        type: "POST",
        url: "/Supplier/Index",
        data: supplier,
        success: function (data) {
           
            $("#refresh").html(data);

            var successMsg = $("#msgBox").data("success");
            var errorMsg = $("#msgBox").data("error");

            var finalMsg = "";
            var iconType = "success";

            if (errorMsg && errorMsg !== "") {

                iconType = "error";

                // ✅ Split multiple errors
                var errors = errorMsg.split(",");

                // Trim spaces
                errors = errors.map(e => e.trim());

                // ✅ Handle Phone error
                if (errors.includes("PhoneNoAlready")) {
                    swal({
                        title: "Phone number already exists",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    });

                    $('#Phone').val('');
                    $('#Phone').focus();
                }

                // ✅ Handle SUPP_NAME error
                if (errors.includes("Supplier Name already exists")) {
                    swal({
                        title: "Supplier Name already exists",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    });

                    $('#SUPP_NAME').focus().select();
                }

                // ✅ Handle SUPP_NAME_ENG error
                if (errors.includes("Supplier Name Eng already exists")) {
                    swal({
                        title: "Supplier Name Eng already exists",
                        icon: "error",
                        button: "OK",
                        timer: 2000
                    });

                    $('#SUPP_NAME_ENG').focus().select();
                }

                rowdoubleclick();
                Rowclick();
                UpDownArrow();
                return;
            }

            else if (successMsg && successMsg !== "") {
                finalMsg = successMsg;
                iconType = "success";

                swal({
                    title: finalMsg,
                    icon: iconType,
                    button: "OK",
                    timer: 2000
                });

                BindSuppCode();
                isEditMode = false;
                $("#IsEditMode").val("false");
            }

            rowdoubleclick();
            Rowclick();
            UpDownArrow();
        },
        error: function (err) {
            console.log(err);
        }
    });

});

// GET BY CODE
$('#SUPP_CODE').on('blur', function () {
    var code = $(this).val();
    $('#SUPP_NAME').val('');
    $('#SUPP_NAME_ENG').val('');
    $('#Phone').val('');
    $.get('/Supplier/GetSupplier', { SuppCode: code }, function (data) {

        if (data && data.SUPP_NAME) {
            $('#SUPP_NAME').val(data.SUPP_NAME || '');
            $('#SUPP_NAME_ENG').val(data.SUPP_NAME_ENG || '');
            $('#Phone').val(data.Phone || '');
        }
    });
});

// SEARCH
$('#txtSuppSearch').on('input', function () {
    $.get('/Supplier/SuppSearch', { SuppSearch: $(this).val() }, function (data) {
        $("#refresh").html(data);
        rowdoubleclick();
        Rowclick();
    });
});
$('#Submit').click(function () {
    
    let msg = '';
    var language = $("#hdnLanguage").val();
    var phone = $('#Phone').val();

    if (!/^\d{8}$/.test(phone)) {
        msg = (language === "en") ? 'Enter exactly 8 digit number' : 'دخل رقمًا مكونًا من 8 أرقام بالضبط';
        swal({
            title: "Invalid Mobile",
            text: msg,
            icon: "error",
            button: "OK",
            timer: 2000
        });
        $('#Phone').focus();
        return;
    }

    // baki save code...
});
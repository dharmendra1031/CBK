function BindGroupCode() {
    id = 1;
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { id: id },
        url: '/Group/BindGroupCode',
        success: function (data) {
            if (data != null) {

                $("#GROUP_CODE").val(data);
                $('#GROUP_NAME_ENG').val('');
                $('#GROUP_NAME_Arb').val('');
                $('#GROUP_NAME_ENG').focus();
            }
        },
        error: function () {
            alert("Record Not Found");
        }
    });
}
function rowdoubleclick() {
    $("#GroupTable tr").not(':first').dblclick(function (e) {
        var row = $(this).closest("tr")[0];
        // alert(row.cells[1].innerHTML)
        $('#GROUP_CODE').val(row.cells[1].innerHTML);
        $('#GROUP_NAME_Arb').val(row.cells[2].innerHTML);
        $('#GROUP_NAME_ENG').val(row.cells[3].innerHTML);
        var rows = document.getElementById("GroupTable").children.item(0).children;
        for (i = 1; i < rows.length; i++) {
            rows[i].style.backgroundColor = "#FFFFFF";
        }
        $('#GROUP_NAME_ENG').focus();
        selectionMode = false;
    })
}
function Rowclick() {
    $("#GroupTable tr").on("click", function () {
        $(this).parents("table").find("tr").not(':first').each(function () {
            $(this).attr("style", "BACKGROUND-COLOR: white;");
        });
        $(this).attr('style', 'background-color:#F9E79F');
        $(this).parents("table").find("tr:first").attr('style', 'background-color:#488198;color:white;height:35px;');
        selectedRow = $(this).index();
        selectionMode = true;
        UpDownArrow();
    });
}
var selectionMode = false;
var selectedRow = -1;
function UpDownArrow() {
    var rows = document.getElementById("GroupTable").children.item(0).children;
    document.onkeydown = function (e) {
        if (selectionMode) {
            //Prevent page scrolling on keypress
            e.preventDefault();
            //Clear out old row's color
            for (i = 1; i < rows.length; i++) {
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
            } else if (selectedRow < 1) {
                selectedRow = rows.length - 1;
            }
            //Set new row's color
            rows[selectedRow].style.backgroundColor = "#F9E79F";
            //rows[selectedRow].scrollIntoView(0, 0);
            rows[selectedRow].scrollIntoView({
                behavior: 'smooth',
                block: 'center'
            });
            if (e.keyCode == 13) {
                var row = document.getElementById("GroupTable").children.item(0).children[selectedRow];
                //alert(row.children[1].innerHTML.trim());
                $("#GROUP_CODE").val(row.children[1].innerHTML.trim());
                $('#GROUP_NAME_Arb').val(row.children[2].innerHTML.trim());
                $('#GROUP_NAME_ENG').val(row.children[3].innerHTML.trim());
                $('#GROUP_NAME_ENG').focus();
                selectedRow = -1;
                for (i = 1; i < rows.length; i++) {
                    rows[i].style.backgroundColor = "#FFFFFF";
                }
                selectionMode = false;
            }
        }
    };
}
$('#btnDelete').click(function () {
    
    swal({
        title: 'Are you sure?',
        text: 'Are you sure you want to delete this!',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel',
        buttons: true,

    }).then((result) => {
        if (result) {
            var selectedCheckboxes = new Array();
            $("#GroupTable input:checked").each(function () {
               
                var row = $(this).closest("tr")[0];
                selectedCheckboxes.push(row.cells[1].innerHTML);
                //var value = $('#GroupTable').find('tr')[1].children.item(1).innerHTML;
                //selectedCheckboxes.push(value);
            });
            $.ajax({
                url: '/Group/Delete',
                type: "POST",
                //dataType: "json",
                data: { deletegrup: selectedCheckboxes },
                //contentType: 'application/json; charset=utf-8',
                success: function (result) {
                    $("#refresh").html(result);
                    //window.location.href = "/GroupAddData/Index";
                    BindGroupCode();
                    var str = $("#Message").data("value");
                    //alert(str);
                    swal({
                        title: str,
                        icon: "success",
                        button: "OK",
                        timer: 2000
                    })
                    rowdoubleclick();
                    Rowclick();
                    UpDownArrow();
                    return
                }
            });
        }
    });
})
$('#Clear').click(function () {
    BindGroupCode();
})
$('#Submit').click(function () {

    var gcode = $('#GROUP_CODE').val();
    var gnameng = $('#GROUP_NAME_ENG').val();
    var gnamearb = $('#GROUP_NAME_Arb').val();
    if (gcode == '') { $('#GROUP_CODE').focus(); return }
    if (gnameng == '') { $('#GROUP_NAME_ENG').focus(); return }
    if (gnamearb == '') { $('#GROUP_NAME_Arb').focus(); return }
    var TGroup = {
        GROUP_CODE: $('#GROUP_CODE').val(),
        GROUP_NAME_ENG: $('#GROUP_NAME_ENG').val(),
        GROUP_NAME_Arb: $('#GROUP_NAME_Arb').val()
    };
    $.ajax({
        type: "post",
        url: "/Group/Index",
        data: TGroup,
        success: function (data) {
           
            $("#refresh").html(data);

            BindGroupCode();
            rowdoubleclick();
            Rowclick();
            UpDownArrow();

            //var successMsg = $("#Message").data("success");
            //var errorMsg = $("#Message").data("error");
            var successMsg = $("#msgBox").data("success");
            var errorMsg = $("#msgBox").data("error");
            if (errorMsg && errorMsg !== "") {
                swal({
                    title: errorMsg,
                    icon: "error",
                    button: "OK"
                }).then(function () {
                    $("#GROUP_NAME_ENG").focus();
                });
            }
            else if (successMsg && successMsg !== "") {
                swal({
                    title: successMsg,
                    icon: "success",
                    button: "OK",
                    timer: 2000
                });
            }
        },
        error: function (errors) {
            console.error(errors);
        }
    })
})
$('#GROUP_CODE').on('change', function (evt) {
    var gcode = $('#GROUP_CODE').val();
    if (gcode != '') {
        $.ajax({
            async: true,
            type: 'GET',
            dataType: 'JSON',
            contentType: 'application/json; charset=utf-8',
            data: { Groupcode: gcode },
            url: '/Group/GetGroup',
            success: function (data) {
                if (data != null) {
                    $('#GROUP_NAME_ENG').val(data.GROUP_NAME_ENG);
                    $('#GROUP_NAME_Arb').val(data.GROUP_NAME_Arb);
                    $('#GROUP_NAME_ENG').select();
                    $('#GROUP_NAME_ENG').focus();
                } else {
                    ResetGroupcode();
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
                ResetGroupcode();
                rowdoubleclick();
                Rowclick();
                UpDownArrow();
            }
        });
    }
});
function ResetGroupcode() {
    $('#GROUP_NAME_ENG').val('');
    $('#GROUP_NAME_Arb').val('');
    $('#GROUP_CODE').select();
    $('#GROUP_CODE').focus();
}

$('#txtGroupSearch').on('input', function (evt) {
    var gcodeSearch = $('#txtGroupSearch').val();
    $.ajax({
        async: true,
        type: 'GET',
        //dataType: 'JSON',
        //contentType: 'application/json; charset=utf-8',
        data: { GcodeSearch: gcodeSearch },
        url: '/Group/GcodeSearch',
        success: function (data) {
            $("#refresh").html(data);
            rowdoubleclick(); Rowclick();
        },
        error: function () {
            // alert("Record Not Found");
            swal({
                title: "Record Not Found",
                icon: "error",
                button: "OK",
                timer: 2000
            })
            rowdoubleclick();
            Rowclick();
            UpDownArrow();
        }
    });
});

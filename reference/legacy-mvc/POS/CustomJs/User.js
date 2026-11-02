$(document).ready(function () {
    $('#UserId').focus();
    AutoGenerateEmployeeCode();
    RowDoubleClick();
    RowClick();
    UpDownArrow();
});
function numeric(evt) {
    var charCode = (evt.which) ? evt.which : evt.keyCode
    if (charCode > 31 && ((charCode >= 48 && charCode <= 57)))
        return true;
    else {
        //alert('Please Enter Numeric values.');
        return false;
    }
}
var selectionMode = false;
var selectedRow = -1;
function UpDownArrow() {
    
    var rows = document.getElementById("UserTable").children.item(0).children;
    document.onkeydown = function (e) {
        if (selectionMode) {

            //Prevent page scrolling on keypress
            e.preventDefault();
            //Clear out old row's color
            for (i = 1; i < rows.length; i++) {
                if (i > 0) {
                    rows[i].style.backgroundColor = "#FFFFFF";
                }
            }
            //Calculate new row
            if (e.keyCode == 38) {
                selectedRow--;
            } else if (e.keyCode == 40) {
                selectedRow++;
            } else if (e.keyCode == 37) { selectionMode = true; }
            else if (e.keyCode == 39) { selectionMode = true; }
            else { selectionMode = false; }
            if (selectedRow >= rows.length) {
                selectedRow = -1;
            } else if (selectedRow < 1) {
                selectedRow = rows.length - 1;
            }
            //Set new row's color
            if (selectedRow > 0) {
                rows[selectedRow].style.backgroundColor = "#F9E79F";
            }
            //rows[selectedRow].scrollIntoView(0, 0);
            rows[selectedRow].scrollIntoView({
                behavior: 'smooth',
                block: 'center'
            });
            if (e.keyCode == 13) {
                var row = document.getElementById("UserTable").children.item(0).children[selectedRow];
                //alert(row.children[1].innerHTML.trim());
                $("#UserId").val(row.children[1].innerHTML.trim());
                $('#UserName').val(row.children[2].innerHTML.trim());
                $('#UserName').focus();
                $('#UserName').select();
                selectedRow = -1;
                //for (i = 1; i < rows.length; i++) {
                //    rows[i].style.backgroundColor = "#FFFFFF";
                //}
                selectionMode = false;
                $('#UserTable tbody tr').not(':first').css('background-color', '#FFFFFF');
                $(this).css('background-color', '#D3D3D3'); // Example highlight color
                var userId = $('#UserId').val();
                GetUserWithRole(userId);
            }
        }
    };
}
function AutoGenerateEmployeeCode() {
    $.ajax({
        type: 'GET',
        dataType: 'JSON',
        url: '/User/AutoGenerateCode',
        success: function (data) {
            if (data != null) {
                // Set new Employee ID
                $('#UserId').val(data);

                // Clear all text/password inputs
                $('#UserName, #FULLNAME, #CivilID, #Password, #XPass, #ZPass, #Item_Cancel, #Invoice_Cancel, #Return_Pass').val('');

                // Reset dropdowns
                $('#UserType').val('Cashier');  // default
                $('#ddnStore')[0].selectedIndex = 0;        // reset store selection

                // Uncheck all role checkboxes
                $('input[name="SelectedRoles"]').prop('checked', false);

                // Focus on first field
                $('#UserName').focus().select();
            }
        },
        error: function () {
            console.error("Error generating Employee Code");
            $('#UserId').val('');
            $('#UserName').val('').focus();
        }
    });
}


function EmployeeBlank() {

    $('#Phone').val('');
    $('#UserName').val('');
    $('#Area').val('');
    $('#Block').val('');
    $('#Street1').val('');
    $('#Street2').val('');
    $('#Building').val('');
    $('#FloorNo').val('');
    $('#FlatNo').val('');
    $('#CustType').val('');
    $('#Email').val('');
    //AutoGenerateCustCode();
    $('#UserName').focus();
}
$('#Save').click(function () {

    var EmpID = $('#UserId').val().trim();
    var UserName = $('#UserName').val().trim();
    var FullName = $('#FULLNAME').val().trim();
    var CivilID = $('#CivilID').val().trim();
    var Password = $('#Password').val().trim();

    if (EmpID === '') {
        swal("Please enter Employee Code", "", "warning");
        $('#UserId').focus();
        return;
    }

    if (UserName === '') {
        swal("Please enter User Name", "", "warning");
        $('#UserName').focus();
        return;
    }

    if (Password === '') {
        swal("Please enter Password", "", "warning");
        $('#Password').focus();
        return;
    }

    var model = {
        Emp_ID: EmpID,
        UserName: UserName,
        FULLNAME: FullName,
        CivilID: CivilID,
        User_type: $('#UserType').val(),
        Location_ID: $('#ddnStore').val(),
        Location_Name: $('#ddnStore option:selected').text(),
        UserPass: Password,
        XPass: $('#XPass').val(),
        ZPass: $('#ZPass').val(),

        Item_Cancel: $('#Item_Cancel').val(),
        Invoice_Cancel: $('#Invoice_Cancel').val(),
        Return_Pass: $('#Return_Pass').val()
    };

    $.ajax({
        url: '/User/Index',  
        type: 'POST',
        data: model,
        success: function (res) {
            
            $("#refresh").html(res);
            var str = $("#Message").val();
            if (str == 'Success') {
                swal({
                    title: "User Saved Succesfull",
                    icon: "success",
                    button: "OK",
                    timer: 2000
                })
            }
            AutoGenerateEmployeeCode();
            RowClick();
            RowDoubleClick();

            // tablenavigation();
            UpDownArrow();
        },
        error: function (err) {
            console.error(err);
            swal("Server error", "", "error");
        }
    });
});

function RowDoubleClick() {
    $("#UserTable tr").not(':first').dblclick(function (e) {
        var row = $(this).closest("tr")[0];
        // alert(row.cells[1].innerHTML)
        if (row.cells.length >= 1) {
            $('#UserId').val(row.cells[1].innerHTML);
            // Reset background color of all rows
            $('#UserTable tbody tr').not(':first').css('background-color', '#FFFFFF');
            // Set background color for the selected row
            $(this).css('background-color', '#D3D3D3'); // Example highlight color
            // txtUserCodeChange();
            var userId = $('#UserId').val();
            GetUserWithRole(userId);
            $('#UserName').focus();
            $('#UserName').select();
            selectionMode = false;
        }
    });
}
function RowClick() {
    $("#UserTable tr").on("click", function () {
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

$('#UserId').on('change', function () {
    var userId = $(this).val();
    GetUserWithRole(userId);
});
function GetUserWithRole(userId) {

    if (!userId) return;

    $.ajax({
        url: '/User/GetUserRolesById',
        type: 'GET',
        data: { userId: userId },
        success: function (res) {
            
            if (!res.success || !res.data) {
                alert(res.message || "User not found");
                return;
            }
            var str = $("#Message").val();
            var data = res.data;
            $('#UserId').val(data.Emp_ID);
            $('#UserName').val(data.UserName);
            $('#FULLNAME').val(data.FULLNAME);
            $('#CivilID').val(data.CivilID);
            $('#UserType').val(data.User_type);
            $('#ddnStore').val(data.Location_ID);
            $('#Password').val(data.UserPass);
            $('#XPass').val(data.XPass);
            $('#ZPass').val(data.ZPass);
            $('#Item_Cancel').val(data.Item_Cancel);
            $('#Invoice_Cancel').val(data.Invoice_Cancel);
            $('#Return_Pass').val(data.Return_Pass);
        },
        error: function (xhr, status, error) {
            console.error("AJAX Error:", error);
        }
    });
}

$(document).on('input', '#txtUserSearch', function () {
    var search = $(this).val();

    $.ajax({
        type: 'GET',
        url: '/User/UserSearch',
        data: { UserSearch: search },
        cache: false, // 👈 IMPORTANT for GET
        success: function (data) {
            $("#refresh").html(data);
            UpDownArrow();
        },
        error: function (xhr) {
            console.error(xhr.responseText);
            swal("Record Not Found", "", "error");
        }
    });
});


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
            $("#UserTable input:checked").each(function () {
                var row = $(this).closest("tr")[0];
                selectedCheckboxes.push(row.cells[1].innerHTML);
            });
            $.ajax({
                url: '/User/Delete',
                type: "POST",
                //dataType: "json",
                data: { deleteUser: selectedCheckboxes },
                success: function (result) {
                    
                    $("#refresh").html(result);
                    var str = $("#Message").val();

                    if (str == "Deleted"  ) {
                        swal({
                            title: 'User Deleted Successfully..!!!',
                            icon: "success",
                            button: "OK",
                            timer: 3000
                        })
                    }
                    if (str == 'SelectUser'  ) {
                        swal({
                            title: ' Select User !!!',
                            icon: "error",
                            button: "OK",
                            timer: 3000
                        })
                    }
                  
                    RowDoubleClick();
                    RowClick();
                    UpDownArrow();
                    return;
                }
            });
        }
    });
})
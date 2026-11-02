
var selectionMode = false;
var selectedRow = -1;
// Get all input elements on the page
const inputs = document.querySelectorAll('input');
function setSelectionMode(value) {
    selectionMode = value;
}
// Add click event listener to each input
inputs.forEach(input => {
    input.addEventListener('click', () => setSelectionMode(false));
});

$('#Itemform table tbody tr').each(function () {
    var row = $(this);

    row.find('input[name*=".Price"], input[name*=".Cost"]').on('keyup', function () {
        validatePriceInput(this);
    });

    row.find('input[name*=".Price"], input[name*=".Cost"]').on('blur', function () {
        validatePriceInput(this);
        if ($(this).val() !== '') {
            $(this).val(parseFloat($(this).val()).toFixed(3));
        }
    });
});
function validatePriceInput(selector) {
    //var value = $(selector).val().trim();
    //if (value === '') return true;
    //if ($(selector).attr('name').includes('.Cost')) return true;
    //if (isNaN(value) || Math.round(parseFloat(value) * 1000) % 5 !== 0) {
    //    $(selector).focus();
    //    $(selector).select();
    //    return false;
    //}
    //return true;
}
function RowClick() {
    $("#ItemTable tr").on("click", function () {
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
function UpDownArrow() {
    var rows = document.getElementById("ItemTable").children.item(0).children;
    document.onkeydown = function (e) {
        if (selectionMode) {
            //Prevent page scrolling on keypress
            e.preventDefault();
            //Clear out old row's color
            for (i = 1; i < rows.length; i++) {
                if (i > 0)
                    rows[i].style.backgroundColor = "#FFFFFF";
            }
            //Calculate new row
            if (e.keyCode == 38) {
                selectedRow--;
            } else if (e.keyCode == 40) {
                selectedRow++;
            }
            //else if (e.keyCode == 37) { selectionMode = true; }
            //else if (e.keyCode == 39) { selectionMode = true; }
            else { selectionMode = false; }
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
                if (selectedRow > 0) {
                    var row = document.getElementById("ItemTable").children.item(0).children[selectedRow];
                    ItemBlank();
                    $("#Item_BarCode").val(row.children[2].innerHTML.trim());
                    txtBarcodeChange();
                    for (i = 1; i < rows.length; i++) {
                        rows[i].style.backgroundColor = "#FFFFFF";
                    }
                    $('#Product_NameEng').focus();
                    selectedRow = -1;
                }
            }
        };
    }
}

let valid = true;
function validateFormPrices() {
    let valid = true;
    let atLeastOneFilled = false;

    // Loop through each packing row
    $('#Itemform table tbody tr').each(function (index, row) {
        const unitID = $(row).find('select').val();
        const salePriceInput = $(row).find('input[name*=".Price"]');
        const costPriceInput = $(row).find('input[name*=".Cost"]');
        const salePrice = salePriceInput.val().trim();
        const costPrice = costPriceInput.val().trim();

        // Only validate rows with a selected UnitID
        if (unitID && parseInt(unitID) > 0) {

            // Sale present but cost empty
            if (salePrice && !costPrice) {
                valid = false;
                swal({
                    title: `Cost Price of Row ${index + 1}`,
                    text: "Cost Price must not be empty.",
                    icon: "warning",
                    button: "OK"
                }).then(() => {
                    costPriceInput.focus();
                });
                return false; // stop iteration
            }

            // Cost present but sale empty
            if (costPrice && !salePrice) {
                valid = false;
                swal({
                    title: `Sale Price of Row ${index + 1}`,
                    text: "Sale Price must not be empty.",
                    icon: "warning",
                    button: "OK"
                }).then(() => {
                    salePriceInput.focus();
                });
                return false; // stop iteration
            }

            if (salePrice || costPrice) {
                atLeastOneFilled = true;
            }
        }
    });

    if (!atLeastOneFilled) {
        valid = false;
        swal({
            title: "Must not be blank",
            text: "At least one size must have Sale or Cost Price filled.",
            icon: "warning",
            button: "OK"
        }).then(() => {
            $('#Itemform table tbody tr:first').find('input[name*=".Price"]').focus();
        });
    }

    return valid;
}
function validatePackingRows() {
    var isValid = true;
    $('#Itemform table tbody tr').each(function () {
        var row = $(this);
        

        var barcode = (row.find('.barcode').val() || '').trim();

        if (barcode !== '') {

            var unit = row.find('select[name*=".UnitID"]').val();
            var packing = (row.find('.packing').val() || '').trim();
            var cost = (row.find('.cost').val() || '').trim();
            var profit = (row.find('.profit').val() || '').trim();
            var price = (row.find('.price').val() || '').trim();

            if (!unit || packing === '' || cost === '' || profit === '' || price === '') {

                isValid = false;

                row.addClass("table-danger");

                row.find('input, select').filter(function () {
                    return $(this).val() === '';
                }).first().focus();

                return false;
            } else {
                row.removeClass("table-danger");
            }
        }
    });

    return isValid;
}

$('#Submit').click(function (e) {

    e.preventDefault();
    var barcode = $("#Item_BarCode").val().trim();
    var productnameeng = $("#Item_Product_NameEng").val().trim();
    var productnamearb = $("#Item_Product_NameArb").val().trim();

    if (barcode === '') { $("#Item_BarCode").focus(); return; }
    if (productnameeng === '') { $("#Item_Product_NameEng").focus(); return; }
    if (productnamearb === '') { $("#Item_Product_NameArb").focus(); return; }
    // YAHA ADD KARO
    var groupId = $("#GroupId").val();
    var subGroupId = $("#SubGroupId").val();

    if (!groupId || groupId === "0") {
        swal({
            title: "Validation Error",
            text: "Please select Group!",
            icon: "error"
        });
        $("#GroupDropdownBtn").focus();
        return;
    }

    //if (!subGroupId || subGroupId === "0") {
    //    swal({
    //        title: "Validation Error",
    //        text: "Please select SubGroup!",
    //        icon: "error"
    //    });
    //    $("#SubGroupDropdownBtn").focus();
    //    return;
    //}

    //if (!subGroupId || subGroupId === "0") {
    //    swal({
    //        title: "Validation Error",
    //        text: "Default SubGroup was not loaded for the selected Group!",
    //        icon: "error"
    //    });

    //    $("#GroupDropdownBtn").focus();
    //    return;
    //}

    if (!subGroupId || subGroupId === "0") {
        swal({
            title: "Validation Error",
            text: isManualSubGroupMode()
                ? "Please select a SubGroup from the selected Group!"
                : "Default SubGroup was not loaded for the selected Group!",
            icon: "error"
        });

        $(isManualSubGroupMode()
            ? "#SubGroupDropdownBtn"
            : "#GroupDropdownBtn").focus();

        return;
    }

    var hasPackingBarcode = $('#Itemform table tbody tr .barcode')
        .filter(function () {
            return ($(this).val() || '').trim() !== '';
        }).length > 0;

    if (!hasPackingBarcode) {
        swal({
            title: "Validation Error",
            text: "Please enter a barcode in at least one packing row.",
            icon: "error"
        }).then(function () {
            $('#Itemform table tbody tr:first .barcode').focus();
        });

        return;
    }


    if (!validatePackingRows()) {
        swal({
            title: "Validation Error",
            text: "Please fill all fields where barcode is entered!",
            icon: "error"
        });
        return;
    }
   

    var obj = new FormData($('#Itemform')[0]);

    //  FILE FIX
    var fileInput = document.getElementById("file1");
    if (fileInput.files.length > 0) {
        obj.append("ItemImageFile", fileInput.files[0]);
    }
    obj
    for (var pair of obj.entries()) {
        console.log(pair[0] + ': ' + pair[1]);
    }
    $.ajax({
        type: "POST",
        url: "/ItemCreation/Index",
        data: obj,
        processData: false,
        contentType: false,
        success: function (response) {


            if (!response) {
                swal("Error", "No response from server", "error");
                return;
            }

            if (response.success === true) {

                swal({
                    title: response.message || "Saved Successfully",
                    icon: "success",
                    timer: 2000
                });
                isEditMode = false;
                $("#IsEditMode").val("false"); // ✅ ADD THIS
                setTimeout(function () {
                    window.location.href = "/ItemCreation/Index";
                }, 2000);

            } else {


                swal({
                    title: "Error",
                    text: response.message || "Something went wrong",
                    icon: "error"
                }).then(function () {
                    $("#Item_Product_NameEng").focus();
                });

            }
        },

        error: function (xhr) {

            // 🔥 DEBUG + USER FRIENDLY
            console.log(xhr.responseText);

            swal({
                title: "Server Error",
                text: "Please try again!",
                icon: "error"
            });
        }
    });
});
function ShowImagePreview(imageUploader, imagePreviewLiscence) {

    if (imageUploader.files && imageUploader.files[0]) {
        var reader = new FileReader();
        reader.onload = function (e) {
            $(imagePreviewLiscence).attr('src', e.target.result);
        }
        reader.readAsDataURL(imageUploader.files[0]);
    }
}
function ItemBlank() {
    $("#Itemform")[0].reset();
    $('#ItemID').val('');
    $("#Item_Product_NameEng").val('');
    $("#Item_CountryId").val('');
    $("#Item_Product_NameArb").val('');
    $('#ItemID').val('');
    $('#Item_BarCode').prop('readonly', false);

    $('#GroupDropdownBtn').removeClass('disabled').css({
        'pointer-events': 'auto',
        'opacity': '1'
    });

    $('#SubGroupDropdownBtn')
        .prop('disabled', true)
        .attr('aria-disabled', 'true')
        .addClass('disabled')
        .css({
            'pointer-events': 'none',
            'opacity': '0.6'
        });

    //$('#SubGroupDropdownBtn').removeClass('disabled').css({
    //    'pointer-events': 'auto',
    //    'opacity': '1'
    //});
    $('#Item_ddnGroup').prop('selectedIndex', 0);
    $('#Item_SubGroupName').prop('selectedIndex', 0);
    $("#imagePreviewLiscence").attr('src', '/Images/default.png');
    $(".barcode").val('');
    $(".packing").val('');
    $(".cost").val('');
    $(".price").val('');
    $(".profit").val('10');
    $("[id^='PackingList_'][id$='__UnitID']").prop('selectedIndex', 0);
    $(".is-invalid").removeClass("is-invalid");
    //$("#Item_Product_Group").focus();
    $("#GroupId").val('');
    $("#SubGroupId").val('');
    $("#GroupDropdownBtn").text('---Select Group---');
    $("#SubGroupDropdownBtn").text('---Select Sub-Group---');
    $("#GroupDropdownBtn").focus();
}

function setGroupText(groupId) {

    var el = $("#GroupDropdownMenu .dyn-item").filter(function () {
        return $(this).data("value") == groupId;
    });

    if (el.length > 0) {
        $("#GroupDropdownBtn").text(el.text());
        $("#GroupId").val(groupId);
    } else {
        console.warn("Group not found:", groupId);
    }
}

function loadGroupDropdown(term, callback) {

    $.ajax({
        url: '/ItemCreation/SearchGroup',
        type: 'GET',
        data: { term: term },
        success: function (data) {

            var menu = $("#GroupDropdownMenu");
            menu.empty();

            $.each(data, function (i, item) {
                var html = '<div class="dropdown-item dyn-item" data-value="' + item.id + '">'
                    + item.text +
                    '</div>';

                menu.append(html);
            });

            // IMPORTANT: call callback AFTER binding
            if (callback) {
                callback();
            }
        },
        error: function () {
            console.error("Failed to load group dropdown");
        }
    });
}

function txtBarcodeChange() {
    var barcode = $('#Item_BarCode').val().trim();
    // if (!barcode) return;

    $.ajax({
        url: '/ItemCreation/GetItemByBarcode',
        type: 'GET',
        data: { barcode: barcode },
        success: function (response) {
            if (response.success && response.data) {
                var item = response.data.Item || {};
                var packing = response.data.PackingList || [];

                $('#ItemID').val(item.BarCode || '');
                $('#Item_Product_NameEng').val(item.Product_NameEng || '');
                $('#Item_Product_NameArb').val(item.Product_NameArb || '');
                $('#Item_CountryId').val(item.CountryId == null ? '' : String(item.CountryId));

                // GROUP SET
                isEditMode = true;
                $("#IsEditMode").val("true");

                // GROUP SET (ID + TEXT)
                $("#GroupId").val(item.Product_Group || '');

                //setTimeout(function () {

                //    var groupText = $("#GroupDropdownMenu .dyn-item[data-value='" + item.Product_Group + "']").text();
                //    $("#GroupDropdownBtn").text(groupText || '--Select Group--');

                //}, 200);
                //setGroupText(item.Product_Group);
                loadGroupDropdown("", function () {

                    setGroupText(item.Product_Group);

                });

                setTimeout(function () {

                    if (subDropdown) {

                        subDropdown.load("", $("#GroupId").val()); // load based on group

                        setTimeout(function () {

                            $("#SubGroupId").val(item.SubGroupCode || '');

                            const subItem = $("#SubGroupDropdownMenu .dyn-item[data-value='" + item.SubGroupCode + "']");

                            if (subItem.length) {
                                $("#SubGroupDropdownBtn").text(subItem.text());
                            } else {
                                $("#SubGroupDropdownBtn").text('--Select SubGroup--');
                            }
                        }, 300);
                    }
                }, 300);
                // Fill packing rows
                for (var i = 0; i < 3; i++) {

                    if (packing[i]) {

                        var cost = parseFloat(packing[i].Cost);
                        var price = parseFloat(packing[i].Price);
                        var packingVal = parseFloat(packing[i].UnitPer); // Packing
                        var profit = parseFloat(packing[i].UnitPer);     // Profit %

                        cost = isNaN(cost) ? 0 : cost;
                        price = isNaN(price) ? 0 : price;
                        packingVal = isNaN(packingVal) ? 0 : packingVal;
                        profit = isNaN(profit) ? 0 : profit;


                        $('#PackingList_' + i + '__BarCode').val(packing[i].Barcode || '');


                        $('#PackingList_' + i + '__UnitID').val(packing[i].UnitID || '');


                        $('#PackingList_' + i + '__Packing').val(packing[i].packing || '');

                        $('#PackingList_' + i + '__Cost').val(cost.toFixed(3));


                        $('#PackingList_' + i + '__UnitPer').val(profit);

                        $('#PackingList_' + i + '__Price').val(price.toFixed(3));

                    } else {

                        $('#PackingList_' + i + '__BarCode').val('');
                        $('#PackingList_' + i + '__UnitID').val('');
                        $('#PackingList_' + i + '__Packing').val('');
                        $('#PackingList_' + i + '__Cost').val('');
                        $('#PackingList_' + i + '__UnitPer').val('');
                        $('#PackingList_' + i + '__Price').val('');
                    }
                }
                // Show item image if available
                if (item.ItemImage && item.ItemImage.length > 0) {
                    try {

                        var uint8Array = new Uint8Array(item.ItemImage);
                        var binaryString = '';
                        for (var j = 0; j < uint8Array.length; j++) {
                            binaryString += String.fromCharCode(uint8Array[j]);
                        }
                        var imageUrl = 'data:image/jpeg;base64,' + btoa(binaryString);
                        $("#imagePreviewLiscence").attr('src', imageUrl);
                    } catch (e) {
                        console.error("Error displaying image:", e);
                        $("#imagePreviewLiscence").attr('src', '');
                    }
                } else {
                    $("#imagePreviewLiscence").attr('src', '');
                }

                //SET FEILDS REAONLY AND DIABLED
                $('#Item_BarCode').prop('readonly', true);

                $('#GroupDropdownBtn').addClass('disabled').css({
                    'pointer-events': 'none',
                    'opacity': '0.6'
                });

                //$('#SubGroupDropdownBtn').addClass('disabled').css({
                //    'pointer-events': 'none',
                //    'opacity': '0.6'
                //});



                if (isManualSubGroupMode()) {
                    $('#SubGroupDropdownBtn')
                        .prop('disabled', false)
                        .attr('aria-disabled', 'false')
                        .removeClass('disabled')
                        .css({
                            'pointer-events': 'auto',
                            'opacity': '1'
                        });
                } else {
                    $('#SubGroupDropdownBtn')
                        .prop('disabled', true)
                        .attr('aria-disabled', 'true')
                        .addClass('disabled')
                        .css({
                            'pointer-events': 'none',
                            'opacity': '0.6'
                        });
                }
            } else {
                // alert(response.message || "Item not found.");
                ItemBlank(); // optional: clear form
            }
        },
        error: function (xhr, status, error) {
            console.error("Error fetching item:", error);
            // alert("Error loading item details.");
        }
    });
}


$('#Item_BarCode').on('change', function (evt) { txtBarcodeChange(); });
function RowDoubleClick() {
    $("#ItemTable tr").not(':first').dblclick(function (e) {
        var row = $(this).closest("tr")[0];
        ItemBlank();
        $('#Item_BarCode').val(row.cells[2].innerHTML);
        txtBarcodeChange();
        var rows = document.getElementById("ItemTable").children.item(0).children;
        for (i = 1; i < rows.length; i++) {
            rows[i].style.backgroundColor = "#FFFFFF";
        }
        $('#Item_Product_NameEng').focus();
    });
}

$('#txItemSearch').on('keyup', function () {
    loadItems(1); // always start from page 1
});
//GLOBAL FUNCTION
function loadItems(page = 1) {

    console.log("Page clicked:", page);

    var itemSearch = $('#txItemSearch').val();

    $.ajax({
        type: 'GET',
        url: '/ItemCreation/ItemSearch',
        data: {
            ItemSearch: itemSearch,
            page: page
        },
        success: function (data) {
            $("#refresh").html(data);

            RowDoubleClick();
            RowClick();
        },
        error: function () {
            alert("Error loading data");
        }
    });
}

$("#Item_Product_Group").change(function () {

    var language = $("#hdnLanguage").val();
    var id = $("#Item_Product_Group").val();
    $.ajax({
        async: true,
        type: 'GET',
        dataType: 'JSON',
        contentType: 'application/json; charset=utf-8',
        data: { id: id },
        url: '/ItemCreation/BindSubGroupCode',
        success: function (response) {
            if (response != null) {

                $('#Item_SubGroupName').empty();
                $('#Item_SubGroupName').append($('<option/>').attr("value", "").text(""));
                $.each(response, function (i, option) {
                    
                    if (language == 'arb') { $('#Item_SubGroupName').append($('<option/>').attr("value", option.SubGroupCode).text(option.SubGroupNamearb)); }
                    else { $('#Item_SubGroupName').append($('<option/>').attr("value", option.SubGroupCode).text(option.SubGroupName)); }
                });
            }
        },
        error: function () {
            //  alert("Record Not Found");
        }
    });
})

$('#Delete').click(function () {

    swal({
        title: 'Are you sure?',
        text: 'Are you sure you want to delete this item ?',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel',
        buttons: true,

    }).then((result) => {
        if (result) {
            var selectedCheckboxes = new Array();
            $("#ItemTable input:checked").each(function () {
                //;
                var row = $(this).closest("tr")[0];
                selectedCheckboxes.push(row.cells[2].innerHTML);
            });
            $.ajax({
                url: '/ItemCreation/Delete',
                type: "POST",
                data: { deleteItemobj: selectedCheckboxes },
                success: function (result) {

                    $("#refresh").html(result);

                    var successMsg = $("#Message").data("value");
                    var errorMsg = $("#ErrorMessage").attr("data-value");

                    if (successMsg == "Deleted") {
                        swal({
                            title: 'Item Deleted Successfully..',
                            icon: "success",
                            button: "OK",
                            timer: 2000
                        });
                    }
                    else if (errorMsg != null && errorMsg != "") {
                        swal({
                            title: errorMsg,
                            icon: "error",
                            button: "OK",
                            timer: 3000
                        });
                    }
                    else {
                        swal({
                            title: 'Please Select Item..!!!',
                            icon: "warning",
                            button: "OK",
                            timer: 2000
                        });
                    }

                    RowDoubleClick();
                    RowClick();
                    UpDownArrow();
                }
            });
        }
    });
})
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
function DecimalAmt(evt, obj) {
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

function initSearchableDropdown(config) {

    const btn = $(config.button);
    const search = $(config.search);
    const menu = $(config.menu);
    const hidden = $(config.hidden);

    menu.on('click', function (e) {
        e.stopPropagation();
    });

    // Open dropdown
    btn.on('click', function () {
        config.load("");
        setTimeout(() => search.focus(), 100);
    });

    // Search typing
    search.on("keyup", function (e) {
        e.stopPropagation();
        config.load($(this).val());
    });

    // Prevent closing on search click
    search.on("click", function (e) {
        e.stopPropagation();
    });

    // Arrow down from search
    search.on("keydown", function (e) {
        if (e.key === "ArrowDown") {
            e.preventDefault();
            const first = menu.find(".dyn-item:not(.text-muted):first");
            if (first.length) first.focus();
        }
    });

    // Select function
    function selectItem(el) {
        const text = $(el).text();
        const val = $(el).data("value");

        btn.text(text);
        hidden.val(val);

        if (config.onSelect) config.onSelect(val, text);

        btn.dropdown('hide');

        // Focus back
        setTimeout(() => btn.focus(), 100);
    }

    // Render items
    config.render = function (data) {

        menu.find(".dyn-item").remove();

        if (!data || data.length === 0) {
            menu.append('<span class="dropdown-item dyn-item text-muted">No Data Found</span>');
            return;
        }

        $.each(data, function (i, item) {

            const a = $('<a class="dropdown-item dyn-item" href="javascript:void(0);" tabindex="0"></a>')
                .text(item.text)
                .attr('data-value', item.id)
                .on('click', function () {
                    selectItem(this);
                })
                .on('keydown', function (e) {

                    if (e.key === "Enter") {
                        e.preventDefault();
                        selectItem(this);
                    }

                    if (e.key === "ArrowDown") {
                        e.preventDefault();
                        $(this).nextAll(".dyn-item:not(.text-muted):first").focus();
                    }

                    if (e.key === "ArrowUp") {
                        e.preventDefault();
                        $(this).prevAll(".dyn-item:not(.text-muted):first").focus();
                    }
                });

            menu.append(a);
        });
    };
    return config;
}


function isManualSubGroupMode() {
    return String(
        $('#Itemform').attr('data-subgroup-auto') || 'Y'
    ).toUpperCase() === 'N';
}

function loadManualSubGroups(groupCode) {
    $("#SubGroupId").val("");
    $("#Item_BarCode").val("");
    $("#SubGroupDropdownMenu .dyn-item").remove();

    var button = $("#SubGroupDropdownBtn");

    if (!groupCode || groupCode === "0") {
        button.text("---Select Group First---")
            .prop('disabled', true);
        return;
    }

    button.text("---Select Sub-Group---")
        .prop('disabled', false)
        .attr('aria-disabled', 'false')
        .removeClass('disabled')
        .css({
            'pointer-events': 'auto',
            'opacity': '1'
        });

    if (subDropdown) {
        subDropdown.load("", groupCode);
    }
}

function loadDefaultSubGroup(groupCode) {

    // Purana SubGroup aur Item Code clear.
    $("#SubGroupId").val("");
    $("#Item_BarCode").val("");

    // SubGroup button user ke liye readonly/disabled rahega.
    $("#SubGroupDropdownBtn")
        .text("---Loading Sub-Group---")
        .prop('disabled', true)
        .attr('aria-disabled', 'true')
        .addClass('disabled')
        .css({
            'pointer-events': 'none',
            'opacity': '0.6'
        });

    if (!groupCode || groupCode === "0") {
        $("#SubGroupDropdownBtn").text("---Select Group First---");
        return;
    }

    var token = $('#Itemform input[name="__RequestVerificationToken"]').val();

    $.ajax({
        type: "POST",
        url: "/ItemCreation/GetDefaultSubGroup",

        data: {
            groupCode: groupCode,
            __RequestVerificationToken: token
        },

        success: function (response) {

            if (!response || response.success !== true) {

                $("#SubGroupId").val("");
                $("#SubGroupDropdownBtn")
                    .text("---Default Sub-Group Not Found---");

                swal({
                    title: "SubGroup Error",
                    text: response && response.message
                        ? response.message
                        : "Default SubGroup could not be loaded.",
                    icon: "error"
                });

                return;
            }

            // Actual SubGroupCode hidden field mein jayega.
            $("#SubGroupId").val(response.id);

            // SubGroup name screen par show hoga.
            $("#SubGroupDropdownBtn")
                .text(response.text || "Default Sub-Group");

            // Group + SubGroup milne ke baad Item Code generate.
            generateItemCode();

            window.setTimeout(function () {
                $("#Item_Product_NameEng").focus();
            }, 100);
        },

        error: function (xhr) {

            $("#SubGroupId").val("");

            $("#SubGroupDropdownBtn")
                .text("---Default Sub-Group Not Found---");

            swal({
                title: "SubGroup Error",
                text: xhr.responseJSON && xhr.responseJSON.message
                    ? xhr.responseJSON.message
                    : "Default SubGroup could not be loaded.",
                icon: "error"
            });
        }
    });
}

function generateItemCode() {

    var groupCode = $("#GroupId").val();
    var subGroupCode = $("#SubGroupId").val();

    if (!groupCode || !subGroupCode) return;

    $.get('/ItemCreation/GenerateItemCode',
        { groupCode: groupCode, subGroupCode: subGroupCode },
        function (res) {
            if (res.success) {
                $("#Item_BarCode").val(res.code);
            }
        });
}

let subDropdown;

$(document).ready(function () {

    subDropdown = initSearchableDropdown({
        button: "#SubGroupDropdownBtn",
        search: "#SubGroupSearch",
        menu: "#SubGroupDropdownMenu",
        hidden: "#SubGroupId",

        load: function (term, groupCodeParam) {

            var groupCode = groupCodeParam || $("#GroupId").val();
            var menu = $("#SubGroupDropdownMenu");

            if (!groupCode || groupCode == "0") {
                menu.find(".dyn-item").remove();
                menu.append('<span class="dropdown-item dyn-item text-muted">Select Group First</span>');
                return;
            }

            $.getJSON('/ItemCreation/SearchSubGroup',
                { term: term, groupCode: groupCode },
                function (data) {
                    subDropdown.render(data);
                });
        },

        onSelect: function () {
            if ($("#IsEditMode").val() !== "true") {
                generateItemCode();
            }
        }
    });
});

let groupDropdown;

$(document).ready(function () {

    groupDropdown = initSearchableDropdown({
        button: "#GroupDropdownBtn",
        search: "#GroupSearch",
        menu: "#GroupDropdownMenu",
        hidden: "#GroupId",

        load: function (term) {

            $.getJSON('/ItemCreation/SearchGroup',
                { term: term },
                function (data) {
                    groupDropdown.render(data);
                });
        },

        //onSelect: function (val) {

        //    $("#SubGroupDropdownBtn").text("---Select Sub-Group---");
        //    $("#SubGroupId").val("");
        //    $("#Item_BarCode").val("");

        //    $("#SubGroupDropdownMenu").find(".dyn-item").remove();

        //    if (subDropdown) {
        //        subDropdown.load("", val); // PASS groupCode directly
        //    }

        //    generateItemCode();
        //}


        //onSelect: function (val) {

        //    $("#SubGroupDropdownMenu")
        //        .find(".dyn-item")
        //        .remove();

        //    loadDefaultSubGroup(val);
        //}

        onSelect: function (val) {
            $("#SubGroupDropdownMenu")
                .find(".dyn-item")
                .remove();

            if (isManualSubGroupMode()) {
                loadManualSubGroups(val);
            } else {
                loadDefaultSubGroup(val);
            }
        }
    });
});

function refreshUOMDropdowns() {

    var selectedValues = [];

    $('select[name*=".UnitID"]').each(function () {
        var val = $(this).val();
        if (val) selectedValues.push(val);
    });

    $('select[name*=".UnitID"]').each(function () {

        var current = $(this);
        var currentVal = current.val();

        current.find('option').each(function () {

            var opt = $(this);
            var val = opt.val();

            if (!val) return;

            if (selectedValues.includes(val) && val !== currentVal) {
                opt.prop('disabled', true);
            } else {
                opt.prop('disabled', false);
            }
        });
    });
}

// trigger on change
$(document).on('change', 'select[name*=".UnitID"]', function () {
    refreshUOMDropdowns();
});

$(window).on('load', function () {

    $("#GroupDropdownBtn").focus();
});
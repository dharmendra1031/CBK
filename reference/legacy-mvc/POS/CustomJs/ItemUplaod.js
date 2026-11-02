
function ItemUploading() {
    $("#loader").attr('style', ' display:Block;')
    var fileUpload = $("#file").get(0);
    var files = fileUpload.files;

    // Create FormData object  
    var formData = new FormData();

    // Looping over all files and add it to FormData object  
    for (var i = 0; i < files.length; i++) {
        formData.append(files[i].name, files[i]);
    }

    $.ajax({
        url: "/SupplierItem/UploadExcel",
        type: "POST",
        enctype: "multipart/form-data",
        data: formData,
        success: function (data) {
            $("#POLiStResult").html(data);
            $("#loader").attr('style', ' display:none;')
        },
        // cache: false,
        contentType: false,
        processData: false,
        error: function () {
            alert("Error");
        }
    });

}
function Checking() {
    var language = $("#hdnLanguage").val();

    //$("#ddnuom  option").each(function () {
    //    alert($(this).val());
    //});
    var status = true;
    var table = document.getElementById("ProductTable"), rIndex, cIndex;
    // table rows
    for (var i = 1; i < table.rows.length; i++) {
        var itemcode = table.rows[i].cells[0].innerHTML.trim();
        var barcode = table.rows[i].cells[14].innerHTML.trim();

        for (var j = i + 1; j < table.rows.length - i; j++) {
            //alert(table.rows.length-i);
            var colbarcode = table.rows[j].cells[14].innerHTML.trim();
            if (barcode == colbarcode) {
                status = false;
                // $("#ProductTable tr:eq('" + i + "')").attr('style', 'background-color:#F1948A; color:white;')
                // $("#ProductTable tr:eq('" + j + "')").attr('style', 'background-color:#F1948A; color:white;')
                $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 14 + "')").attr('style', 'background-color:#F1948A; color:white;')
                $("#ProductTable tr:eq('" + j + "')").children("td:eq('" + 14 + "')").attr('style', 'background-color:#F1948A; color:white;')
            }
        }
        if ((barcode == null) || (barcode == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 14 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        //supplier checking 
        var subStr = itemcode.substring(0, 4);
        var suppcode = $('#sessionvalue').attr("value");
        if (subStr != suppcode) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 0 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 2 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        //packing checking 
        var packing = table.rows[i].cells[5].innerHTML.trim();
        if ((packing == null) || (packing == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 5 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        //UOM Checking
        var Mainunit = table.rows[i].cells[4].innerHTML.trim();
        var altertunit = table.rows[i].cells[6].innerHTML.trim();
        if ((Mainunit == '') || (altertunit == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 4 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 6 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        if ((Mainunit != '') || (altertunit != '')) {
            $("#ddnuom option").each(function () {
                var uom = $(this).val();
                var text = $(this).text();

                if ((Mainunit == uom) || (Mainunit == text)) {
                    //  $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 4 + "')").attr('style', 'background-color:white; color:black;')
                    return false
                } else {
                    status = false;
                    $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 4 + "')").attr('style', 'background-color:#F1948A; color:white;')
                }
                if ((altertunit == uom) || (altertunit == text)) {
                    $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 6 + "')").attr('style', 'background-color:white; color:black;')
                    return false
                } else {
                    status = false;
                    $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 6 + "')").attr('style', 'background-color:#F1948A; color:white;')
                }
            });
        }
        //unitcost checking 

        var untitcost = table.rows[i].cells[7].innerHTML.trim();
        var pcscost = table.rows[i].cells[8].innerHTML.trim();
        var profit = table.rows[i].cells[9].innerHTML.trim();
        var untitsale = table.rows[i].cells[10].innerHTML.trim();
        var pcssale = table.rows[i].cells[11].innerHTML.trim();

        if ((untitcost == null) || (untitcost == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 7 + "')").attr('style', 'background-color:#F1948A; color:white;')
        } if ((pcscost == null) || (pcscost == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 8 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        if ((profit == null) || (profit == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 9 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        if ((untitsale == null) || (untitsale == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 10 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        if ((pcssale == null) || (pcssale == '')) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 11 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }

        if (Number.isNaN(pcssale) == true) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 11 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
        if ((Number.isInteger(untitcost) || (Number.isInteger(pcscost) || (Number.isInteger((profit) || (Number.isInteger(untitcost) || (Number.isInteger(untitsale)))))))) {
            status = false;
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 7 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 8 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 9 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 10 + "')").attr('style', 'background-color:#F1948A; color:white;')
            $("#ProductTable tr:eq('" + i + "')").children("td:eq('" + 11 + "')").attr('style', 'background-color:#F1948A; color:white;')
        }
    }
    if (status == false) { alert("Uploaded excel file data is Invalid..!!!"); }
    if (status == true) {
        $("#loader").attr('style', ' display:Block;')
        $.ajax({
            type: "POST",
            url: "/SupplierItem/ItemSave",
            data: { id: 1 },
            success: function (response) {
                if (language == "en") {
                    alert("Item Save  Successfully !!!!!!");
                } else {
                    alert(" !!!!!! تم حفط الصنف بنجاح");
                }
               // $("#POLiStResult").html(response);
                $("#loader").attr('style', ' display:none;')
                
                 window.location.href = "/SupplierItem/UploadExcel";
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
//for (int j = 0; j < dt21.Rows.Count; j++)
//{
//     int rowCount = Convert.ToInt32(dt21.Rows[j]["no"].ToString());
//    if (rowCount > 1) {
//                                    string BarCode = dt21.Rows[j]["BarcodePCS"].ToString();
//        for (int i = 0; i < GridViewItemFileUpload.Rows.Count; i++)
//        {
//            if ((GridViewItemFileUpload.Rows[i].FindControl("txtbarcodepcs") as TextBox).Text == BarCode) {
//                duplicateBarcode += 1;
//                (GridViewItemFileUpload.Rows[i]).BackColor = Color.Khaki;
//                (GridViewItemFileUpload.Rows[i]).ForeColor = Color.White;
//            }
//            //else
//            //{
//            //    (GridViewItemFileUpload.Rows[i].FindControl("txtitemcode") as TextBox).BackColor = Color.White;
//            //    (GridViewItemFileUpload.Rows[i].FindControl("txtitemcode") as TextBox).ForeColor = Color.Black;
//            //}
//        }
//    }
//}
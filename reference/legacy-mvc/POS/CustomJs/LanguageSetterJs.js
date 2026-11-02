$(function () {

    var language = $("#hdnLanguage").val();

    if (!language) {
        language = "en";
        $("#hdnLanguage").val("en");
    }

   // updateToggleText(language);

    $("#btnLangToggle").click(function () {

        var currentLang = $("#hdnLanguage").val();

        var newLang = currentLang === "en" ? "arb" : "en";

        // ✅ update hidden field
        $("#hdnLanguage").val(newLang);

        SetSessionValue(newLang);
    });

});

function updateToggleText(lang) {
    if (lang === "en") {
        $("#btnLangToggle").text("EN");
    } else {
        $("#btnLangToggle").text("عربي");
    }
}

function SetSessionValue(value) {
    // alert("click")
    $.ajax({
        type: "POST",
        url: "/Home/setSession",
        data: '{sessionvalue: "' + value + '" }',
        contentType: "application/json; charset=utf-8",
        dataType: "html",
        success: function (data) {
            window.location.reload();
        },
        failure: function (data) {
            console.log("failed!!");
        },
        error: function (data) {
            console.log("error");
        }
    });
}

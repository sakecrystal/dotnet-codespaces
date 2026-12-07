// Connects the server-side [MaxWords] attribute (rendered as data-val-maxwords-max) to the maxWords rule
// of jQuery Validation's additional-methods.js. Load it after _ValidationScriptsPartial and additional-methods.js.
(() => {
    "use strict";

    $.validator.unobtrusive.adapters.addSingleVal("maxwords", "max", "maxWords");

    // Forms were already parsed when jquery.validate.unobtrusive loaded; parse them again so the new rule applies.
    $("form").each((_, form) => {
        $(form).removeData("validator").removeData("unobtrusiveValidation");
        $.validator.unobtrusive.parse(form);
    });
})();

// Browser-side versions of the custom server rules [PastDate] and [IsAfter].
(function ($) {
    if (!$ || !$.validator || !$.validator.unobtrusive) return;

    var methods = $.validator;
    var adapters = $.validator.unobtrusive.adapters;

    // ---- PastDate: today or earlier, and not older than "maxyears" years -------------------------
    adapters.add('pastdate', ['maxyears'], function (options) {
        options.rules['pastdate'] = options.params.maxyears;
        options.messages['pastdate'] = options.message;
    });

    methods.addMethod('pastdate', function (value, element, maxYears) {
        if (!value) return true;
        var m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);   // <input type="date"> always gives yyyy-MM-dd
        if (!m) return true;

        var date = new Date(+m[1], +m[2] - 1, +m[3]);
        var today = new Date();
        today.setHours(0, 0, 0, 0);
        if (date > today) return false;

        var oldest = new Date(today);
        oldest.setFullYear(oldest.getFullYear() - parseInt(maxYears, 10));
        return date >= oldest;
    });

    // ---- IsAfter: later than another field of the same form --------------------------------------
    adapters.add('isafter', ['other'], function (options) {
        var name = options.element.name;
        var prefix = name.substr(0, name.lastIndexOf('.') + 1);
        var other = $(options.form).find(':input[name="' + prefix + options.params.other + '"]')[0];

        options.rules['isafter'] = other;
        options.messages['isafter'] = options.message;

        // Re-check this field when the other one changes.
        $(other).on('change input', function () { $(options.element).valid(); });
    });

    // yyyy-MM-dd and HH:mm values compare correctly as plain strings.
    methods.addMethod('isafter', function (value, element, other) {
        var otherValue = $(other).val();
        if (!value || !otherValue) return true;
        return value > otherValue;
    });
})(window.jQuery);

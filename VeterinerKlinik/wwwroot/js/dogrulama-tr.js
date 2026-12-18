$.validator.methods.number = function (value, element) {
    return this.optional(element) || /^-?\d+(,\d+)?$/.test(value);
};

$.validator.methods.range = function (value, element, param) {
    var sayi = parseFloat(value.replace(",", "."));
    return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
};

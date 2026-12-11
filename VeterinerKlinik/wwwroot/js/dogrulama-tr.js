// jQuery Validation, ondalık sayılarda yalnızca noktayı (150.50) tanır.
// Sunucu Türkçe çalıştığı için virgül (150,50) bekliyor. Bu iki kural tarayıcı tarafını
// da virgüle uyduruyor; böylece istemci ve sunucu aynı biçimi kabul ediyor.

// "Sayı mı?" kontrolü: 150 veya 150,50 geçerli; 150.50 geçersiz (sunucu bunu 15050 sanardı).
$.validator.methods.number = function (value, element) {
    return this.optional(element) || /^-?\d+(,\d+)?$/.test(value);
};

// [Range] kontrolü: virgüllü değeri sayıya çevirip aralıkta mı diye bakar.
$.validator.methods.range = function (value, element, param) {
    var sayi = parseFloat(value.replace(",", "."));
    return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
};

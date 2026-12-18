$(function () {
    var $hizmet = $("#HizmetId");
    var $veteriner = $("#VeterinerId");
    var $bilgi = $("#musaitlikBilgisi");
    var $gun = $("#gunSecimi");
    var $saatler = $("#uygunSaatler");
    var $zaman = $("#BaslangicZamani");

    function hekimleriSuz() {
        var hizmetId = $hizmet.val();
        $veteriner.find("option[data-hizmetler]").each(function () {
            var verdigiHizmetler = String($(this).data("hizmetler")).split(",");
            var uygun = !hizmetId || verdigiHizmetler.indexOf(hizmetId) >= 0;
            $(this).prop("hidden", !uygun).prop("disabled", !uygun);
        });
        if ($veteriner.find("option:selected").prop("disabled")) {
            $veteriner.val("");
        }
        musaitligiGoster();
    }

    function musaitligiGoster() {
        var musaitlik = $veteriner.find("option:selected").data("musaitlik");
        $bilgi.text(musaitlik ? "Çalışma saatleri: " + musaitlik : "");
    }

    function bosSaatleriGetir() {
        var hizmetId = $hizmet.val();
        var tarih = $gun.val();
        $saatler.empty();
        if (!hizmetId || !tarih) {
            return;
        }

        $saatler.text("Yükleniyor...");
        $.getJSON("/api/randevular/uygun-saatler", { hizmetId: hizmetId, tarih: tarih })
            .done(function (sonuc) {
                $saatler.empty();
                if (sonuc.hekimler.length === 0) {
                    $saatler.append($("<div class='text-danger'>").text(
                        sonuc.gun + " günü bu hizmet için boş saat yok. Başka bir gün deneyin."));
                    return;
                }
                $.each(sonuc.hekimler, function (_, hekim) {
                    var $satir = $("<div class='mb-2'>").append($("<strong>").text(hekim.adSoyad + ": "));
                    $.each(hekim.bosSaatler, function (_, saat) {
                        $("<button type='button' class='btn btn-sm btn-outline-success me-1 mb-1'>")
                            .text(saat)
                            .on("click", function () {
                                $veteriner.val(hekim.veterinerId).trigger("change");
                                $zaman.val(tarih + "T" + saat).trigger("change");
                                $saatler.find("button").removeClass("active");
                                $(this).addClass("active");
                            })
                            .appendTo($satir);
                    });
                    $saatler.append($satir);
                });
            })
            .fail(function () {
                $saatler.empty().append($("<div class='text-danger'>").text("Boş saatler alınamadı."));
            });
    }

    $hizmet.on("change", function () { hekimleriSuz(); bosSaatleriGetir(); });
    $veteriner.on("change", musaitligiGoster);
    $gun.on("change", bosSaatleriGetir);

    if ($zaman.val()) {
        $gun.val($zaman.val().substring(0, 10));
    }
    hekimleriSuz();
    bosSaatleriGetir();
});

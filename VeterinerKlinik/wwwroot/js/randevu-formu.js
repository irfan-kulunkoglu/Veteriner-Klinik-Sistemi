// Randevu formu yardımcısı (jQuery):
//  1) Hizmet seçilince, yalnızca o hizmeti verebilen hekimler listede kalır.
//  2) Hekim seçilince, altında hekimin müsaitlik saatleri gösterilir.
//  3) Hizmet ve gün seçilince REST API'den boş saatler alınır ve düğme olarak gösterilir;
//     düğmeye tıklanınca hekim ve tarih/saat alanları doldurulur.
// Bunlar yalnızca kullanıcıya kolaylıktır; asıl kontrol sunucuda (RandevuServisi) yapılır.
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
        // Seçili hekim artık uygun değilse seçimi temizle
        if ($veteriner.find("option:selected").prop("disabled")) {
            $veteriner.val("");
        }
        musaitligiGoster();
    }

    function musaitligiGoster() {
        var musaitlik = $veteriner.find("option:selected").data("musaitlik");
        $bilgi.text(musaitlik ? "Çalışma saatleri: " + musaitlik : "");
    }

    // REST API çağrısı: GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21
    function bosSaatleriGetir() {
        var hizmetId = $hizmet.val();
        var tarih = $gun.val();          // "yyyy-MM-dd"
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

    // Sayfa açılırken (ör. hatalı form geri döndüğünde veya düzenlemede) seçili günü doldur.
    if ($zaman.val()) {
        $gun.val($zaman.val().substring(0, 10));
    }
    hekimleriSuz();
    bosSaatleriGetir();
});

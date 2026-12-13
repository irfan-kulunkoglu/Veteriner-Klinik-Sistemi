// Randevu formu yardımcısı (jQuery):
//  1) Hizmet seçilince, yalnızca o hizmeti verebilen hekimler listede kalır.
//  2) Hekim seçilince, altında hekimin müsaitlik saatleri gösterilir.
// Bu yalnızca kullanıcıya kolaylıktır; asıl kontrol sunucuda (RandevuServisi) yapılır.
$(function () {
    var $hizmet = $("#HizmetId");
    var $veteriner = $("#VeterinerId");
    var $bilgi = $("#musaitlikBilgisi");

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

    $hizmet.on("change", hekimleriSuz);
    $veteriner.on("change", musaitligiGoster);
    hekimleriSuz();   // sayfa açılırken (ör. hatalı form geri döndüğünde) de uygula
});

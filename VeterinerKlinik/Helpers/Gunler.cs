using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Helpers
{
    // C#'taki DayOfWeek enum'u İngilizcedir (Monday...) ve haftayı Pazar'dan başlatır.
    // Bu sınıf gün adlarını Türkçe verir ve listeleri Pazartesi'den başlatır.
    public static class Gunler
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        // Pazartesi'den Pazar'a sıralı günler.
        public static readonly DayOfWeek[] Sirali =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        ];

        // DayOfWeek.Monday -> "Pazartesi"
        public static string Ad(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

        // Listelerde sıralama için: Pazartesi = 0, ..., Pazar = 6
        public static int SiraNo(DayOfWeek gun) => Array.IndexOf(Sirali, gun);

        // Formlardaki gün seçim kutusu (<select>) için seçenekler.
        // Value = "Monday" (model bağlama enum adını tanır), Text = "Pazartesi" (kullanıcının gördüğü).
        public static SelectList SecimListesi() =>
            new(Sirali.Select(g => new { Deger = g.ToString(), Metin = Ad(g) }), "Deger", "Metin");
    }
}

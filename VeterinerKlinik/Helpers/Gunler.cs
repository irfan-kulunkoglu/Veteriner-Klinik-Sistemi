using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Helpers
{
    public static class Gunler
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        public static readonly DayOfWeek[] Sirali =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        ];

        public static string Ad(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

        public static int SiraNo(DayOfWeek gun) => Array.IndexOf(Sirali, gun);

        public static SelectList SecimListesi() =>
            new(Sirali.Select(g => new { Deger = g.ToString(), Metin = Ad(g) }), "Deger", "Metin");
    }
}

namespace VeterinerKlinik.Data
{
    // Rol adları tek yerde sabit olarak tutulur.
    // [Authorize(Roles = Roller.Admin)] gibi kullanılır; böylece "Admin" yazarken yapılacak
    // bir yazım hatası derleme sırasında yakalanır.
    public static class Roller
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";
    }
}

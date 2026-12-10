using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Controllers
{
    // Admin paneli. [Authorize] controller'ın üstünde olduğu için içindeki TÜM action'lara uygulanır.
    // - Giriş yapmamış biri gelirse giriş sayfasına yönlendirilir.
    // - Giriş yapmış ama Admin olmayan biri gelirse "Erişim engellendi" sayfasına yönlendirilir.
    [Authorize(Roles = Roller.Admin)]
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}

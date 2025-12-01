using Microsoft.AspNetCore.Mvc;
using SDGP.Filters;

namespace SDGP.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Si ya está autenticado, redirigir al dashboard correspondiente
            var userRol = HttpContext.Session.GetString("UserRol");
            if (!string.IsNullOrEmpty(userRol))
            {
                return RedirectToAction("Dashboard", userRol);
            }

            return RedirectToAction("Login", "Account");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AuthenticatedOnly]
        public IActionResult About()
        {
            return View();
        }
    }
}
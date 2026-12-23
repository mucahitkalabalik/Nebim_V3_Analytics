using Microsoft.AspNetCore.Mvc;

namespace NebimAnalytics.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return Problem("Beklenmeyen bir sunucu hatası oluştu.");
    }
}

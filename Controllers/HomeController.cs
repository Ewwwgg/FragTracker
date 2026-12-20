using Microsoft.AspNetCore.Mvc;

namespace FragTracker.Controllers;

public sealed class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Players");
    public IActionResult Error() => StatusCode(500, "Сталася помилка. Спробуйте пізніше.");
}

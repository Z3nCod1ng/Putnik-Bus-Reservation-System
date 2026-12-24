using Microsoft.AspNetCore.Mvc;

namespace AutobuskeKarte.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult AccessDenied()
    {
        return View();
    }
}

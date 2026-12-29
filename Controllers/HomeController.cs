using Microsoft.AspNetCore.Mvc;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}

using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class SetupGuideController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}

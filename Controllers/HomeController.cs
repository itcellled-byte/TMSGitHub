using Microsoft.AspNetCore.Mvc;

namespace TMS.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => RedirectToAction("Index", "Dashboard");

        [Route("/Home/Error")]
        public IActionResult Error() => View();
    }
}

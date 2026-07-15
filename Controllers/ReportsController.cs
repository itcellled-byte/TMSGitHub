using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        // Status: Under Process. No report development required at this stage per spec.
        public IActionResult Index() => View();
    }
}

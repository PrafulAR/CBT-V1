using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBT.Web.Controllers.Admin;

[Authorize(Policy = "AdminOnly")]
[Route("admin")]
public sealed class DashboardController : Controller
{
    [HttpGet("")]
    [HttpGet("dashboard")]
    public IActionResult Index() => View("~/Views/Admin/Dashboard/Index.cshtml");
}


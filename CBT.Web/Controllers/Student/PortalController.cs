using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBT.Web.Controllers.Student;

[Authorize(Policy = "StudentOnly")]
[Route("student")]
public sealed class PortalController : Controller
{
    [HttpGet("portal")]
    public IActionResult Index() => View("~/Views/Student/Portal/Index.cshtml");
}


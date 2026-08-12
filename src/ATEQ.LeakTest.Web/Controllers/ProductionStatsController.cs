using ATEQ.LeakTest.Web.Data;
using ATEQ.LeakTest.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATEQ.LeakTest.Web.Controllers;

[ApiController]
[Route("api/production-stats")]
public class ProductionStatsController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] DatabaseService db)
        => Ok(new { success = true, stats = await db.GetProductionStatsAsync() });

    [HttpPost("clear-ng")]
    public async Task<IActionResult> ClearNg(
        [FromServices] DatabaseService db,
        [FromServices] AuthService auth)
    {
        if (!auth.TryGetSession(Request, out _))
            return Unauthorized(new { success = false, message = "Operator login required" });
        return Ok(new { success = true, message = "NG statistics cleared", stats = await db.ClearProductionNgAsync() });
    }

    [HttpPost("clear-ok")]
    public async Task<IActionResult> ClearOk(
        [FromServices] DatabaseService db,
        [FromServices] AuthService auth)
    {
        if (!auth.TryGetSession(Request, out _))
            return Unauthorized(new { success = false, message = "Operator login required" });
        return Ok(new { success = true, message = "OK statistics cleared", stats = await db.ClearProductionOkAsync() });
    }

    [HttpPost("clear-all")]
    public async Task<IActionResult> ClearAll(
        [FromServices] DatabaseService db,
        [FromServices] AuthService auth)
    {
        if (!auth.TryGetSession(Request, out _))
            return Unauthorized(new { success = false, message = "Operator login required" });
        return Ok(new { success = true, message = "Production statistics cleared", stats = await db.ClearProductionAllAsync() });
    }
}

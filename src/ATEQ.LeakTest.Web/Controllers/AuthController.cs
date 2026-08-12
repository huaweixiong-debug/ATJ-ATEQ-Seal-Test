using ATEQ.LeakTest.Web.Data;
using ATEQ.LeakTest.Web.Models.Dto;
using ATEQ.LeakTest.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATEQ.LeakTest.Web.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    [HttpGet("operators")]
    public async Task<IActionResult> ListLoginOperators([FromServices] DatabaseService db)
    {
        var operators = await db.ListOperatorsAsync();
        return Ok(new
        {
            success = true,
            operators = operators
                .Where(item => item.IsActive)
                .Select(item => new
                {
                    id = item.Id,
                    name = item.Name,
                    hasPassword = !string.IsNullOrWhiteSpace(item.PasswordHash)
                })
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromServices] DatabaseService db,
        [FromServices] AuthService auth)
    {
        var setupRequired = !await db.HasAnyOperatorPasswordAsync();
        if (!auth.TryGetSession(Request, out var session))
            return Ok(new { success = true, authenticated = false, setupRequired });

        return Ok(new
        {
            success = true,
            authenticated = true,
            setupRequired = false,
            operatorId = session.OperatorId,
            operatorName = session.OperatorName,
            expiresAt = session.ExpiresAt
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest body,
        [FromServices] DatabaseService db,
        [FromServices] PasswordService passwords,
        [FromServices] AuthService auth)
    {
        var operatorRecord = !string.IsNullOrWhiteSpace(body.OperatorId)
            ? await db.GetOperatorByIdAsync(body.OperatorId)
            : await db.GetOperatorByNameAsync(body.OperatorName);

        if (operatorRecord == null || !operatorRecord.IsActive || !passwords.Verify(body.Password, operatorRecord.PasswordHash))
            return Unauthorized(new { success = false, message = "Invalid operator or password", setupRequired = !await db.HasAnyOperatorPasswordAsync() });

        var session = auth.CreateSession(operatorRecord.Id, operatorRecord.Name);
        auth.SetCookie(Response, session);
        return Ok(new
        {
            success = true,
            authenticated = true,
            operatorId = session.OperatorId,
            operatorName = session.OperatorName,
            expiresAt = session.ExpiresAt
        });
    }

    [HttpPost("bootstrap")]
    public async Task<IActionResult> Bootstrap(
        [FromBody] LoginRequest body,
        [FromServices] DatabaseService db,
        [FromServices] PasswordService passwords,
        [FromServices] AuthService auth)
    {
        if (await db.HasAnyOperatorPasswordAsync())
            return Conflict(new { success = false, message = "Password setup is already complete" });
        if (string.IsNullOrWhiteSpace(body.Password) || body.Password.Trim().Length < 4)
            return BadRequest(new { success = false, message = "Password must be at least 4 characters" });

        var operatorRecord = !string.IsNullOrWhiteSpace(body.OperatorId)
            ? await db.GetOperatorByIdAsync(body.OperatorId)
            : await db.GetOperatorByNameAsync(body.OperatorName);
        if (operatorRecord == null || !operatorRecord.IsActive)
            return BadRequest(new { success = false, message = "Active operator not found" });

        await db.SetOperatorPasswordHashAsync(operatorRecord.Id, passwords.HashPassword(body.Password.Trim()));
        var session = auth.CreateSession(operatorRecord.Id, operatorRecord.Name);
        auth.SetCookie(Response, session);
        return Ok(new
        {
            success = true,
            authenticated = true,
            operatorId = session.OperatorId,
            operatorName = session.OperatorName,
            expiresAt = session.ExpiresAt
        });
    }

    [HttpPost("logout")]
    public IActionResult Logout([FromServices] AuthService auth)
    {
        auth.SignOut(Request, Response);
        return Ok(new { success = true, authenticated = false });
    }
}

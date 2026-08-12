using ATEQ.LeakTest.Web.Data;
using ATEQ.LeakTest.Web.Models;
using ATEQ.LeakTest.Web.Models.Dto;
using ATEQ.LeakTest.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATEQ.LeakTest.Web.Controllers;

[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> GetProducts([FromServices] DatabaseService db)
    {
        var products = await db.ListProductProfilesAsync();
        return Ok(new { success = true, products });
    }

    [HttpPost("products")]
    public async Task<IActionResult> SaveProducts(
        [FromBody] ProductProfilesRequest body,
        [FromServices] DatabaseService db,
        [FromServices] TestWorkflowService workflow,
        [FromServices] ScannerService scanner,
        [FromServices] AuthService auth)
    {
        if (!auth.TryGetSession(Request, out _))
            return Unauthorized(new { success = false, message = "Operator login required" });

        var products = NormalizeProductProfiles(body);
        AssertUniqueBy(products, p => p.ProductModel, "productModel");
        AssertUniqueBy(products, p => p.QrKeyword, "qrKeyword");
        AssertUniqueBy(products, p => p.AteqProgramNo.ToString(), "ateqProgramNo");

        var saved = await db.SaveProductProfilesAsync(products);
        scanner.ClearLatestScan();
        await workflow.ReapplyM0ForCurrentSelectionAsync();
        return Ok(new { success = true, message = "Product profiles saved", products = saved });
    }

    [HttpGet("operators")]
    public async Task<IActionResult> GetOperators([FromServices] DatabaseService db)
    {
        var operators = await db.ListOperatorsAsync();
        return Ok(new
        {
            success = true,
            operators = operators.Select(ToOperatorView)
        });
    }

    [HttpPost("operators")]
    public async Task<IActionResult> SaveOperators(
        [FromBody] OperatorsRequest body,
        [FromServices] DatabaseService db,
        [FromServices] PasswordService passwords,
        [FromServices] AuthService auth)
    {
        if (!auth.TryGetSession(Request, out _))
            return Unauthorized(new { success = false, message = "Operator login required" });

        var existing = await db.ListOperatorsAsync();
        var operators = NormalizeOperators(body, existing, passwords);
        AssertUniqueBy(operators, o => o.Name, "operator name");

        var saved = await db.SaveOperatorsAsync(operators);
        return Ok(new { success = true, message = "Operators saved", operators = saved.Select(ToOperatorView) });
    }

    private static List<ProductProfile> NormalizeProductProfiles(ProductProfilesRequest body)
    {
        return body.Products.Select((p, i) =>
        {
            var scanConfirmEnabled = ConfigController.NormalizeBool(p.ScanConfirmEnabled, true);
            var scanMatchEnabled = ConfigController.NormalizeBool(p.ScanMatchEnabled, false);

            return new ProductProfile
            {
                Id = p.Id ?? $"product-{i + 1}",
                ProductModel = p.ProductModel.Trim(),
                AteqProgramNo = p.AteqProgramNo,
                QrKeyword = p.QrKeyword.Trim(),
                QrTotalLength = Math.Max(0, p.QrTotalLength ?? 0),
                QrMatchStart = Math.Max(1, p.QrMatchStart ?? 1),
                QrMatchLength = Math.Max(0, p.QrMatchLength ?? 0),
                IsActive = p.IsActive != false,
                FillTime = p.FillTime,
                StabTime = p.StabTime,
                TestTime = p.TestTime,
                ScanConfirmEnabled = scanConfirmEnabled,
                ScanMatchEnabled = scanMatchEnabled,
                ScanAutoStartEnabled = true
            };
        }).ToList();
    }

    private static List<Operator> NormalizeOperators(
        OperatorsRequest body,
        List<Operator> existing,
        PasswordService passwords)
    {
        return body.Operators.Select((o, i) =>
        {
            var id = o.Id ?? $"operator-{i + 1}";
            var old = existing.FirstOrDefault(item => item.Id == id);
            var plainPassword = o.Password?.Trim() ?? string.Empty;
            if (old == null && plainPassword.Length == 0)
                throw new InvalidOperationException($"New operator '{o.Name.Trim()}' must have a password");
            if (plainPassword.Length > 0 && plainPassword.Length < 4)
                throw new InvalidOperationException("Operator password must be at least 4 characters");

            return new Operator
            {
                Id = id,
                Name = o.Name.Trim(),
                PasswordHash = plainPassword.Length > 0
                    ? passwords.HashPassword(plainPassword)
                    : old?.PasswordHash,
                IsActive = o.IsActive != false
            };
        }).ToList();
    }

    private static object ToOperatorView(Operator item) => new
    {
        id = item.Id,
        name = item.Name,
        isActive = item.IsActive,
        hasPassword = !string.IsNullOrWhiteSpace(item.PasswordHash)
    };

    internal static void AssertUniqueBy<T>(List<T> items, Func<T, string> selector, string label)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var key = selector(item).Trim();
            if (!seen.Add(key))
                throw new InvalidOperationException($"{label} contains duplicate values");
        }
    }
}

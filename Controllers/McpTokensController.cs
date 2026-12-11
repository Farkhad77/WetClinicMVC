using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WetClinicMVC.Services;
using WetClinicMVC.ViewModels;

namespace WetClinicMVC.Controllers;

/// <summary>Where a logged-in user creates and revokes personal access tokens for the MCP server.</summary>
[Authorize]
public class McpTokensController : Controller
{
    private readonly IMcpTokenService _tokens;

    public McpTokensController(IMcpTokenService tokens) => _tokens = tokens;

    private string UserId => User.ToCurrentUser().UserId;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new McpTokensViewModel
        {
            Tokens = await _tokens.ListAsync(UserId),
            NewToken = TempData["NewToken"] as string,
            NewTokenName = TempData["NewTokenName"] as string
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(McpTokensViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Tokens = await _tokens.ListAsync(UserId);
            return View("Index", model);
        }

        var result = await _tokens.CreateAsync(UserId, model.Name);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), string.Join(" ", result.Errors));
            model.Tokens = await _tokens.ListAsync(UserId);
            return View("Index", model);
        }

        // Shown once on the next page, never stored in plain text.
        TempData["NewToken"] = result.Value!.Token;
        TempData["NewTokenName"] = result.Value.Name;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var result = await _tokens.RevokeAsync(UserId, id);
        if (result.Succeeded)
            TempData["Success"] = "Token revoked.";
        else
            TempData["Error"] = string.Join(" ", result.Errors);

        return RedirectToAction(nameof(Index));
    }
}

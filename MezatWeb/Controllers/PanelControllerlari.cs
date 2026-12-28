using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController(PanelDeposu panel) : Controller
{
    public async Task<IActionResult> Index() => View(await panel.AdminAsync());
}

[Authorize(Roles = Roller.Moderator)]
public class ModeratorController(PanelDeposu panel) : Controller
{
    public async Task<IActionResult> Index() => View(await panel.ModeratorAsync(User.KullaniciId()));
}

[Authorize(Roles = Roller.Uye)]
public class UyeController(PanelDeposu panel) : Controller
{
    public async Task<IActionResult> Index() => View(await panel.UyeAsync(User.KullaniciId()));
}

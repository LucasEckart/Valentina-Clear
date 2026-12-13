using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Account;

namespace Valentina_Clear.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly UserManager<ApplicationUser> _users;

        public AccountController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users)
        {
            _signIn = signIn;
            _users = users;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _users.FindByNameAsync(vm.UserNameOrEmail)
                       ?? await _users.FindByEmailAsync(vm.UserNameOrEmail);

            if (user == null || !user.Activo)
            {
                ModelState.AddModelError("", "Credenciales inválidas.");
                return View(vm);
            }

            var res = await _signIn.PasswordSignInAsync(
                user.UserName!, vm.Password, vm.RememberMe, lockoutOnFailure: false);

            if (!res.Succeeded)
            {
                ModelState.AddModelError("", "Credenciales inválidas.");
                return View(vm);
            }

            // ✅ CLAIM localId + refrescar cookie
            await UpsertLocalIdClaimAndRefreshCookie(user, vm.RememberMe);

            if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            return RedirectToAction("Index", "Ventas");
        }

        private async Task UpsertLocalIdClaimAndRefreshCookie(ApplicationUser user, bool rememberMe)
        {
            // borra claim viejo si existe
            var claims = await _users.GetClaimsAsync(user);
            var existing = claims.FirstOrDefault(c => c.Type == "localId");
            if (existing != null) await _users.RemoveClaimAsync(user, existing);

            // agrega claim nuevo si tiene LocalId
            if (user.LocalId.HasValue)
            {
                await _users.AddClaimAsync(user, new Claim("localId", user.LocalId.Value.ToString()));
            }

            // refrescar cookie para que el claim viaje en la sesión actual
            await _signIn.SignOutAsync();
            await _signIn.SignInAsync(user, isPersistent: rememberMe);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Denied() => View();
    }
}

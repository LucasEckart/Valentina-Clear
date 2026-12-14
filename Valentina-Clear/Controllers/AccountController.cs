using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Usuarios;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Account;

namespace Valentina_Clear.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IUsuariosService _usuarios;

        public AccountController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users, IUsuariosService usuarios)
        {
            _signIn = signIn;
            _users = users;
            _usuarios = usuarios;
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
                ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
                return View(vm);
            }

            var res = await _signIn.PasswordSignInAsync(
                user.UserName!, vm.Password, vm.RememberMe, lockoutOnFailure: false);

            if (!res.Succeeded)
            {
                ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
                return View(vm);
            }

            await _usuarios.RegistrarIngresoAsync(user.Id);

            if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            return RedirectToAction("Index", "Ventas");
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

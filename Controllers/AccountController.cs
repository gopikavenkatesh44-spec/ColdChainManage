
using ColdChainMonitor.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ColdChainMonitor.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;

        public AccountController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // LOGIN GET
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Home");

                if (User.IsInRole("User"))
                    return Redirect("/Home/UserDashboard");
            }

            return View();
        }

        // LOGIN POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(
                model.Email.Trim());

            if (user == null)
            {
                ModelState.AddModelError(
                    "", "Invalid email or password.");

                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // ADMIN LOGIN
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Home");
                }

                // WORKER LOGIN
                if (await _userManager.IsInRoleAsync(user, "User"))
                {
                    return Redirect("/Home/UserDashboard");
                }

                // INVALID ROLE
                await _signInManager.SignOutAsync();

                ModelState.AddModelError(
                    "",
                    "This account does not have a valid role.");

                return View(model);
            }

            ModelState.AddModelError(
                "",
                result.IsLockedOut
                    ? "Your account is locked. Try again after 5 minutes."
                    : "Invalid email or password.");

            return View(model);
        }

        // REGISTER GET
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Home");

                if (User.IsInRole("User"))
                    return Redirect("/Home/UserDashboard");
            }

            return View();
        }

        // REGISTER POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.Email = model.Email.Trim();
            model.FullName = model.FullName.Trim();
            model.PhoneNumber = model.PhoneNumber.Trim();

            var existingUser =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "This email is already registered.");

                return View(model);
            }

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                PhoneNumberConfirmed = false,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // SAVE FULL NAME CLAIM
            var claimResult = await _userManager.AddClaimAsync(
                user,
                new Claim("FullName", model.FullName));

            if (!claimResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in claimResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // ASSIGN WORKER ROLE
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "User");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            TempData["Success"] =
                "Registration successful! Please login.";

            return RedirectToAction(nameof(Login));
        }

        // PROFILE
        [Authorize(Roles = "Admin,User")]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction(nameof(Login));

            var claims = await _userManager.GetClaimsAsync(user);

            ViewBag.Email = user.Email;

            ViewBag.UserName =
                claims.FirstOrDefault(c => c.Type == "FullName")?.Value
                ?? user.UserName;

            ViewBag.PhoneNumber = user.PhoneNumber;

            ViewBag.FullName =
                claims.FirstOrDefault(c => c.Type == "FullName")?.Value
                ?? user.UserName;

            ViewBag.Role = User.IsInRole("Admin")
                ? "Administrator"
                : "Worker";

            return View();
        }

        // ACCESS DENIED
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }
    }
}

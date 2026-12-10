
using ColdChainMonitor.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ColdChainMonitor.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public ProfileController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // MY PROFILE
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var claims = await _userManager.GetClaimsAsync(user);

            var fullName = claims
                .FirstOrDefault(c => c.Type == "FullName")?.Value ?? "";

            ViewBag.UserName = fullName;
            ViewBag.UserId = user.Id;
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(new ProfileEditViewModel
            {
                FullName = fullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber
            });
        }

        // EDIT PROFILE - GET
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var claims = await _userManager.GetClaimsAsync(user);

            var fullName = claims
                .FirstOrDefault(c => c.Type == "FullName")?.Value ?? "";

            return View(new ProfileEditViewModel
            {
                FullName = fullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber
            });
        }

        // EDIT PROFILE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (!ModelState.IsValid)
                return View(model);

            var existingUser =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null && existingUser.Id != user.Id)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");

                return View(model);
            }

            // Update email and phone
            user.Email = model.Email;
            user.UserName = model.Email;
            user.PhoneNumber = model.PhoneNumber;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // Update FullName claim
            var claims = await _userManager.GetClaimsAsync(user);

            var existingNameClaim = claims
                .FirstOrDefault(c => c.Type == "FullName");

            var newNameClaim = new Claim(
                "FullName",
                model.FullName.Trim());

            IdentityResult claimResult;

            if (existingNameClaim != null)
            {
                claimResult = await _userManager.ReplaceClaimAsync(
                    user,
                    existingNameClaim,
                    newNameClaim);
            }
            else
            {
                claimResult = await _userManager.AddClaimAsync(
                    user,
                    newNameClaim);
            }

            if (!claimResult.Succeeded)
            {
                foreach (var error in claimResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Profile updated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}

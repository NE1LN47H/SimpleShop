
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SimpleShop.Models;

namespace SimpleShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private static readonly SemaphoreSlim _adminRegisterLock = new(1, 1);

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        private async Task<bool> AdminExistsAsync()
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            return admins.Count > 0;
        }

        // Login page
        public async Task<IActionResult> Login()
        {
            ViewBag.HasAdmin = await AdminExistsAsync();
            return View();
        }

        // Login form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email, string password)
        {
            var result = await _signInManager.PasswordSignInAsync(
                email, password, false, false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (await _userManager.IsInRoleAsync(user!, "Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                return RedirectToAction("Index", "Customer");
            }

            ViewBag.Error = "Invalid email or password";
            ViewBag.HasAdmin = await AdminExistsAsync();

            return View();
        }

        // Dedicated Admin login page
        public async Task<IActionResult> AdminLogin()
        {
            ViewBag.HasAdmin = await AdminExistsAsync();
            return View();
        }

        // Dedicated Admin login form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminLogin(
            string email, string password)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var result = await _signInManager.PasswordSignInAsync(
                    email, password, false, false);

                if (result.Succeeded)
                {
                    return RedirectToAction("Index", "Admin");
                }
            }

            ViewBag.Error = "Invalid admin email or password";
            ViewBag.HasAdmin = await AdminExistsAsync();

            return View();
        }

        // Registration page
        public IActionResult Register()
        {
            return View();
        }

        // Register form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string fullName, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "All fields are required";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Customer");

                await _signInManager.SignInAsync(user, false);

                return RedirectToAction("Index", "Customer");
            }

            ViewBag.Error = string.Join(", ",
                result.Errors.Select(error => error.Description));

            return View();
        }

        // Dedicated Admin registration page (restricted to one admin)
        public async Task<IActionResult> AdminRegister()
        {
            if (await AdminExistsAsync())
            {
                ViewBag.AdminExists = true;
                ViewBag.Error = "Admin registration is closed. Only one admin account is allowed.";
            }

            return View();
        }

        // Dedicated Admin registration form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminRegister(
            string fullName, string email, string password)
        {
            await _adminRegisterLock.WaitAsync();
            try
            {
                if (await AdminExistsAsync())
                {
                    ViewBag.AdminExists = true;
                    ViewBag.Error = "Admin registration is closed. Only one admin account is allowed.";
                    return View();
                }

                if (string.IsNullOrWhiteSpace(fullName) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    ViewBag.Error = "All fields are required";
                    return View();
                }

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
                    if (!roleResult.Succeeded)
                    {
                        await _userManager.DeleteAsync(user);
                        ViewBag.Error = string.Join(", ",
                            roleResult.Errors.Select(error => error.Description));
                        return View();
                    }

                    await _signInManager.SignInAsync(user, false);

                    return RedirectToAction("Index", "Admin");
                }

                ViewBag.Error = string.Join(", ",
                    result.Errors.Select(error => error.Description));

                return View();
            }
            finally
            {
                _adminRegisterLock.Release();
            }
        }

        // Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return Content("You do not have permission to access this page.");
        }
    }
}

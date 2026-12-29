using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace BankingManagementSystem.Pages;

public class LoginModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) : PageModel
{
    [BindProperty] public LoginInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await userManager.FindByEmailAsync(Input.Email.Trim());
        if (user is null || !user.IsEnabled)
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect, or the account is disabled.");
            return Page();
        }
        var result = await signInManager.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var destination = string.IsNullOrWhiteSpace(ReturnUrl) ? Url.Page("/Index")! : ReturnUrl!;
            return Url.IsLocalUrl(destination) ? LocalRedirect(destination) : RedirectToPage("/Index");
        }
        ModelState.AddModelError(string.Empty, result.IsLockedOut ? "This account is temporarily locked. Try again later." : "The email or password is incorrect.");
        return Page();
    }

    public class LoginInput
    {
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
        public bool RememberMe { get; set; }
    }
}

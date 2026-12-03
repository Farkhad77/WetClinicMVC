using Microsoft.AspNetCore.Identity;
using WetClinicMVC.Models;

namespace WetClinicMVC.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<ServiceResult> RegisterAsync(string fullName, string email, string password)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return ServiceResult.Failure(createResult.Errors.Select(e => e.Description));

        // Self-registered users are always plain members (pet owners).
        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Member);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user); // do not leave a user without a role
            return ServiceResult.Failure(roleResult.Errors.Select(e => e.Description));
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LoginAsync(string email, string password, bool rememberMe)
    {
        var result = await _signInManager.PasswordSignInAsync(email, password, rememberMe, lockoutOnFailure: false);
        return result.Succeeded
            ? ServiceResult.Success()
            : ServiceResult.Failure("Invalid email or password.");
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();
}

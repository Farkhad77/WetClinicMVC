namespace WetClinicMVC.Services;

public interface IAccountService
{
    /// <summary>Creates a new user with the Member role and signs them in.</summary>
    Task<ServiceResult> RegisterAsync(string fullName, string email, string password);

    Task<ServiceResult> LoginAsync(string email, string password, bool rememberMe);

    Task LogoutAsync();
}

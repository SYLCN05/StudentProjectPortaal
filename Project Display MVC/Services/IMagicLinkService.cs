namespace Project_Display_MVC.Services
{
    using System.Security.Claims;

    public interface IMagicLinkService
    {
        string GenerateToken(string email);
        Task SendMagicLinkAsync(string email, string callbackUrl);
        ClaimsPrincipal? ValidateToken(string token);
    }
}

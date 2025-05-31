namespace Project_Display_MVC.Services
{
    using System.Security.Claims;

    // defined de interface met ImagicLinkService
    public interface IMagicLinkService
    {
        string GenerateToken(string email); // maakt jwt token
        Task SendMagicLinkAsync(string email, string callbackUrl); // suurt login link via email
        ClaimsPrincipal? ValidateToken(string token); // valideert de token en haalt claims
    }
}

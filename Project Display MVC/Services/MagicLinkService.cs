namespace Project_Display_MVC.Services
{
    using MailKit.Net.Smtp;
    using MailKit.Security;
    using MimeKit;
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;
    using System.Text;
    using Microsoft.IdentityModel.Tokens;
    using Microsoft.Extensions.Options;
    using System.Text.RegularExpressions;


    public class MagicLinkService : IMagicLinkService
    {
        private readonly string _secret;

        public MagicLinkService(IOptions<Configuration.JwtSettings> jwtOptions)
        {
            _secret = jwtOptions.Value.Secret 
                ?? throw new ArgumentNullException(nameof(jwtOptions.Value.Secret), "JWT secret is missing from configuration.");
        }
        public string GenerateToken(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("E-mailadres mag niet leeg zijn.");

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_secret);

                string role = email switch
                {
                    string e when e.EndsWith("@windesheim.nl", StringComparison.OrdinalIgnoreCase)
                                && !e.EndsWith("@student.windesheim.nl", StringComparison.OrdinalIgnoreCase) => "Admin",

                    string e when e.EndsWith("@student.windesheim.nl", StringComparison.OrdinalIgnoreCase)
                                && System.Text.RegularExpressions.Regex.IsMatch(e, @"^s\d{7}@student\.windesheim\.nl$", RegexOptions.IgnoreCase) => "Student",

                    _ => "Forbidden"
                };

                if (role == "Forbidden")
                    throw new UnauthorizedAccessException("Ongeldig e-mailadres. Alleen geldige Windesheim e-mails zijn toegestaan.");

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Email, email),
                    new Claim(ClaimTypes.Role, role)
                };

                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(claims),
                    Expires = DateTime.UtcNow.AddMinutes(15),
                    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
                };

                var token = tokenHandler.CreateToken(tokenDescriptor);
                return tokenHandler.WriteToken(token);
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Er is een fout opgetreden bij het genereren van de token.", ex);
            }
        }


        public async Task SendMagicLinkAsync(string email, string callbackUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    throw new ArgumentException("E-mailadres mag niet leeg zijn.");

                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse("noreply@localhost.com"));
                message.To.Add(MailboxAddress.Parse(email));
                message.Subject = "Je login link";
                message.Body = new TextPart(MimeKit.Text.TextFormat.Html)
                {
                    Text = $"<a href='{callbackUrl}'>Klik hier om in te loggen</a>"
                };

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("localhost", 25, SecureSocketOptions.None); // Papercut
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
            }
            catch (SmtpCommandException smtpEx)
            {
                // Specifieke fout van MailKit
                throw new ApplicationException("Er is een SMTP-fout opgetreden tijdens het verzenden van de e-mail.", smtpEx);
            }
            catch (Exception ex)
            {
                // Algemene foutafhandeling
                throw new ApplicationException("Er is een fout opgetreden bij het verzenden van de magic link.", ex);
            }
        }

        public ClaimsPrincipal? ValidateToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_secret);

            try
            {
                var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out _);

                return principal;
            }
            catch
            {
                return null;
            }
        }

    }
}
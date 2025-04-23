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
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_secret);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Email, email) }),
                Expires = DateTime.UtcNow.AddMinutes(15),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public async Task SendMagicLinkAsync(string email, string callbackUrl)
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse("noreply@localhost.com"));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = "Je login link";
            message.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = $"<a href='{callbackUrl}'>Klik hier om in te loggen</a>"
            };

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync("host.docker.internal", 25, SecureSocketOptions.None); // Papercut
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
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

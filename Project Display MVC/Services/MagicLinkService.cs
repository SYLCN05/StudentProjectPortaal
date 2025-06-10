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
        private readonly SmtpSettings _smtpSettings;

        // Dit haalt de jwt key en smtp settings uit de config
        public MagicLinkService(
            IOptions<Configuration.JwtSettings> jwtOptions,
            IOptions<SmtpSettings> smtpOptions)
        {
            _secret = jwtOptions.Value.Secret
                ?? throw new ArgumentNullException(nameof(jwtOptions.Value.Secret), "Jwt key ontbreekt");

            _smtpSettings = smtpOptions.Value
                ?? throw new ArgumentNullException(nameof(smtpOptions.Value), "SMTP-instellingen ontbreken");
        }

        // Genereert een jwt token op basis van het ingevulde e-mailadres
        public string GenerateToken(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("E-mailadres mag niet leeg zijn.");

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_secret);

                // bepaalt de rol op basis van welk email adres is ingevuld
                // @windesheim.nl = beheerder
                // @student.windesheim.nl = student
                // Andere emailadressen worden geweigerd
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
 
                // informatie van de gebruiker voor de token payload (rol en email)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Email, email),
                    new Claim(ClaimTypes.Role, role)
                };

                // Token configuratie, zoals de inhoud van de token, verloop datum en de key die in de config zit
                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(claims),
                    Expires = DateTime.UtcNow.AddMinutes(15),
                    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
                };

                // token aanmakken en omzetten naar een string
                var token = tokenHandler.CreateToken(tokenDescriptor);
                return tokenHandler.WriteToken(token);
            }

            // error handling
            catch (Exception ex)
            {
                throw new ApplicationException("Er is een fout opgetreden bij het genereren van de token.", ex);
            }
        }

        // Verstuurt de magic link per email
        public async Task SendMagicLinkAsync(string email, string callbackUrl)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("E-mailadres mag niet leeg zijn.");

            try
            {
                // opbouw van het mail bericht
                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(_smtpSettings.SenderEmail)); // Haalt de verzendemail uit de configuratie
                message.To.Add(MailboxAddress.Parse(email));
                message.Subject = "Je login link"; // onderwerp van de email
                message.Body = new TextPart(MimeKit.Text.TextFormat.Html)
                {
                    Text = $"<a href='{callbackUrl}'>Klik hier om in te loggen</a>" // inhoud van de email
                };

                //bericht verzending met met smtp-client MailKit
                using var smtp = new SmtpClient(); //
                await smtp.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, SecureSocketOptions.StartTls);

                // Log in met Gmail-gebruikersnaam en app-wachtwoord
                await smtp.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password);

                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
            }
            catch (SmtpCommandException smtpEx)
            {
                throw new ApplicationException("Er is een SMTP-fout opgetreden tijdens het verzenden van de e-mail.", smtpEx);
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Er is een fout opgetreden bij het verzenden van de magic link.", ex);
            }
        }

        // Valideert de token en logt de gebruiker in
        public ClaimsPrincipal? ValidateToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler(); // handler voor het valideren van de token
            var key = Encoding.ASCII.GetBytes(_secret); // haalt de key op die eerder werd gebruikt om de token aan te maken, maar nu om te verifiëren

            try
            {
                // Valideert de token en haalt de claims op
                var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true, // Controleert of de token is ondertekend met de juiste key
                    IssuerSigningKey = new SymmetricSecurityKey(key), //
                    ValidateIssuer = false, // er word niet gecontrolleerd op wie de token heeft uitgegeven
                    ValidateAudience = false, // er word niet gecontroleerd voor welk publiek de token bedoeld is 
                    ClockSkew = TimeSpan.Zero // Geen speling op de vervaldatum, precies 15 minuten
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
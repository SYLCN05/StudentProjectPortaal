using Xunit;
using Moq;
using System;
using Microsoft.Extensions.Options;
using Project_Display_MVC.Services;
using Project_Display_MVC.Configuration;
using System.Text.RegularExpressions;
using System.Security.Claims;
using System.Threading.Tasks;

public class MagicLinkServiceTests
{
    private readonly Mock<IOptions<JwtSettings>> _mockOptions;

    public MagicLinkServiceTests()
    {
        _mockOptions = new Mock<IOptions<JwtSettings>>();
        _mockOptions.Setup(o => o.Value).Returns(new JwtSettings { Secret = "supersecretkey12345678901234567890" });
    }

    #region GenerateToken Tests

    [Fact]
    public void GenerateToken_WithValidAdminEmail_ReturnsToken()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        string email = "beheerder@windesheim.nl";

        // Act
        string token = service.GenerateToken(email);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public void GenerateToken_WithValidStudentEmail_ReturnsToken()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        string email = "s1234567@student.windesheim.nl";

        // Act
        string token = service.GenerateToken(email);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public void GenerateToken_WithInvalidEmail_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        string email = "hacker@gmail.com";

        // Act & Assert
        Assert.Throws<UnauthorizedAccessException>(() => service.GenerateToken(email));
    }

    [Fact]
    public void GenerateToken_WithEmptyEmail_ThrowsArgumentException()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => service.GenerateToken(""));
    }

    #endregion

    #region ValidateToken Tests

    [Fact]
    public void ValidateToken_WithValidToken_ReturnsClaimsPrincipal()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        var email = "beheerder@windesheim.nl";
        var token = service.GenerateToken(email);

        // Act
        var result = service.ValidateToken(token);

        // Assert
        Assert.NotNull(result);
        Assert.Contains(result.Claims, c => c.Type == ClaimTypes.Email && c.Value == email);
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        var invalidToken = "fake.token.value";

        // Act
        var result = service.ValidateToken(invalidToken);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region SendMagicLinkAsync Tests

    [Fact]
    public async Task SendMagicLinkAsync_WithValidInput_DoesNotThrow()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);
        string email = "beheerder@windesheim.nl";
        string callbackUrl = "http://example.com/login?token=abc123";

        // Act & Assert
        var exception = await Record.ExceptionAsync(() => service.SendMagicLinkAsync(email, callbackUrl));
        Assert.Null(exception);
    }

    [Fact]
    public async Task SendMagicLinkAsync_WithEmptyEmail_ThrowsArgumentException()
    {
        // Arrange
        var service = new MagicLinkService(_mockOptions.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SendMagicLinkAsync("", "http://example.com/login?token=abc123"));
    }

    #endregion
}

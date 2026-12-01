using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Services;
using Microsoft.Extensions.Options;

namespace EventManagement.Tests.Services;

public class JwtTokenServiceTests
{
    [Fact]
    public void GenerateToken_ShouldIncludeUserIdEmailNameAndRoleClaims()
    {
        var settings = Options.Create(new JwtSettings
        {
            Issuer = "XYZEvents.API",
            Audience = "XYZEvents.Client",
            SecretKey = "UnitTest_SuperSecure_JwtKey_AtLeast32Bytes!",
            ExpiryMinutes = 60
        });

        var service = new JwtTokenService(settings);
        var userId = Guid.NewGuid();

        var result = service.GenerateToken(
            userId,
            "ananya@xyzevents.com",
            "Ananya Sharma",
            [Roles.EventOrganiser]);

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(55));

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);

        Assert.Equal("XYZEvents.API", jwt.Issuer);
        Assert.Contains("XYZEvents.Client", jwt.Audiences);
        Assert.Equal(userId.ToString(), jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("ananya@xyzevents.com", jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value);
        Assert.Equal("Ananya Sharma", jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal(Roles.EventOrganiser, jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public void GenerateToken_ShouldThrow_WhenSecretKeyTooShort()
    {
        var settings = Options.Create(new JwtSettings
        {
            Issuer = "XYZEvents.API",
            Audience = "XYZEvents.Client",
            SecretKey = "too-short",
            ExpiryMinutes = 60
        });

        var service = new JwtTokenService(settings);

        Assert.Throws<InvalidOperationException>(() =>
            service.GenerateToken(Guid.NewGuid(), "user@test.com", "Test User", [Roles.Participant]));
    }
}

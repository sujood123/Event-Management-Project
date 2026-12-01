namespace EventManagement.Application.Interfaces;

public record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(Guid userId, string email, string fullName, IEnumerable<string> roles);
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using saxafon.Models;

namespace saxafon.Services
{
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresAt) GenerateToken(User user);
    }

    public class JwtTokenService : IJwtTokenService
    {
        private readonly IConfiguration configuration;

        public JwtTokenService(IConfiguration _configuration)
        {
            configuration = _configuration;
        }

        public (string Token, DateTime ExpiresAt) GenerateToken(User user)
        {
            var key = configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is missing in configuration.");
            var issuer = configuration["Jwt:Issuer"] ?? "UniLabApi";
            var audience = configuration["Jwt:Audience"] ?? "UniLabClient";
            var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var parsedMinutes) && parsedMinutes > 0
                ? parsedMinutes
                : 480;

            var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.email),
                new(ClaimTypes.Email, user.email),
                new(ClaimTypes.Name, $"{user.first_name} {user.last_name}".Trim()),
                new(ClaimTypes.Role, user.role.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAt,
                signingCredentials: credentials);

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }
    }
}

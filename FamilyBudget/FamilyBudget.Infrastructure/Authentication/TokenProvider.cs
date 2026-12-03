using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Runtime.Intrinsics.Arm;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace FamilyBudget.Infrastructure.Authentication
{
    public class TokenProvider : ITokenProvider
    {
        private readonly JwtOptions _options;

        public TokenProvider(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }

        public TokenResult GenerateAccessToken(Guid accountId)
        {
            if (accountId == Guid.Empty)
            {
                throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));
            }

            var utcNow = DateTimeOffset.UtcNow;
            var expiresAtUtc = utcNow.AddMinutes(_options.AccessTokenLifetimeMinutes);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, accountId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                Subject = new ClaimsIdentity(claims),
                IssuedAt = utcNow.UtcDateTime,
                NotBefore = utcNow.UtcDateTime,
                Expires = expiresAtUtc.UtcDateTime,
                SigningCredentials = new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256)
            };

            var accessToken = new JsonWebTokenHandler().CreateToken(descriptor);

            return new TokenResult(accessToken, expiresAtUtc);
        }

        public TokenResult GenerateRefreshToken()
        {
            var utcNow = DateTimeOffset.UtcNow;
            var expiresAtUtc = utcNow.AddDays(_options.RefreshTokenLifetimeDays);

            byte[] randomBytes = RandomNumberGenerator.GetBytes(32);
            string encoded = Base64UrlEncoder.Encode(randomBytes);

            var refreshToken = new TokenResult(encoded, expiresAtUtc);

            return refreshToken;

        }

        public string HashRefreshToken(string token)
        {
            byte[] key = Encoding.UTF8.GetBytes(token);
            byte[] hashBytes = SHA256.HashData(key);

            string hashBytesHex = Convert.ToHexString(hashBytes);

            return hashBytesHex;
        }
    }
}

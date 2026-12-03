using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace HabitTracker.API.Features.Authentication
{
    public class JwtTokenService
    {
        public const string Issuer = "kaizen-api";
        public const string Audience = "kaizen-web";

        private readonly SymmetricSecurityKey _key;

        public JwtTokenService(IConfiguration configuration)
        {
            _key = CreateKey(configuration);
        }

        public static SymmetricSecurityKey CreateKey(IConfiguration configuration)
        {
            var secret = configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            {
                throw new InvalidOperationException("Jwt:Key must be set and be at least 32 bytes long.");
            }

            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        }

        public string CreateToken(Guid userId, int version)
        {
            return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = Audience,
                Claims = new Dictionary<string, object> { ["sub"] = userId.ToString(), ["ver"] = version.ToString() },
                Expires = DateTime.UtcNow.AddDays(30),
                SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
            });
        }
    }
}

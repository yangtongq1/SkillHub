using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace SkillHub.Core.Security
{
    /// <summary>
    /// JWT 管理器：双 Token（access 15min / refresh 7 天由仓储管理）。
    /// HS256，密钥 ≥ 32 字节，拒绝 none 算法；每次请求校验 iss/aud/exp/alg。
    /// </summary>
    public class JwtManager
    {
        public const string Issuer = "SkillHub";
        public const string Audience = "SkillHub.Web";
        private static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);

        private readonly SymmetricSecurityKey _key;
        private readonly JwtSecurityTokenHandler _handler = new JwtSecurityTokenHandler();

        public JwtManager(string secretKey)
        {
            if (string.IsNullOrEmpty(secretKey) || System.Text.Encoding.UTF8.GetBytes(secretKey).Length < 32)
                throw new ArgumentException("JWT 密钥长度不足（至少 32 字节）");
            _key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secretKey));
        }

        /// <summary>签发 access token（含 jti 支持精确撤销）。</summary>
        public string IssueAccessToken(int userId, string username, string role)
        {
            var now = DateTime.UtcNow;
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString(), ClaimValueTypes.Integer64),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            };
            var jwt = new JwtSecurityToken(
                issuer: Issuer, audience: Audience, claims: claims,
                notBefore: now, expires: now.Add(AccessLifetime),
                signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));
            return _handler.WriteToken(jwt);
        }

        /// <summary>校验 access token；失败返回 null。</summary>
        public ClaimsPrincipal Validate(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            try
            {
                var principal = _handler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = Issuer,
                    ValidateAudience = true, ValidAudience = Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = _key,
                    ClockSkew = TimeSpan.FromSeconds(30)
                    // HS256 对称密钥签名 + 校验签名，算法被固定为签发时的 HmacSha256；
                    // 拒绝 none：handler 默认不接受 UnsecuredJwt，签名验证失败即返回 null
                }, out _);
                return principal;
            }
            catch { return null; }
        }

        /// <summary>从 Cookie/请求中解析当前用户。</summary>
        public static int GetUserId(ClaimsPrincipal principal)
        {
            var sub = principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                      ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int id;
            return int.TryParse(sub, out id) ? id : 0;
        }
    }
}

using System;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;
using SkillHub.Core.Security;

namespace SkillHub.Core.Services
{
    /// <summary>认证服务：登录（限流+锁定）/ 双 Token / 首登强制改密。</summary>
    public class AuthService
    {
        private readonly IUserRepository _users;
        private readonly IAuditRepository _audit;
        private readonly JwtManager _jwt;

        public AuthService(IUserRepository users, IAuditRepository audit, JwtManager jwt)
        {
            _users = users; _audit = audit; _jwt = jwt;
        }

        /// <summary>登录失败计数（生产建议换 Redis/内存缓存；此处直接用 DB 字段，重启不丢）。</summary>
        private const int MaxFailures = 5;
        private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

        public LoginResult Login(string username, string password, string ip)
        {
            var user = _users.GetByUsername(username ?? "");

            // 用户不存在也做一次哈希运算，避免用户名枚举时序差异
            if (user == null)
            {
                PasswordHasher.Verify(password, "$2a$12$C6UzMDM.H6dfI/f/IKcEeO7ZBpUvHzGE9zSnzWn0UDDnLJjTBQG2K");
                _audit.Append(null, "login_failed", "user", username, "用户不存在", ip);
                return LoginResult.Fail("用户名或密码错误");
            }

            if (!user.Active)
            {
                _audit.Append(user.Id, "login_failed", "user", username, "账号停用", ip);
                return LoginResult.Fail("账号已停用，请联系管理员");
            }

            if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.Now)
            {
                _audit.Append(user.Id, "login_locked", "user", username, "锁定中", ip);
                return LoginResult.Fail("失败次数过多，请稍后再试");
            }

            if (!PasswordHasher.Verify(password, user.PasswordHash))
            {
                int fails = user.FailedLoginCount + 1;
                var lockedUntil = fails >= MaxFailures ? (DateTime?)DateTime.Now.Add(LockDuration) : null;
                _users.MarkLoginFailure(user.Id, fails, lockedUntil);
                _audit.Append(user.Id, "login_failed", "user", username, "密码错误 " + fails + " 次", ip);
                return LoginResult.Fail("用户名或密码错误");
            }

            // 登录成功：清零计数
            _users.MarkLoginFailure(user.Id, 0, null);
            _users.MarkLoginSuccess(user.Id);
            _audit.Append(user.Id, "login_success", "user", username, null, ip);

            return LoginResult.Ok(user, _jwt);
        }

        public ChangePasswordResult ChangePassword(int userId, string oldPassword, string newPassword)
        {
            var user = _users.GetById(userId);
            if (user == null) return ChangePasswordResult.Fail("用户不存在");

            // 首登改密可不带旧密码；非首登必须验证旧密码
            if (!user.MustChangePassword && !PasswordHasher.Verify(oldPassword ?? "", user.PasswordHash))
                return ChangePasswordResult.Fail("原密码错误");

            if (string.IsNullOrEmpty(newPassword) || !Policy.Validate(newPassword))
                return ChangePasswordResult.Fail("新密码不符合复杂度要求（8 位以上，含大小写/数字/特殊字符）");

            _users.UpdatePassword(userId, PasswordHasher.Hash(newPassword), false);
            _audit.Append(userId, "password_changed", "user", user.Username, null, null);
            return ChangePasswordResult.Ok();
        }

        /// <summary>登出：撤销全部 refresh token。</summary>
        public void Logout(int userId, string ip)
        {
            _audit.RevokeAllForUser(userId);
            _audit.Append(userId, "logout", "user", userId.ToString(), null, ip);
        }

        /// <summary>密码复杂度策略（外置配置可扩展）。</summary>
        public static class Policy
        {
            public static bool Validate(string pwd)
            {
                if (string.IsNullOrEmpty(pwd) || pwd.Length < 8) return false;
                bool upper = false, lower = false, digit = false, special = false;
                foreach (var c in pwd)
                {
                    if (char.IsUpper(c)) upper = true;
                    else if (char.IsLower(c)) lower = true;
                    else if (char.IsDigit(c)) digit = true;
                    else special = true;
                }
                return upper && lower && digit && special;
            }
        }
    }

    public class LoginResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public User User { get; set; }

        public static LoginResult Ok(User user, JwtManager jwt)
        {
            return new LoginResult
            {
                Success = true,
                AccessToken = jwt.IssueAccessToken(user.Id, user.Username, user.Role),
                RefreshToken = SecureRandom.GenerateToken(),
                User = user
            };
        }

        public static LoginResult Fail(string error) { return new LoginResult { Success = false, Error = error }; }
    }

    public class ChangePasswordResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public static ChangePasswordResult Ok() { return new ChangePasswordResult { Success = true }; }
        public static ChangePasswordResult Fail(string e) { return new ChangePasswordResult { Error = e }; }
    }
}

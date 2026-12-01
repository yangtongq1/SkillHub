using System;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using SkillHub.Api.Infrastructure;
using SkillHub.Core.Models;
using SkillHub.Core.Security;
using SkillHub.Data.Repositories;

namespace SkillHub.Api.Controllers
{
    /// <summary>认证：登录 / 刷新 / 改密 / 登出 / 当前用户（双宿主：OWIN 自宿主 + IIS）。</summary>
    public class AuthController : ApiController
    {
        private static readonly string Conn =
            System.Configuration.ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        [HttpPost, AllowAnonymous]
        public HttpResponseMessage Login(LoginRequest req)
        {
            var ip = RequestHelper.GetClientIp(Request);
            var result = DependencyConfig.Auth.Login(req?.Username, req?.Password, ip);
            if (!result.Success)
                return Json(401, new { message = result.Error });

            // refresh token 落库（哈希）
            var auditRepo = new AuditRepository(Conn);
            auditRepo.SaveRefreshToken(result.User.Id,
                PasswordHasher.Sha256(result.RefreshToken),
                Guid.NewGuid().ToString("N"),
                DateTime.UtcNow.AddDays(7));

            var resp = Json(200, new
            {
                username = result.User.Username,
                displayName = result.User.DisplayName,
                role = result.User.Role,
                mustChangePassword = result.User.MustChangePassword
            });

            // access/refresh token 放 HttpOnly Cookie（防 XSS）；开发 http 下 Secure=false
            var secure = Request.RequestUri.Scheme == Uri.UriSchemeHttps;
            RequestHelper.SetCookie(resp, "skh_at", result.AccessToken, true, secure, DateTime.UtcNow.AddMinutes(15));
            RequestHelper.SetCookie(resp, "skh_rt", result.RefreshToken, true, secure, DateTime.UtcNow.AddDays(7));
            return resp;
        }

        /// <summary>刷新 access token：用 skh_rt Cookie 换新（滑动会话 + 轮换防重放）。</summary>
        [HttpPost, AllowAnonymous]
        public HttpResponseMessage Refresh()
        {
            var rt = RequestHelper.GetCookie(Request, "skh_rt");
            if (rt == null) return Json(401, new { message = "无刷新凭证" });

            var auditRepo = new AuditRepository(Conn);
            var stored = auditRepo.FindValidRefreshToken(PasswordHasher.Sha256(rt));
            if (stored == null) return Json(401, new { message = "刷新凭证无效或已过期" });

            var user = new UserRepository(Conn).GetById(stored.UserId);
            if (user == null || !user.Active)
                return Json(401, new { message = "账号不可用" });

            // 轮换：旧的作废、发新的
            auditRepo.RevokeRefreshToken(stored.Id);
            var newRt = SecureRandom.GenerateToken();
            auditRepo.SaveRefreshToken(user.Id, PasswordHasher.Sha256(newRt),
                Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(7));

            var access = DependencyConfig.Jwt.IssueAccessToken(user.Id, user.Username, user.Role);
            var resp = Json(200, new { ok = true });
            var secure = Request.RequestUri.Scheme == Uri.UriSchemeHttps;
            RequestHelper.SetCookie(resp, "skh_at", access, true, secure, DateTime.UtcNow.AddMinutes(15));
            RequestHelper.SetCookie(resp, "skh_rt", newRt, true, secure, DateTime.UtcNow.AddDays(7));
            return resp;
        }

        [HttpPost, AllowAnonymous, Route("api/auth/change-password")]
        public HttpResponseMessage ChangePassword(ChangePasswordRequest req)
        {
            var userId = CurrentUserId();
            if (userId == 0) return Json(401, new { message = "未登录" });

            var result = DependencyConfig.Auth.ChangePassword(userId, req?.OldPassword, req?.NewPassword);
            if (!result.Success) return Json(400, new { message = result.Error });

            // 改密后撤销全部 refresh token（强制重登）
            new AuditRepository(Conn).RevokeAllForUser(userId);
            return Json(200, new { ok = true });
        }

        [HttpPost]
        public HttpResponseMessage Logout()
        {
            var userId = CurrentUserId();
            if (userId != 0)
                DependencyConfig.Auth.Logout(userId, RequestHelper.GetClientIp(Request));
            var resp = Json(200, new { ok = true });
            RequestHelper.ExpireCookie(resp, "skh_at");
            RequestHelper.ExpireCookie(resp, "skh_rt");
            return resp;
        }

        [HttpGet]
        public HttpResponseMessage Me()
        {
            var userId = CurrentUserId();
            if (userId == 0) return Json(401, new { message = "未登录" });
            var user = new UserRepository(Conn).GetById(userId);
            if (user == null) return Json(401, new { message = "未登录" });
            return Json(200, new
            {
                user.Id, user.Username, user.DisplayName, user.Role,
                user.DepartmentId, user.ManagerId,
                mustChangePassword = user.MustChangePassword
            });
        }

        private int CurrentUserId()
        {
            var token = RequestHelper.GetCookie(Request, "skh_at");
            if (token == null) return 0;
            var principal = DependencyConfig.Jwt.Validate(token);
            return principal == null ? 0 : JwtManager.GetUserId(principal);
        }

        private static HttpResponseMessage Json(int status, object body)
        {
            return JsonHelper.Response(status, body);
        }
    }

    public class LoginRequest { public string Username { get; set; } public string Password { get; set; } }
    public class ChangePasswordRequest { public string OldPassword { get; set; } public string NewPassword { get; set; } }
}

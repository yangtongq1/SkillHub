using System;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Web.Http;
using System.Web.Http.Controllers;
using SkillHub.Api.Infrastructure;
using SkillHub.Core.Security;

namespace SkillHub.Api.Filters
{
    /// <summary>
    /// 认证过滤器（双宿主）：JWT Cookie 校验 + 角色校验。
    /// 放行：login / change-password / refresh / health。
    /// </summary>
    public class AuthFilter : AuthorizeAttribute
    {
        private static readonly string[] AnonymousPaths =
        {
            "/api/auth/login",
            "/api/auth/change-password",
            "/api/auth/refresh",
            "/api/health"
        };

        protected override bool IsAuthorized(HttpActionContext ctx)
        {
            var path = ctx.Request.RequestUri != null ? ctx.Request.RequestUri.AbsolutePath : "";

            foreach (var p in AnonymousPaths)
                if (path.Equals(p, StringComparison.OrdinalIgnoreCase)
                    || (p == "/api/health" && path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase)))
                    return true;

            var principal = ctx.RequestContext.Principal as ClaimsPrincipal;
            if (principal == null || !principal.Identity.IsAuthenticated)
            {
                // 从 HttpOnly Cookie 解析 access token（双宿主通用）
                var token = RequestHelper.GetCookie(ctx.Request, "skh_at");
                if (token == null) return false;
                var parsed = DependencyConfig.Jwt.Validate(token);
                if (parsed == null) return false;
                ctx.RequestContext.Principal = parsed;
                principal = parsed;
            }

            // 角色校验
            if (Roles != null && Roles.Length > 0)
            {
                bool allowed = false;
                foreach (var r in Roles.Split(','))
                    if (principal.IsInRole(r.Trim())) { allowed = true; break; }
                if (!allowed) return false;
            }

            return true;
        }

        protected override void HandleUnauthorizedRequest(HttpActionContext ctx)
        {
            var resp = new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent(
                    "{\"code\":401,\"message\":\"未登录或凭证已过期\"}",
                    System.Text.Encoding.UTF8, "application/json")
            };
            ctx.Response = resp;
        }
    }
}

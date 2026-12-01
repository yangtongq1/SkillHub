using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;

namespace SkillHub.Api.Infrastructure
{
    /// <summary>
    /// 双宿主请求助手：自宿主（OWIN，无 System.Web）与 IIS 托管下行为一致。
    /// Cookie 读写走 Http 标准头；客户端 IP 优先 OWIN 环境，回退 HttpContext。
    /// </summary>
    public static class RequestHelper
    {
        /// <summary>取客户端 IP（自宿主：OWIN RemoteIpAddress；IIS：UserHostAddress）。</summary>
        public static string GetClientIp(HttpRequestMessage request)
        {
            try
            {
                var owin = request.GetOwinContext();
                if (owin != null && owin.Request != null && !string.IsNullOrEmpty(owin.Request.RemoteIpAddress))
                    return owin.Request.RemoteIpAddress;
            }
            catch { /* 非 OWIN 管线时回退 */ }
            if (System.Web.HttpContext.Current != null)
                return System.Web.HttpContext.Current.Request.UserHostAddress;
            return null;
        }

        /// <summary>读请求 Cookie（两种宿主通用，走 Cookie 请求头）。</summary>
        public static string GetCookie(HttpRequestMessage request, string name)
        {
            var header = request.Headers.GetCookies(name).FirstOrDefault();
            var cookie = header?.Cookies.FirstOrDefault(c => c.Name == name);
            return cookie?.Value;
        }

        /// <summary>写响应 Cookie（HttpOnly + Secure + SameSite=Lax；expires 为 UTC）。</summary>
        public static void SetCookie(HttpResponseMessage response, string name, string value,
            bool httpOnly, bool secure, DateTime expiresUtc)
        {
            var cookie = new CookieHeaderValue(name, value)
            {
                HttpOnly = httpOnly,
                Secure = secure,
                Path = "/",
                Expires = expiresUtc
            };
            // CookieHeaderValue 5.2.9 无 SameSite 属性，手动追加（现代浏览器识别）
            response.Headers.TryAddWithoutValidation("Set-Cookie", cookie.ToString() + "; SameSite=Lax");
        }

        /// <summary>删除 Cookie（回写过期时间）。</summary>
        public static void ExpireCookie(HttpResponseMessage response, string name)
        {
            var cookie = new CookieHeaderValue(name, "")
            {
                HttpOnly = true,
                Path = "/",
                Expires = DateTime.UtcNow.AddDays(-1)
            };
            response.Headers.TryAddWithoutValidation("Set-Cookie", cookie.ToString());
        }
    }
}

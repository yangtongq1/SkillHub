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
    /// <summary>站内通知（v1.2）：列表 / 未读数 / 标记已读。</summary>
    public class NotificationsController : ApiController
    {
        private static readonly string Conn =
            System.Configuration.ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        /// <summary>最近通知（未读优先，默认 20 条）。</summary>
        [HttpGet]
        public HttpResponseMessage List(int limit = 20)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            if (limit > 50) limit = 50;
            var repo = new NotificationRepository(Conn);
            return Json(200, new
            {
                items = repo.GetLatest(user.Id, limit),
                unread = repo.GetUnreadCount(user.Id)
            });
        }

        /// <summary>未读数（header 角标轮询）。</summary>
        [HttpGet]
        public HttpResponseMessage Unread()
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            return Json(200, new { count = new NotificationRepository(Conn).GetUnreadCount(user.Id) });
        }

        /// <summary>标记已读：指定 id 或全部（id 省略 = 全部已读）。</summary>
        [HttpPost]
        public HttpResponseMessage Read(long? id = null)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            new NotificationRepository(Conn).MarkRead(user.Id, id);
            return Json(200, new { ok = true });
        }

        private User CurrentUser()
        {
            var token = RequestHelper.GetCookie(Request, "skh_at");
            if (token == null) return null;
            var principal = DependencyConfig.Jwt.Validate(token);
            if (principal == null) return null;
            var id = JwtManager.GetUserId(principal);
            return new UserRepository(Conn).GetById(id);
        }

        private static HttpResponseMessage Json(int status, object body)
        {
            return JsonHelper.Response(status, body);
        }
    }
}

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
    /// <summary>审核：待办 / 通过 / 驳回（admin 全量 + manager 模式本人下属）。</summary>
    [Authorize(Roles = "reviewer,admin")]
    public class ReviewController : ApiController
    {
        private static readonly string Conn =
            System.Configuration.ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        [HttpGet]
        public HttpResponseMessage Tasks()
        {
            var user = Current();
            if (user == null) return Json(401, "未登录");
            var tasks = DependencyConfig.Review.MyTasks(user.Id, user.Role == "admin");
            return Json(200, tasks);
        }

        [HttpPost]
        public HttpResponseMessage Approve(int id, string reason = null)
        {
            var user = Current();
            if (user == null) return Json(401, "未登录");
            var decision = DependencyConfig.Skills.Review(id, user.Id, user.Role == "admin", true, reason,
                RequestHelper.GetClientIp(Request));
            if (!decision.Ok) return Json(403, decision.Error);
            // v1.2：审核结果通知 owner（自审自批不打扰）
            NotifyOwner(id, user, true, reason);
            return Json(200, new { ok = true });
        }

        [HttpPost]
        public HttpResponseMessage Reject(int id, string reason)
        {
            if (string.IsNullOrEmpty(reason)) return Json(400, "驳回必须填写原因");
            var user = Current();
            if (user == null) return Json(401, "未登录");
            var decision = DependencyConfig.Skills.Review(id, user.Id, user.Role == "admin", false, reason,
                RequestHelper.GetClientIp(Request));
            if (!decision.Ok) return Json(403, decision.Error);
            // v1.2：审核结果通知 owner
            NotifyOwner(id, user, false, reason);
            return Json(200, new { ok = true });
        }

        /// <summary>审核结果站内通知（失败静默）。</summary>
        private void NotifyOwner(int skillId, User reviewer, bool approved, string reason)
        {
            var skill = new SkillRepository(Conn).GetById(skillId);
            if (skill == null || skill.OwnerId == reviewer.Id) return;
            new NotificationRepository(Conn).Push(skill.OwnerId,
                approved ? "review_approved" : "review_rejected",
                approved ? "技能审核通过" : "技能审核被驳回",
                "「" + skill.Name + "」" + (approved ? "已通过审核" : "被驳回") +
                (string.IsNullOrEmpty(reason) ? "" : "：" + reason),
                skillId);
        }

        private Core.Models.User Current()
        {
            var token = RequestHelper.GetCookie(Request, "skh_at");
            var principal = DependencyConfig.Jwt.Validate(token);
            var id = JwtManager.GetUserId(principal);
            return new UserRepository(Conn).GetById(id);
        }

        private static HttpResponseMessage Json(int status, object body)
        {
            return JsonHelper.Response(status, body);
        }
    }
}

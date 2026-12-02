using System;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http;
using Dapper;
using SkillHub.Api.Infrastructure;
using SkillHub.Core.Models;
using SkillHub.Core.Security;
using SkillHub.Core.Services;
using SkillHub.Data.Repositories;

namespace SkillHub.Api.Controllers
{
    /// <summary>管理员：批量建号 / 用户管理 / 白名单 / 审计查询 / 健康检查。</summary>
    [Authorize(Roles = "admin")]
    public class AdminController : ApiController
    {
        private static readonly string Conn =
            System.Configuration.ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        // ---------- 批量建号（随机密码一次性返回）----------
        [HttpPost]
        public HttpResponseMessage BatchCreate(NewAccountRequest[] requests)
        {
            if (requests == null || requests.Length == 0) return Json(400, "请求体为空");
            if (requests.Length > 200) return Json(400, "单次最多 200 个账号");
            var result = DependencyConfig.Users.BatchCreate(
                new System.Collections.Generic.List<NewAccountRequest>(requests),
                CurrentUserId());
            return Json(200, result);
        }

        // ---------- 用户列表 ----------
        [HttpGet]
        public HttpResponseMessage Users(int page = 1, int pageSize = 50)
        {
            if (pageSize > 200) pageSize = 200;
            using (var db = new System.Data.SqlClient.SqlConnection(Conn))
            {
                // 显式列：绝不返回 password_hash（防泄露）
                var items = db.Query<SkillHub.Core.Models.User>(
                    @"SELECT id, username, employee_no, display_name, role,
                             department_id, manager_id, must_change_password, active,
                             created_at, last_login_at
                      FROM users ORDER BY id OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY",
                    new { offset = (page - 1) * pageSize, size = pageSize });
                var total = db.ExecuteScalar<int>("SELECT COUNT(*) FROM users");
                return Json(200, new { items, total, page, pageSize });
            }
        }

        // ---------- 启停 / 角色 / 重置密码 ----------
        [HttpPost]
        public HttpResponseMessage SetActive(int id, bool active)
        {
            new UserRepository(Conn).BatchSetActive(id, active);
            DependencyConfig.Audit.Write(CurrentUserId(), active ? "user_enabled" : "user_disabled",
                "user", id.ToString(), null, RequestHelper.GetClientIp(Request));
            return Json(200, new { ok = true });
        }

        [HttpPost]
        public HttpResponseMessage ResetPassword(int id)
        {
            var password = SecureRandom.GeneratePassword();
            new UserRepository(Conn).ResetPassword(id, PasswordHasher.Hash(password));
            DependencyConfig.Audit.Write(CurrentUserId(), "password_reset", "user", id.ToString(), null, null);
            return Json(200, new { initialPassword = password });  // 一次性返回
        }

        // ---------- 白名单 ----------
        [HttpGet]
        public HttpResponseMessage Whitelist()
        {
            return Json(200, new AuditRepository(Conn).GetWhitelist());
        }

        [HttpPost]
        public HttpResponseMessage WhitelistAdd(string targetType, int targetId, string reason)
        {
            if (targetType != "user" && targetType != "department") return Json(400, "targetType 非法");
            new AuditRepository(Conn).AddWhitelist(targetType, targetId, reason, CurrentUserId());
            DependencyConfig.Audit.Write(CurrentUserId(), "whitelist_add", targetType, targetId.ToString(), reason, null);
            return Json(200, new { ok = true });
        }

        [HttpPost]
        public HttpResponseMessage WhitelistRemove(string targetType, int targetId)
        {
            new AuditRepository(Conn).RemoveWhitelist(targetType, targetId);
            DependencyConfig.Audit.Write(CurrentUserId(), "whitelist_remove", targetType, targetId.ToString(), null, null);
            return Json(200, new { ok = true });
        }

        // ---------- 下架 / 恢复（治理动作）----------
        [HttpPost]
        public HttpResponseMessage OfflineSkill(int id)
        {
            var skill = new SkillRepository(Conn).GetById(id);
            new SkillRepository(Conn).SetStatus(id, "offline");
            DependencyConfig.Audit.Write(CurrentUserId(), "skill_offline", "skill", id.ToString(), skill?.Name,
                RequestHelper.GetClientIp(Request));
            // v1.2：下架通知 owner
            if (skill != null)
                new NotificationRepository(Conn).Push(skill.OwnerId, "offline",
                    "技能已被管理员下架", "「" + skill.Name + "」已被下架，如有疑问请联系管理员", id);
            return Json(200, new { ok = true });
        }

        [HttpPost]
        public HttpResponseMessage RestoreSkill(int id)
        {
            var skill = new SkillRepository(Conn).GetById(id);
            new SkillRepository(Conn).SetStatus(id, "approved");
            DependencyConfig.Audit.Write(CurrentUserId(), "skill_restore", "skill", id.ToString(), skill?.Name,
                RequestHelper.GetClientIp(Request));
            // v1.2：恢复通知 owner
            if (skill != null)
                new NotificationRepository(Conn).Push(skill.OwnerId, "restore",
                    "技能已恢复上架", "「" + skill.Name + "」已恢复为已上架状态", id);
            return Json(200, new { ok = true });
        }

        // ---------- 审计查询（只读）----------
        // 注意：路由模板 {action} 占位符会与任何名为 action 的参数/DTC 属性冲突，
        // 故动作类型参数命名 actType；简单类型可选参数必须写默认值，否则 URI 缺失时 404。
        [HttpGet]
        public HttpResponseMessage Audit(int? userId = null, string actType = null,
            DateTime? from = null, DateTime? to = null, int page = 1, int pageSize = 50)
        {
            var q = new AuditQuery
            {
                UserId = userId,
                Action = actType,
                From = from,
                To = to,
                Page = page,
                PageSize = pageSize
            };
            var result = DependencyConfig.Audit.Query(q);
            return Json(200, result);
        }

        private int CurrentUserId()
        {
            var token = RequestHelper.GetCookie(Request, "skh_at");
            var principal = DependencyConfig.Jwt.Validate(token);
            return JwtManager.GetUserId(principal);
        }

        private static HttpResponseMessage Json(int status, object body)
        {
            return JsonHelper.Response(status, body);
        }
    }

    /// <summary>健康检查（匿名）：DB 连通 + 磁盘空间。</summary>
    public class HealthController : ApiController
    {
        [HttpGet, AllowAnonymous]
        public HttpResponseMessage Check()
        {
            try
            {
                var conn = System.Configuration.ConfigurationManager
                    .ConnectionStrings["SkillHub"].ConnectionString;
                using (var db = new System.Data.SqlClient.SqlConnection(conn))
                {
                    db.Open();
                    db.ExecuteScalar<int>("SELECT 1");
                }
                var root = System.Environment.ExpandEnvironmentVariables(
                    System.Configuration.ConfigurationManager.AppSettings["StorageRoot"]);
                var drive = new System.IO.DriveInfo(System.IO.Path.GetFullPath(root).Substring(0, 3));
                var freeGb = drive.AvailableFreeSpace / 1024.0 / 1024 / 1024;
                return Json(200, new { status = "ok", diskFreeGb = Math.Round(freeGb, 1) });
            }
            catch (Exception ex)
            {
                return Json(503, new { status = "error", message = ex.Message });
            }
        }

        private static HttpResponseMessage Json(int status, object body)
        {
            return JsonHelper.Response(status, body);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using SkillHub.Api.Infrastructure;
using SkillHub.Core.Models;
using SkillHub.Core.Security;
using SkillHub.Core.Services;
using SkillHub.Data.Repositories;

namespace SkillHub.Api.Controllers
{
    /// <summary>Skill：上传（安全链）/ 列表搜索（可见性过滤）/ 详情 / 下载 / 评分。</summary>
    public class SkillsController : ApiController
    {
        private static readonly string Conn =
            System.Configuration.ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        // ---------- 上传 ----------
        [HttpPost]
        public async Task<HttpResponseMessage> Upload()
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            if (user.MustChangePassword) return Json(403, "首次登录请先修改密码");
            if (!Request.Content.IsMimeMultipartContent())
                return Json(400, "请使用 multipart 上传");

            var ip = RequestHelper.GetClientIp(Request);

            var provider = new MultipartMemoryStreamProvider();
            await Request.Content.ReadAsMultipartAsync(provider);

            // 从 multipart 各 part 提取字段（Web API 2 下 HttpContext.Request.Form 对 multipart 不可靠）
            string visibility = "public", changelog = null;
            HttpContent fileContent = null;
            foreach (var part in provider.Contents)
            {
                var name = part.Headers?.ContentDisposition?.Name;
                if (name == null) continue;
                var n = name.Trim('"');
                if (n == "visibility") visibility = await part.ReadAsStringAsync();
                else if (n == "changelog") changelog = await part.ReadAsStringAsync();
                else if (part.Headers.ContentDisposition.FileName != null) fileContent = part;
            }
            if (!new[] { "public", "department", "private" }.Contains(visibility))
                return Json(400, "visibility 取值非法");
            if (fileContent == null) return Json(400, "缺少 zip 文件");
            if (fileContent.Headers.ContentLength > StorageService.MaxUploadBytes)
                return Json(400, "文件超过 50MB 限制");

            // 1) 安全检查（路径穿越 / 炸弹 / 元数据）
            SkillMeta meta;
            byte[] zipBytes;
            using (var ms = new MemoryStream())
            {
                using (var src = await fileContent.ReadAsStreamAsync())
                {
                    await src.CopyToAsync(ms);
                    if (ms.Length > StorageService.MaxUploadBytes)
                        return Json(400, "文件超过 50MB 限制");
                }
                zipBytes = ms.ToArray();

                ms.Position = 0;
                try { meta = DependencyConfig.Storage.Inspect(ms); }
                catch (StorageException ex) { return Json(400, ex.Message); }
            }

            // 2) 敏感信息扫描（高置信硬拦截）
            using (var ms = new MemoryStream(zipBytes))
            {
                var scan = DependencyConfig.Scanner.Scan(ms);
                if (scan.Blocked)
                    return Json(400, "上传被拒绝：包含疑似敏感凭据\n" + string.Join("\n", scan.Findings));
                // 中置信告警仅记审计，由审核员关注
                if (scan.HasWarnings)
                    DependencyConfig.Audit.Write(user.Id, "scan_warn", "skill", null,
                        string.Join("; ", scan.Findings), ip);
            }

            // 3) 两阶段落盘：先建/取 skill 记录拿 skillId → 按 skillId 落盘 → 挂版本
            var input = new SkillUploadInput
            {
                Name = meta?.Name,
                Description = meta?.Description,
                Version = meta?.Version,
                Visibility = visibility,
                UploaderId = user.Id,
                UploaderDeptId = user.DepartmentId,
                Changelog = changelog,
                Ip = ip
            };

            int skillId;
            string createError;
            var pre = DependencyConfig.Skills.CreateOrGetSkill(input, out skillId, out createError);
            if (!pre.Ok) return Json(400, createError);

            try
            {
                using (var ms = new MemoryStream(zipBytes))
                {
                    var stored = DependencyConfig.Storage.Save(skillId, input.Version ?? "0.0.1", ms);
                    input.StoredPath = stored.RelativePath;
                    input.FileHash = stored.Hash;
                    input.FileSize = stored.Size;
                }
                DependencyConfig.Skills.AttachVersion(skillId, input);
            }
            catch (Exception ex)
            {
                return Json(500, "保存失败: " + ex.Message);
            }

            return Json(200, new { skillId, status = pre.Status, reviewMode = pre.ReviewMode });
        }

        // ---------- 列表 / 搜索（可见性过滤）----------
        [HttpGet]
        public HttpResponseMessage List([FromUri] SkillQuery q)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            q.UserId = user.Id;
            q.DepartmentId = user.DepartmentId;
            if (q.PageSize > 100) q.PageSize = 100;

            try
            {
                var repo = new SkillRepository(Conn);
                var result = repo.Search(q);
                return Json(200, result);
            }
            catch (Exception ex)
            {
                // 根因记录到日志（含完整堆栈），对外只报 traceId
                var root = ex;
                while (root.InnerException != null) root = root.InnerException;
                System.Diagnostics.Trace.WriteLine("[List] " + root.GetType().Name + ": " + root.Message);
                return Json(500, "列表查询失败，请稍后重试");
            }
        }

        // ---------- 分类（含各分类可见技能数）----------
        [HttpGet]
        public HttpResponseMessage Categories()
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            return Json(200, new SkillRepository(Conn).GetCategories());
        }

        // ===== v1.2：收藏 / 标签 / 相关推荐 =====

        // ---------- 收藏 / 取消收藏（切换）----------
        [HttpPost]
        public HttpResponseMessage Favorite(int skillId)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(skillId, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");
            try
            {
                var favorited = repo.ToggleFavorite(skillId, user.Id);
                DependencyConfig.Audit.Write(user.Id, favorited ? "favorite" : "unfavorite",
                    "skill", skillId.ToString(), skill.Name,
                    RequestHelper.GetClientIp(Request));
                return Json(200, new { skillId, favorited });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("[Favorite] " + ex);
                return Json(500, "操作失败，请稍后重试");
            }
        }

        // ---------- 标签云（全站热门标签）----------
        [HttpGet]
        public HttpResponseMessage TagCloud(int top = 30)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            if (top > 100) top = 100;
            return Json(200, new SkillRepository(Conn).GetTagCloud(top));
        }

        // ---------- 相关推荐（同分类热门，详情页侧栏）----------
        [HttpGet]
        public HttpResponseMessage Related(int skillId, int top = 5)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(skillId, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");
            if (top > 10) top = 10;
            return Json(200, repo.GetRelated(skillId, top));
        }

        // ---------- 设置技能标签（仅 owner）----------
        [HttpPost]
        public HttpResponseMessage SetTags(int skillId, [FromBody] List<string> tags)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(skillId, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");
            if (skill.OwnerId != user.Id && user.Role != "admin")
                return Json(403, "只有 owner 可设置标签");

            try
            {
                repo.SetSkillTags(skillId, tags);
                DependencyConfig.Audit.Write(user.Id, "set_tags", "skill", skillId.ToString(),
                    (tags == null ? 0 : tags.Count) + " 个标签",
                    RequestHelper.GetClientIp(Request));
                return Json(200, new { skillId, tags = repo.GetSkillTags(skillId) });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("[SetTags] " + ex);
                return Json(500, "保存失败，请稍后重试");
            }
        }

        // ---------- 仪表盘统计 / 热门（登录即可看）----------
        [HttpGet]
        public HttpResponseMessage Stats()
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            return Json(200, new SkillRepository(Conn).GetStats());
        }

        [HttpGet]
        public HttpResponseMessage Trending(string kind, int top = 5)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            if (top > 20) top = 20;
            if (kind != "downloads" && kind != "recent") kind = "downloads";
            return Json(200, new SkillRepository(Conn).GetTrending(kind, top));
        }

        // ---------- 某技能的评价列表 ----------
        [HttpGet]
        public HttpResponseMessage Reviews(int skillId)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(skillId, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");
            return Json(200, repo.GetReviews(skillId));
        }

        // ---------- 提交 / 更新我的评价（1-5 星 + 评论，UPSERT）----------
        [HttpPost]
        public HttpResponseMessage Rate(int skillId, int rating, string comment)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            if (rating < 1 || rating > 5) return Json(400, "rating 取值 1-5");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(skillId, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");

            try
            {
                repo.UpsertReview(skillId, user.Id, rating, comment ?? "");
                DependencyConfig.Audit.Write(user.Id, "rate", "skill", skillId.ToString(),
                    rating + "星" + (string.IsNullOrEmpty(comment) ? "" : "：" + comment),
                    RequestHelper.GetClientIp(Request));
                // v1.2：给 owner 推送被评价通知（自评不打扰）
                if (skill.OwnerId != user.Id)
                    new NotificationRepository(Conn).Push(skill.OwnerId, "rated",
                        "你的技能收到了新评价",
                        "「" + skill.Name + "」收到 " + rating + " 星评价" +
                        (string.IsNullOrEmpty(comment) ? "" : "：" + comment), skillId);
                return Json(200, new { ok = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("[Rate] " + ex);
                return Json(500, "评价失败，请稍后重试");
            }
        }

        // ---------- 详情 ----------
        [HttpGet]
        public HttpResponseMessage Detail(int id)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(id, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");

            // owner_name：前端展示需要（GetForView 只返回 skills 表列）
            var owner = new UserRepository(Conn).GetById(skill.OwnerId);
            var versions = repo.GetVersions(id);
            // v1.2：标签 + 收藏状态
            var tags = repo.GetSkillTags(id);
            var favorited = repo.IsFavorited(id, user.Id);
            return Json(200, new { skill, owner_name = owner?.DisplayName, versions, tags, favorited });
        }

        // ---------- 下载（审计留痕）----------
        [HttpGet]
        public HttpResponseMessage Download(int id, int versionId)
        {
            var user = CurrentUser();
            if (user == null) return Json(401, "未登录");
            var repo = new SkillRepository(Conn);
            var skill = repo.GetForView(id, user.Id, user.DepartmentId);
            if (skill == null) return Json(404, "Skill 不存在或无权访问");

            var version = repo.GetVersion(id, versionId);
            if (version == null) return Json(404, "版本不存在");

            var ip = RequestHelper.GetClientIp(Request);
            new AuditRepository(Conn).LogDownload(id, versionId, user.Id, ip);
            DependencyConfig.Audit.Write(user.Id, "download", "skill", id.ToString(),
                "v" + version.Version, ip);

            var stream = DependencyConfig.Storage.OpenRead(version.FilePath);
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(stream)
            };
            resp.Content.Headers.ContentType =
                new MediaTypeHeaderValue("application/zip");
            resp.Content.Headers.ContentDisposition =
                new ContentDispositionHeaderValue("attachment")
                { FileName = skill.Slug + "-" + version.Version + ".zip" };
            return resp;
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

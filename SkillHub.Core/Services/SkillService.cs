using System;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;

namespace SkillHub.Core.Services
{
    /// <summary>Skill 服务：上传路由（白名单/上级审核/平台审核）+ 审核动作 + 版本管理。</summary>
    public class SkillService
    {
        private readonly ISkillRepository _skills;
        private readonly IUserRepository _users;
        private readonly IAuditRepository _audit;

        public SkillService(ISkillRepository skills, IUserRepository users, IAuditRepository audit)
        {
            _skills = skills; _users = users; _audit = audit;
        }

        /// <summary>上传（新 skill 或同名版本更新）。返回带 review_mode/status 决策结果。</summary>
        public UploadDecision Upload(SkillUploadInput input)
        {
            // 1) 元数据必需项
            if (string.IsNullOrEmpty(input.Name))
                return UploadDecision.Rejected("缺少 SKILL.md 元数据（name 必填），请补全后重传");
            if (!IsValidVersion(input.Version))
                return UploadDecision.Rejected("版本号非法（只允许字母/数字/点/连字符，如 1.0.0）");

            // 2) 免审白名单判断（review_mode 三态）
            bool whitelisted = _audit.IsWhitelisted(input.UploaderId, input.UploaderDeptId);
            var existing = _skills.GetByName(input.Name);

            string status, mode;
            if (whitelisted)
            {
                status = "approved"; mode = "whitelist";
            }
            else
            {
                var owner = _users.GetById(input.UploaderId);
                bool managerOk = owner != null && owner.ManagerId.HasValue;
                var manager = managerOk ? _users.GetById(owner.ManagerId.Value) : null;
                if (manager != null && manager.Active)
                {
                    status = "pending"; mode = "manager";
                }
                else
                {
                    status = "pending"; mode = "platform";
                }
            }

            int skillId;
            if (existing == null)
            {
                skillId = _skills.CreateSkill(new Skill
                {
                    Name = input.Name,
                    Slug = Slugify(input.Name),
                    Description = input.Description,
                    SourceType = input.SourceType ?? "workbuddy",
                    Visibility = input.Visibility ?? "public",
                    CategoryId = input.CategoryId,
                    OwnerId = input.UploaderId,
                    Status = status,
                    ReviewMode = mode
                });
            }
            else
            {
                if (existing.OwnerId != input.UploaderId)
                    return UploadDecision.Rejected("同名 Skill 已存在且归属他人，请联系管理员");
                skillId = existing.Id;
                _skills.SetStatus(skillId, status);
                _skills.UpdateReviewMode(skillId, mode);
            }

            _skills.AttachVersion(skillId, new SkillVersion
            {
                SkillId = skillId,
                Version = input.Version ?? "0.0.1",
                FilePath = input.StoredPath,
                FileHash = input.FileHash,
                FileSize = input.FileSize,
                Changelog = input.Changelog,
                AuthorId = input.UploaderId
            });

            _audit.Append(input.UploaderId, "upload", "skill", skillId.ToString(),
                "v" + (input.Version ?? "0.0.1") + " mode=" + mode, input.Ip);

            return UploadDecision.Accepted(skillId, status, mode);
        }

        /// <summary>预创建 Skill 占位（拿 skillId 用于落盘目录），文件保存后调 AttachVersion。</summary>
        public UploadDecision CreateOrGetSkill(SkillUploadInput input, out int skillId, out string error)
        {
            error = null;
            skillId = 0;

            if (string.IsNullOrEmpty(input.Name))
            {
                error = "缺少 SKILL.md 元数据（name 必填），请补全后重传";
                return UploadDecision.Rejected(error);
            }
            if (!IsValidVersion(input.Version))
            {
                error = "版本号非法（只允许字母/数字/点/连字符，如 1.0.0）";
                return UploadDecision.Rejected(error);
            }

            bool whitelisted = _audit.IsWhitelisted(input.UploaderId, input.UploaderDeptId);
            var existing = _skills.GetByName(input.Name);

            string status, mode;
            if (whitelisted)
            {
                status = "approved"; mode = "whitelist";
            }
            else
            {
                var owner = _users.GetById(input.UploaderId);
                var manager = (owner != null && owner.ManagerId.HasValue)
                    ? _users.GetById(owner.ManagerId.Value) : null;
                if (manager != null && manager.Active)
                {
                    status = "pending"; mode = "manager";
                }
                else
                {
                    status = "pending"; mode = "platform";
                }
            }

            if (existing == null)
            {
                skillId = _skills.CreateSkill(new Skill
                {
                    Name = input.Name,
                    Slug = Slugify(input.Name),
                    Description = input.Description,
                    SourceType = input.SourceType ?? "workbuddy",
                    Visibility = input.Visibility ?? "public",
                    CategoryId = input.CategoryId,
                    OwnerId = input.UploaderId,
                    Status = status,
                    ReviewMode = mode
                });
            }
            else
            {
                if (existing.OwnerId != input.UploaderId)
                {
                    error = "同名 Skill 已存在且归属他人，请联系管理员";
                    return UploadDecision.Rejected(error);
                }
                skillId = existing.Id;
                _skills.SetStatus(skillId, status);
                _skills.UpdateReviewMode(skillId, mode);
            }
            return UploadDecision.Accepted(skillId, status, mode);
        }

        public void AttachVersion(int skillId, SkillUploadInput input)
        {
            _skills.AttachVersion(skillId, new SkillVersion
            {
                SkillId = skillId,
                Version = input.Version ?? "0.0.1",
                FilePath = input.StoredPath,
                FileHash = input.FileHash,
                FileSize = input.FileSize,
                Changelog = input.Changelog,
                AuthorId = input.UploaderId
            });
            _audit.Append(input.UploaderId, "upload", "skill", skillId.ToString(),
                "v" + (input.Version ?? "0.0.1"), input.Ip);
        }

        /// <summary>审核动作：校验审核人身份（admin 或 manager 模式下任一上级）。</summary>
        public ReviewDecision Review(int skillId, int reviewerId, bool isAdmin, bool approve, string reason, string ip)
        {
            var tasks = _skills.GetReviewTasks(reviewerId, isAdmin);
            if (tasks.Find(t => t.skill_id == skillId) == null)
            {
                // 非本人待办：可能是 admin 或越权，调用方先做 RBAC 再进来
                return ReviewDecision.Denied("该 Skill 不在你的审核范围");
            }
            _skills.SetStatus(skillId, approve ? "approved" : "rejected");
            _audit.Append(reviewerId, approve ? "approve" : "reject", "skill", skillId.ToString(), reason, ip);
            return ReviewDecision.Accepted();
        }

        /// <summary>版本号白名单校验（该值用于拼接落盘文件名，必须严格校验防路径穿越）。</summary>
        private static bool IsValidVersion(string version)
        {
            if (string.IsNullOrEmpty(version)) return false;
            if (version.Length > 32) return false;
            foreach (var c in version)
                if (!char.IsLetterOrDigit(c) && c != '.' && c != '-') return false;
            return true;
        }

        public static string Slugify(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
                else if (c == ' ' || c == '_' || c == '-') sb.Append('-');
            }
            var s = sb.ToString().Trim('-');
            return s.Length == 0 ? Guid.NewGuid().ToString("N").Substring(0, 8) : s;
        }
    }

    public class SkillUploadInput
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string SourceType { get; set; }
        public string Visibility { get; set; }
        public int? CategoryId { get; set; }
        public int UploaderId { get; set; }
        public int? UploaderDeptId { get; set; }
        public string StoredPath { get; set; }
        public string FileHash { get; set; }
        public long FileSize { get; set; }
        public string Changelog { get; set; }
        public string Ip { get; set; }
    }

    public class UploadDecision
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public int SkillId { get; set; }
        public string Status { get; set; }
        public string ReviewMode { get; set; }
        public static UploadDecision Rejected(string e) { return new UploadDecision { Error = e }; }
        public static UploadDecision Accepted(int id, string status, string mode)
        { return new UploadDecision { Ok = true, SkillId = id, Status = status, ReviewMode = mode }; }
    }

    public class ReviewDecision
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public static ReviewDecision Accepted() { return new ReviewDecision { Ok = true }; }
        public static ReviewDecision Denied(string e) { return new ReviewDecision { Error = e }; }
    }
}

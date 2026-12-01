using System;
using Newtonsoft.Json;

namespace SkillHub.Core.Models
{
    // ===== 实体（与 schema.sql 0001_init.sql 对齐；JSON 契约固定为 snake_case）=====

    /// <summary>用户实体。JSON 契约：camelCase（前端读 displayName）；password_hash 不外泄。</summary>
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string EmployeeNo { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string PasswordHash { get; set; }
        public string DisplayName { get; set; }
        public string Role { get; set; }             // employee / reviewer / admin
        public int? DepartmentId { get; set; }
        public int? ManagerId { get; set; }
        public bool MustChangePassword { get; set; }
        public bool Active { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public int FailedLoginCount { get; set; }    // 防爆破锁定用
        public DateTime? LockedUntil { get; set; }
    }

    public class Department
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int? ParentId { get; set; }
        public int? ManagerId { get; set; }
    }

    public class Skill
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Slug { get; set; }
        public string Description { get; set; }
        [JsonProperty("source_type")]
        public string SourceType { get; set; }       // workbuddy / generic / ...
        public string Visibility { get; set; }       // public / department / private
        [JsonProperty("category_id")]
        public int? CategoryId { get; set; }
        [JsonProperty("owner_id")]
        public int OwnerId { get; set; }
        public string Status { get; set; }            // pending / approved / rejected / offline
        [JsonProperty("review_mode")]
        public string ReviewMode { get; set; }        // platform / manager / whitelist
        [JsonProperty("latest_version_id")]
        public int? LatestVersionId { get; set; }
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }
        [JsonProperty("updated_at")]
        public DateTime? UpdatedAt { get; set; }
    }

    public class SkillVersion
    {
        public int Id { get; set; }
        [JsonProperty("skill_id")]
        public int SkillId { get; set; }
        public string Version { get; set; }
        [JsonProperty("file_path")]
        public string FilePath { get; set; }
        [JsonProperty("file_hash")]
        public string FileHash { get; set; }
        [JsonProperty("file_size")]
        public long FileSize { get; set; }
        public string Changelog { get; set; }
        [JsonProperty("author_id")]
        public int AuthorId { get; set; }
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }
    }

    public class RefreshToken
    {
        public long Id { get; set; }
        public int UserId { get; set; }
        public string TokenHash { get; set; }
        public string Jti { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AuditLog
    {
        public long Id { get; set; }
        [JsonProperty("user_id")]
        public int? UserId { get; set; }
        public string Action { get; set; }
        [JsonProperty("target_type")]
        public string TargetType { get; set; }
        [JsonProperty("target_id")]
        public string TargetId { get; set; }
        public string Detail { get; set; }
        public string Ip { get; set; }
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }
    }

    public class WhitelistEntry
    {
        public int Id { get; set; }
        public string TargetType { get; set; }        // user / department
        public int TargetId { get; set; }
        public string Reason { get; set; }
        public int GrantedBy { get; set; }
        public DateTime GrantedAt { get; set; }
    }
}

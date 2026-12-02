using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SkillHub.Core.Models
{
    // ===== DTO（API 层数据契约）=====

    public class SkillQuery
    {
        public string Keyword { get; set; }
        public int? CategoryId { get; set; }
        public string SourceType { get; set; }
        public string SortBy { get; set; } = "updated";     // updated / downloads / rating
        public bool Desc { get; set; } = true;
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        // 由服务端注入（防止伪造）
        public int UserId { get; set; }
        public int? DepartmentId { get; set; }
        // 仅看我的（我的技能页）
        public bool Mine { get; set; }
        // v1.2：按标签过滤
        public string Tag { get; set; }
        // v1.2：只看收藏的
        public bool Favorite { get; set; }
    }

    public class SkillListItem : Skill
    {
        [JsonProperty("owner_name")]
        public string owner_name { get; set; }
        [JsonProperty("download_count")]
        public long download_count { get; set; }
        [JsonProperty("avg_rating")]
        public double? avg_rating { get; set; }
        // v1.2：当前用户是否已收藏（列表星标态）
        [JsonProperty("is_favorited")]
        public bool is_favorited { get; set; }
        // v1.2：标签（逗号拼接字符串，前端 split(',')；null 为无标签）
        [JsonProperty("tags")]
        public string tags { get; set; }
    }

    public class ReviewTask
    {
        [JsonProperty("skill_id")]
        public int skill_id { get; set; }
        public string name { get; set; }
        [JsonProperty("review_mode")]
        public string review_mode { get; set; }
        public string status { get; set; }
        [JsonProperty("owner_name")]
        public string owner_name { get; set; }
    }

    public class AuditQuery
    {
        public int? UserId { get; set; }
        public string Action { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    /// <summary>技能评分（1-5 星）+ 评论。</summary>
    public class SkillReviewDto
    {
        public int id { get; set; }
        [JsonProperty("skill_id")]
        public int skill_id { get; set; }
        public int user_id { get; set; }
        [JsonProperty("user_name")]
        public string user_name { get; set; }
        public int rating { get; set; }
        public string comment { get; set; }
        [JsonProperty("created_at")]
        public DateTime created_at { get; set; }
    }

    /// <summary>仪表盘统计。</summary>
    public class StatsDto
    {
        public int total_skills { get; set; }
        public int pending_skills { get; set; }
        public int approved_skills { get; set; }
        public int total_users { get; set; }
        public long total_downloads { get; set; }
        public int total_reviews { get; set; }
    }

    /// <summary>热门/最近条目（仪表盘）。</summary>
    public class TrendItem
    {
        public int id { get; set; }
        public string name { get; set; }
        [JsonProperty("owner_name")]
        public string owner_name { get; set; }
        public long download_count { get; set; }
        [JsonProperty("avg_rating")]
        public double? avg_rating { get; set; }
        [JsonProperty("updated_at")]
        public DateTime? updated_at { get; set; }
    }

    /// <summary>分类。</summary>
    public class CategoryDto
    {
        public int id { get; set; }
        public string name { get; set; }
        public int skill_count { get; set; }
    }

    /// <summary>白名单条目（管理页）。</summary>
    public class WhitelistItem
    {
        public int id { get; set; }
        [JsonProperty("target_type")]
        public string target_type { get; set; }
        public int target_id { get; set; }
        [JsonProperty("target_name")]
        public string target_name { get; set; }
        public string reason { get; set; }
        [JsonProperty("granted_by")]
        public int granted_by { get; set; }
        [JsonProperty("granted_by_name")]
        public string granted_by_name { get; set; }
        [JsonProperty("granted_at")]
        public DateTime granted_at { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; }
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    // ===== v1.2：收藏 / 通知 / 标签云 / 相关推荐 =====

    /// <summary>站内通知。</summary>
    public class NotificationDto
    {
        public long id { get; set; }
        [JsonProperty("user_id")]
        public int user_id { get; set; }
        public string type { get; set; }
        public string title { get; set; }
        public string content { get; set; }
        [JsonProperty("skill_id")]
        public int? skill_id { get; set; }
        [JsonProperty("is_read")]
        public bool is_read { get; set; }
        [JsonProperty("created_at")]
        public DateTime created_at { get; set; }
    }

    /// <summary>标签云条目。</summary>
    public class TagCloudItem
    {
        public string tag { get; set; }
        public int count { get; set; }
    }

    /// <summary>未读通知数（header 铃铛角标）。</summary>
    public class UnreadCountDto
    {
        public int count { get; set; }
    }
}

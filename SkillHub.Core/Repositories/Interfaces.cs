using System;
using System.Collections.Generic;
using SkillHub.Core.Models;

namespace SkillHub.Core.Repositories
{
    /// <summary>用户仓储契约（Core 层定义，Data 层实现——依赖倒置）。</summary>
    public interface IUserRepository
    {
        User GetByUsername(string username);
        User GetById(int id);
        void MarkLoginSuccess(int userId);
        void MarkLoginFailure(int userId, int failCount, DateTime? lockedUntil);
        void UpdatePassword(int userId, string passwordHash, bool mustChange);
        int Create(User user);
        void BatchSetActive(int userId, bool active);
        void UpdateRole(int userId, string role);
    }

    /// <summary>Skill 仓储契约。</summary>
    public interface ISkillRepository
    {
        PagedResult<SkillListItem> Search(SkillQuery q);
        Skill GetForView(int skillId, int userId, int? userDept);
        List<SkillVersion> GetVersions(int skillId);
        SkillVersion GetVersion(int skillId, int versionId);
        Skill GetByName(string name);
        List<ReviewTask> GetReviewTasks(int reviewerId, bool isAdmin);
        int CreateSkill(Skill skill);
        void AttachVersion(int skillId, SkillVersion v);
        void SetStatus(int skillId, string status);
        void UpdateReviewMode(int skillId, string mode);
        // ===== v1.1 增补：评分 / 统计 / 分类 / 热门 =====
        List<SkillReviewDto> GetReviews(int skillId);
        void UpsertReview(int skillId, int userId, int rating, string comment);
        StatsDto GetStats();
        List<TrendItem> GetTrending(string kind, int top);
        List<CategoryDto> GetCategories();
    }

    /// <summary>审计 / 白名单 / refresh token 仓储契约。</summary>
    public interface IAuditRepository
    {
        void Append(int? userId, string action, string targetType, string targetId, string detail, string ip);
        PagedResult<AuditLog> Query(AuditQuery q);
        bool IsWhitelisted(int userId, int? departmentId);
        void AddWhitelist(string targetType, int targetId, string reason, int grantedBy);
        void RemoveWhitelist(string targetType, int targetId);
        void SaveRefreshToken(int userId, string tokenHash, string jti, DateTime expiresAt);
        RefreshToken FindValidRefreshToken(string tokenHash);
        void RevokeRefreshToken(long id);
        void RevokeAllForUser(int userId);
        void LogDownload(int skillId, int versionId, int userId, string ip);
        List<WhitelistItem> GetWhitelist();
    }
}

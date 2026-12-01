using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Dapper;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;

namespace SkillHub.Data.Repositories
{
    /// <summary>Skill 仓储：可见性过滤 / 上下级审核 / 白名单 / 版本。</summary>
    public class SkillRepository : ISkillRepository
    {
        private readonly string _conn;

        public SkillRepository(string conn) { _conn = conn; }

        // ---------- 查询 ----------

        /// <summary>
        /// 列表/搜索：统一可见性过滤（PRD F-34）。
        /// 规则：owner 本人恒可见（含 pending）；他人仅 approved 且（public 或同部门 department）。
        /// </summary>
        public PagedResult<SkillListItem> Search(SkillQuery q)
        {
            using (IDbConnection db = new SqlConnection(_conn))
            {
                var where = new List<string> { @"(s.owner_id = @UserId
    OR (s.status = 'approved'
        AND (s.visibility = 'public'
             OR (s.visibility = 'department' AND s.owner_id IN (
                    SELECT id FROM users WHERE department_id = @DepartmentId)))))" };
                // 我的技能页：只看自己上传的（含各状态）
                if (q.Mine) where.Add("s.owner_id = @UserId");
                if (!string.IsNullOrWhiteSpace(q.Keyword))
                    where.Add(@"(s.name LIKE '%' + @kw + '%'
    OR s.description LIKE '%' + @kw + '%'
    OR EXISTS (SELECT 1 FROM skill_tags t WHERE t.skill_id = s.id AND t.tag LIKE '%' + @kw + '%'))");
                if (q.CategoryId.HasValue) where.Add("s.category_id = @CategoryId");
                if (!string.IsNullOrEmpty(q.SourceType)) where.Add("s.source_type = @SourceType");

                var whereSql = string.Join(" AND ", where);
                var orderBy = q.SortBy == "downloads" ? "download_count" 
                            : q.SortBy == "rating" ? "avg_rating" 
                            : "s.updated_at";
                var dir = q.Desc ? "DESC" : "ASC";

                var p = new DynamicParameters();
                p.Add("UserId", q.UserId);
                p.Add("DepartmentId", q.DepartmentId ?? (int?)null);
                p.Add("kw", q.Keyword);
                p.Add("CategoryId", q.CategoryId);
                p.Add("SourceType", q.SourceType);
                p.Add("offset", (q.Page - 1) * q.PageSize);
                p.Add("size", q.PageSize);

                var sql = $@"
SELECT s.*, u.display_name AS owner_name,
       (SELECT COUNT(*) FROM download_logs d WHERE d.skill_id = s.id) AS download_count,
       (SELECT AVG(CAST(r.rating AS FLOAT)) FROM reviews r WHERE r.skill_id = s.id) AS avg_rating
  FROM skills s JOIN users u ON u.id = s.owner_id
 WHERE {whereSql}
 ORDER BY {orderBy} {dir}
 OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY;

SELECT COUNT(*) FROM skills s WHERE {whereSql};";

                using (
                    var multi = db.QueryMultiple(sql, p))
                {
                    var items = multi.Read<SkillListItem>().ToList();
                    var total = multi.ReadFirst<int>();
                    return new PagedResult<SkillListItem> { Items = items, Total = total, Page = q.Page, PageSize = q.PageSize };
                }
            }
        }

        /// <summary>详情访问校验：owner 恒可见；他人需 approved + 可见性允许。</summary>
        public Skill GetForView(int skillId, int userId, int? userDept)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.QueryFirstOrDefault<Skill>(@"
SELECT * FROM skills
 WHERE id = @skillId
   AND (owner_id = @userId
        OR (status = 'approved'
            AND (visibility = 'public'
                 OR (visibility = 'department' AND owner_id IN
                     (SELECT id FROM users WHERE department_id = @userDept)))))",
                    new { skillId, userId, userDept });
        }

        public List<SkillVersion> GetVersions(int skillId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<SkillVersion>(
                    "SELECT * FROM skill_versions WHERE skill_id = @skillId ORDER BY id DESC",
                    new { skillId }).ToList();
        }

        public SkillVersion GetVersion(int skillId, int versionId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.QueryFirstOrDefault<SkillVersion>(
                    "SELECT * FROM skill_versions WHERE skill_id = @skillId AND id = @versionId",
                    new { skillId, versionId });
        }

        public Skill GetByName(string name)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.QueryFirstOrDefault<Skill>(
                    "SELECT * FROM skills WHERE name = @name", new { name });
        }

        /// <summary>审核待办：platform 模式全部 + manager 模式本人下属。</summary>
        public List<ReviewTask> GetReviewTasks(int reviewerId, bool isAdmin)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<ReviewTask>(@"
SELECT s.id AS skill_id, s.name, s.review_mode, s.status, u.display_name AS owner_name
  FROM skills s JOIN users u ON u.id = s.owner_id
 WHERE s.status = 'pending'
   AND (@isAdmin = 1 OR s.review_mode = 'manager' AND EXISTS (
        SELECT 1 FROM users mu WHERE mu.id = s.owner_id AND mu.manager_id = @reviewerId))",
                    new { reviewerId, isAdmin }).ToList();
        }

        // ---------- 写入 ----------

        public int CreateSkill(Skill skill)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.ExecuteScalar<int>(@"
INSERT INTO skills (name, slug, description, source_type, visibility, category_id, owner_id, status, review_mode)
VALUES (@Name, @Slug, @Description, @SourceType, @Visibility, @CategoryId, @OwnerId, @Status, @ReviewMode);
SELECT CAST(SCOPE_IDENTITY() AS INT);", skill);
        }

        public void AttachVersion(int skillId, SkillVersion v)
        {
            using (IDbConnection db = new SqlConnection(_conn))
            {
                db.Open();   // BeginTransaction 前必须显式打开连接
                using (var tx = db.BeginTransaction())
                {
                    db.Execute(@"
INSERT INTO skill_versions (skill_id, version, file_path, file_hash, file_size, changelog, author_id)
VALUES (@SkillId, @Version, @FilePath, @FileHash, @FileSize, @Changelog, @AuthorId);",
                        new { SkillId = skillId, v.Version, v.FilePath, v.FileHash, v.FileSize, v.Changelog, v.AuthorId }, tx);
                    db.Execute("UPDATE skills SET latest_version_id = (SELECT MAX(id) FROM skill_versions WHERE skill_id = @skillId), updated_at = GETDATE() WHERE id = @skillId",
                        new { skillId }, tx);
                    tx.Commit();
                }
            }
        }

        public void SetStatus(int skillId, string status)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute("UPDATE skills SET status = @status, updated_at = GETDATE() WHERE id = @skillId",
                    new { skillId, status });
        }

        public void UpdateReviewMode(int skillId, string mode)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute("UPDATE skills SET review_mode = @mode WHERE id = @skillId",
                    new { skillId, mode });
        }

        // ---------- v1.1：评分 / 统计 / 分类 / 热门 ----------

        /// <summary>某技能的全部评价（含评价人姓名，按时间倒序）。</summary>
        public List<SkillReviewDto> GetReviews(int skillId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<SkillReviewDto>(@"
SELECT r.id, r.skill_id, r.user_id, u.display_name AS user_name,
       r.rating, r.comment, r.created_at
  FROM reviews r JOIN users u ON u.id = r.user_id
 WHERE r.skill_id = @skillId
 ORDER BY r.created_at DESC",
                    new { skillId }).ToList();
        }

        /// <summary>提交/更新评价（同一用户对同一技能仅一条，UPSERT）。</summary>
        public void UpsertReview(int skillId, int userId, int rating, string comment)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute(@"
MERGE reviews AS target
USING (SELECT @skillId AS skill_id, @userId AS user_id) AS src
   ON target.skill_id = src.skill_id AND target.user_id = src.user_id
WHEN MATCHED THEN
    UPDATE SET rating = @rating, comment = @comment, created_at = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (skill_id, user_id, rating, comment) VALUES (@skillId, @userId, @rating, @comment);",
                    new { skillId, userId, rating, comment });
        }

        /// <summary>仪表盘统计（全站口径）。</summary>
        public StatsDto GetStats()
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.QueryFirstOrDefault<StatsDto>(@"
SELECT
    (SELECT COUNT(*) FROM skills)                                          AS total_skills,
    (SELECT COUNT(*) FROM skills WHERE status = 'pending')                 AS pending_skills,
    (SELECT COUNT(*) FROM skills WHERE status = 'approved')               AS approved_skills,
    (SELECT COUNT(*) FROM users WHERE active = 1)                         AS total_users,
    (SELECT COUNT(*) FROM download_logs)                                  AS total_downloads,
    (SELECT COUNT(*) FROM reviews)                                        AS total_reviews");
        }

        /// <summary>热门（downloads）/ 最近更新（recent）。</summary>
        public List<TrendItem> GetTrending(string kind, int top)
        {
            var statusFilter = " WHERE s.status = 'approved'";
            var order = kind == "downloads"
                ? "ORDER BY download_count DESC, s.updated_at DESC"
                : "ORDER BY s.updated_at DESC";
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<TrendItem>($@"
SELECT s.id, s.name, u.display_name AS owner_name,
       (SELECT COUNT(*) FROM download_logs d WHERE d.skill_id = s.id) AS download_count,
       (SELECT AVG(CAST(r.rating AS FLOAT)) FROM reviews r WHERE r.skill_id = s.id) AS avg_rating,
       s.updated_at
  FROM skills s JOIN users u ON u.id = s.owner_id
{statusFilter}
 {order}
 OFFSET 0 ROWS FETCH NEXT @top ROWS ONLY",
                    new { top }).ToList();
        }

        /// <summary>分类列表（含各分类可见技能计数，管理端维护用）。</summary>
        public List<CategoryDto> GetCategories()
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<CategoryDto>(@"
SELECT c.id, c.name,
       (SELECT COUNT(*) FROM skills s
         WHERE s.category_id = c.id AND s.status = 'approved') AS skill_count
  FROM categories c
 ORDER BY c.sort_order, c.id").ToList();
        }
    }
}

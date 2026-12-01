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
    /// <summary>审计 / 白名单 / refresh token 仓储。</summary>
    public class AuditRepository : IAuditRepository
    {
        private readonly string _conn;

        public AuditRepository(string conn) { _conn = conn; }

        // ---------- 审计（只追加 + 查询，无 UPDATE/DELETE）----------
        public void Append(int? userId, string action, string targetType, string targetId, string detail, string ip)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute(@"
INSERT INTO audit_logs (user_id, action, target_type, target_id, detail, ip)
VALUES (@userId, @action, @targetType, @targetId, @detail, @ip)",
                    new { userId, action, targetType, targetId, detail, ip });
        }

        public PagedResult<AuditLog> Query(AuditQuery q)
        {
            using (IDbConnection db = new SqlConnection(_conn))
            {
                var where = new List<string> { "1 = 1" };
                // 注意：Web API [FromUri] 对 URI 中缺失的 string 属性绑定 "" 而非 null，
                // 必须用 IsNullOrEmpty 判断，否则拼出 action = '' 永远匹配 0 行
                if (q.UserId.HasValue) where.Add("user_id = @UserId");
                if (!string.IsNullOrEmpty(q.Action)) where.Add("action = @Action");
                if (q.From.HasValue) where.Add("created_at >= @From");
                if (q.To.HasValue) where.Add("created_at < @To");
                var whereSql = string.Join(" AND ", where);

                var p = new DynamicParameters();
                p.Add("UserId", q.UserId);
                p.Add("Action", q.Action);
                p.Add("From", q.From);
                p.Add("To", q.To);
                p.Add("offset", (q.Page - 1) * q.PageSize);
                p.Add("size", q.PageSize);

                using (var multi = db.QueryMultiple($@"
SELECT * FROM audit_logs WHERE {whereSql} ORDER BY id DESC OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY;
SELECT COUNT(*) FROM audit_logs WHERE {whereSql};", p))
                {
                    return new PagedResult<AuditLog>
                    {
                        Items = multi.Read<AuditLog>().ToList(),
                        Total = multi.ReadFirst<int>(),
                        Page = q.Page,
                        PageSize = q.PageSize
                    };
                }
            }
        }

        // ---------- 免审白名单 ----------
        public bool IsWhitelisted(int userId, int? departmentId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.ExecuteScalar<int>(@"
SELECT COUNT(*) FROM whitelist
 WHERE (target_type = 'user' AND target_id = @userId)
    OR (target_type = 'department' AND target_id = @departmentId)",
                    new { userId, departmentId }) > 0;
        }

        public void AddWhitelist(string targetType, int targetId, string reason, int grantedBy)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute(@"
IF NOT EXISTS (SELECT 1 FROM whitelist WHERE target_type = @targetType AND target_id = @targetId)
    INSERT INTO whitelist (target_type, target_id, reason, granted_by) VALUES (@targetType, @targetId, @reason, @grantedBy)",
                    new { targetType, targetId, reason, grantedBy });
        }

        public void RemoveWhitelist(string targetType, int targetId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute("DELETE FROM whitelist WHERE target_type = @targetType AND target_id = @targetId",
                    new { targetType, targetId });
        }

        /// <summary>白名单列表（联表显示目标与授权人姓名，管理页用）。</summary>
        public List<WhitelistItem> GetWhitelist()
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<WhitelistItem>(@"
SELECT w.id, w.target_type, w.target_id, w.reason, w.granted_by, w.granted_at,
       CASE w.target_type
            WHEN 'user'       THEN (SELECT display_name FROM users WHERE id = w.target_id)
            WHEN 'department' THEN (SELECT name FROM departments WHERE id = w.target_id)
       END AS target_name,
       (SELECT display_name FROM users WHERE id = w.granted_by) AS granted_by_name
  FROM whitelist w
 ORDER BY w.granted_at DESC").ToList();
        }

        // ---------- Refresh Token（哈希存储 / 轮换 / 撤销）----------
        public void SaveRefreshToken(int userId, string tokenHash, string jti, DateTime expiresAt)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute(@"
INSERT INTO refresh_tokens (user_id, token_hash, jti, expires_at) VALUES (@userId, @tokenHash, @jti, @expiresAt)",
                    new { userId, tokenHash, jti, expiresAt });
        }

        public RefreshToken FindValidRefreshToken(string tokenHash)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.QueryFirstOrDefault<RefreshToken>(@"
SELECT * FROM refresh_tokens
 WHERE token_hash = @tokenHash AND revoked_at IS NULL AND expires_at > GETDATE()",
                    new { tokenHash });
        }

        /// <summary>轮换：旧的作废（防重放）。</summary>
        public void RevokeRefreshToken(long id)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute("UPDATE refresh_tokens SET revoked_at = GETDATE() WHERE id = @id", new { id });
        }

        public void RevokeAllForUser(int userId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute("UPDATE refresh_tokens SET revoked_at = GETDATE() WHERE user_id = @userId", new { userId });
        }

        // ---------- 下载计数 ----------
        public void LogDownload(int skillId, int versionId, int userId, string ip)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                db.Execute(@"
INSERT INTO download_logs (skill_id, version_id, user_id, ip) VALUES (@skillId, @versionId, @userId, @ip)",
                    new { skillId, versionId, userId, ip });
        }
    }
}

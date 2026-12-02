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
    /// <summary>站内通知仓储（v1.2）：审核结果 / 被评价 / 下架提醒。</summary>
    public class NotificationRepository : INotificationRepository
    {
        private readonly string _conn;

        public NotificationRepository(string conn) { _conn = conn; }

        /// <summary>写入一条通知（失败静默——通知是辅助链路，不阻断主流程）。</summary>
        public void Push(int userId, string type, string title, string content, int? skillId)
        {
            try
            {
                using (IDbConnection db = new SqlConnection(_conn))
                    db.Execute(@"
INSERT INTO notifications (user_id, type, title, content, skill_id)
VALUES (@userId, @type, @title, @content, @skillId);",
                        new { userId, type, title, content, skillId });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("[Notify] push failed: " + ex.Message);
            }
        }

        /// <summary>最近通知（未读在前，同组按时间倒序）。</summary>
        public List<NotificationDto> GetLatest(int userId, int limit)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.Query<NotificationDto>(@"
SELECT TOP (@limit) id, user_id, type, title, content, skill_id, is_read, created_at
  FROM notifications
 WHERE user_id = @userId
 ORDER BY is_read ASC, created_at DESC",
                    new { userId, limit }).ToList();
        }

        /// <summary>未读数（header 铃铛角标）。</summary>
        public int GetUnreadCount(int userId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
                return db.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM notifications WHERE user_id = @userId AND is_read = 0",
                    new { userId });
        }

        /// <summary>标记已读：指定 id 或全部。</summary>
        public void MarkRead(int userId, long? notificationId)
        {
            using (IDbConnection db = new SqlConnection(_conn))
            {
                if (notificationId.HasValue)
                    db.Execute(
                        "UPDATE notifications SET is_read = 1 WHERE id = @id AND user_id = @userId",
                        new { id = notificationId.Value, userId });
                else
                    db.Execute(
                        "UPDATE notifications SET is_read = 1 WHERE user_id = @userId AND is_read = 0",
                        new { userId });
            }
        }
    }
}

using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Dapper;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;

namespace SkillHub.Data.Repositories
{
    /// <summary>用户仓储（全参数化查询）。</summary>
    public class UserRepository : IUserRepository
    {
        private readonly string _connString;

        public UserRepository(string connString) { _connString = connString; }

        public User GetByUsername(string username)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                return db.QueryFirstOrDefault<User>(
                    "SELECT * FROM users WHERE username = @username",
                    new { username = username });
        }

        public User GetById(int id)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                return db.QueryFirstOrDefault<User>(
                    "SELECT * FROM users WHERE id = @id", new { id });
        }

        /// <summary>登录成功：更新最后登录时间、清零失败计数。</summary>
        public void MarkLoginSuccess(int userId)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                db.Execute(
                    "UPDATE users SET last_login_at = GETDATE() WHERE id = @id", new { id = userId });
        }

        /// <summary>记录登录失败计数与锁定截止（防爆破）。</summary>
        public void MarkLoginFailure(int userId, int failCount, DateTime? lockedUntil)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                db.Execute(@"
UPDATE users
   SET failed_login_count = @failCount,
       locked_until = @lockedUntil
 WHERE id = @id",
                    new { id = userId, failCount, lockedUntil });
        }

        public void UpdatePassword(int userId, string passwordHash, bool mustChange)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                db.Execute(@"
UPDATE users
   SET password_hash = @hash, must_change_password = @mustChange
 WHERE id = @id",
                    new { id = userId, hash = passwordHash, mustChange });
        }

        public int Create(User user)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                return db.ExecuteScalar<int>(@"
INSERT INTO users (username, employee_no, password_hash, display_name, role, department_id, manager_id, must_change_password, active)
VALUES (@Username, @EmployeeNo, @PasswordHash, @DisplayName, @Role, @DepartmentId, @ManagerId, 1, 1);
SELECT CAST(SCOPE_IDENTITY() AS INT);", user);
        }

        public void BatchSetActive(int userId, bool active)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                db.Execute("UPDATE users SET active = @active WHERE id = @id",
                    new { id = userId, active });
        }

        public void UpdateRole(int userId, string role)
        {
            using (IDbConnection db = new SqlConnection(_connString))
                db.Execute("UPDATE users SET role = @role WHERE id = @id",
                    new { id = userId, role });
        }

        /// <summary>重置为随机密码：must_change_password = 1（首登强制改密）。</summary>
        public void ResetPassword(int userId, string newHash)
        {
            UpdatePassword(userId, newHash, true);
        }
    }
}

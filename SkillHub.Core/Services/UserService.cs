using System.Collections.Generic;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;
using SkillHub.Core.Security;

namespace SkillHub.Core.Services
{
    /// <summary>管理员用户服务：批量建号（随机密码一次性返回）/ 角色管理。</summary>
    public class UserService
    {
        private readonly IUserRepository _users;
        private readonly IAuditRepository _audit;

        public UserService(IUserRepository users, IAuditRepository audit)
        {
            _users = users; _audit = audit;
        }

        /// <summary>批量建号：返回「用户名 → 初始密码」清单（仅此一次，不落库明文）。</summary>
        public List<CreatedAccount> BatchCreate(List<NewAccountRequest> requests, int createdBy)
        {
            var result = new List<CreatedAccount>();
            foreach (var r in requests)
            {
                if (_users.GetByUsername(r.Username) != null)
                {
                    result.Add(new CreatedAccount { Username = r.Username, Error = "用户名已存在" });
                    continue;
                }
                var password = SecureRandom.GeneratePassword();
                var user = new User
                {
                    Username = r.Username,
                    EmployeeNo = r.EmployeeNo,
                    PasswordHash = PasswordHasher.Hash(password),
                    DisplayName = r.DisplayName,
                    Role = string.IsNullOrEmpty(r.Role) ? "employee" : r.Role,
                    DepartmentId = r.DepartmentId,
                    ManagerId = r.ManagerId,
                    MustChangePassword = true,
                    Active = true
                };
                user.Id = _users.Create(user);
                _audit.Append(createdBy, "user_created", "user", r.Username, "批量建号", null);
                result.Add(new CreatedAccount { Username = r.Username, InitialPassword = password });
            }
            return result;
        }
    }

    public class NewAccountRequest
    {
        public string Username { get; set; }
        public string EmployeeNo { get; set; }
        public string DisplayName { get; set; }
        public string Role { get; set; }
        public int? DepartmentId { get; set; }
        public int? ManagerId { get; set; }
    }

    public class CreatedAccount
    {
        public string Username { get; set; }
        public string InitialPassword { get; set; }
        public string Error { get; set; }
    }
}

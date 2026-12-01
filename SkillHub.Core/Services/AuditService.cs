using System;
using System.Collections.Generic;
using SkillHub.Core.Models;
using SkillHub.Core.Repositories;

namespace SkillHub.Core.Services
{
    /// <summary>审计服务：只追加写入 + 查询（防篡改：不暴露 UPDATE/DELETE）。</summary>
    public class AuditService
    {
        private readonly IAuditRepository _repo;

        public AuditService(IAuditRepository repo) { _repo = repo; }

        public void Write(int? userId, string action, string targetType, string targetId, string detail, string ip)
        {
            _repo.Append(userId, action, targetType, targetId, detail, ip);
        }

        public PagedResult<AuditLog> Query(AuditQuery q) { return _repo.Query(q); }
    }

    /// <summary>审核服务：待办列表（admin 全量 + 上级本人下属）。</summary>
    public class ReviewService
    {
        private readonly ISkillRepository _skills;
        private readonly IUserRepository _users;

        public ReviewService(ISkillRepository skills, IUserRepository users)
        {
            _skills = skills; _users = users;
        }

        public List<ReviewTask> MyTasks(int userId, bool isAdmin)
        {
            return _skills.GetReviewTasks(userId, isAdmin);
        }
    }
}

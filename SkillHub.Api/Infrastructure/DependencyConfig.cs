using System;
using System.Configuration;
using SkillHub.Core.Security;
using SkillHub.Core.Services;
using SkillHub.Data.Repositories;
namespace SkillHub.Api.Infrastructure
{
    /// <summary>简易依赖容器（无 IoC 框架，零依赖）：全局单例注册。</summary>
    public static class DependencyConfig
    {
        private static readonly string Conn =
            ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString;

        public static JwtManager Jwt;
        public static AuthService Auth;
        public static UserService Users;
        public static SkillService Skills;
        public static AuditService Audit;
        public static ReviewService Review;
        public static StorageService Storage;
        public static SensitiveScanService Scanner;

        public static void Configure()
        {
            var jwtSecret = ConfigurationManager.AppSettings["JwtSecret"];
            Jwt = new JwtManager(jwtSecret);

            var userRepo = new UserRepository(Conn);
            var skillRepo = new SkillRepository(Conn);
            var auditRepo = new AuditRepository(Conn);

            Auth = new AuthService(userRepo, auditRepo, Jwt);
            Users = new UserService(userRepo, auditRepo);
            Audit = new AuditService(auditRepo);
            Skills = new SkillService(skillRepo, userRepo, auditRepo);
            Review = new ReviewService(skillRepo, userRepo);

            // StorageRoot 支持 %VAR% 环境变量（开发用 %LOCALAPPDATA%，生产直配绝对路径）
            var storageRoot = Environment.ExpandEnvironmentVariables(
                ConfigurationManager.AppSettings["StorageRoot"]);
            Storage = new StorageService(storageRoot);
            Scanner = new SensitiveScanService();
        }

        /// <summary>首次启动：无 admin 账号时创建，随机密码打印到日志（运维手动取）。</summary>
        public static void SeedAdminIfAbsent()
        {
            var userRepo = new UserRepository(Conn);
            if (userRepo.GetByUsername("admin") != null) return;

            var password = SecureRandom.GeneratePassword();
            userRepo.Create(new Core.Models.User
            {
                Username = "admin",
                DisplayName = "系统管理员",
                Role = "admin",
                PasswordHash = PasswordHasher.Hash(password),
                MustChangePassword = true,
                Active = true
            });
            // 打印一次性密码（生产改走安全渠道下发）
            System.Diagnostics.Trace.WriteLine("=== SkillHub 初始 admin 密码（仅显示一次）: " + password);
        }

        /// <summary>离线重置 admin 密码（--reset-admin 参数触发，运维恢复用）。</summary>
        public static void ResetAdminPassword(string newPassword)
        {
            var userRepo = new UserRepository(Conn);
            var admin = userRepo.GetByUsername("admin");
            if (admin == null)
                throw new InvalidOperationException("admin 账号不存在，请先正常启动一次应用让其自动创建");
            userRepo.UpdatePassword(admin.Id, PasswordHasher.Hash(newPassword), true);
        }
    }
}

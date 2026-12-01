using System;
using System.Reflection;
using DbUp;
using DbUp.Engine;

namespace SkillHub.Data
{
    /// <summary>
    /// DbUp 数据库迁移 + Dapper 全局初始化。
    /// 应用启动时自动执行 Scripts\ 下编号脚本（幂等）。
    /// 用法：Migrations.Run(connectionString)（在 Global.asax 启动时调用）。
    /// </summary>
    public static class Migrations
    {
        /// <summary>Dapper 全局初始化：snake_case 列名 → PascalCase 属性映射（password_hash → PasswordHash）。</summary>
        public static void EnsureDapperDefaults()
        {
            Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
        }

        public static bool Run(string connectionString)
        {
            EnsureDapperDefaults();
            var upgrader = DeployChanges.To
                .SqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
                .LogToConsole()
                .Build();

            DatabaseUpgradeResult result = upgrader.PerformUpgrade();
            if (!result.Successful)
            {
                // 抛出让启动失败，避免带病上线
                throw new InvalidOperationException("数据库迁移失败: " + result.Error.Message, result.Error);
            }
            return result.Successful;
        }
    }
}

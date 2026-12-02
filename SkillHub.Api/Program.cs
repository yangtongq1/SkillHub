using System;
using System.Configuration;
using System.IO;
using System.ServiceProcess;
using Microsoft.Owin.Hosting;

namespace SkillHub.Api
{
    /// <summary>
    /// 入口：双模式。
    ///  - 控制台（开发/调试）：SkillHub.Api.exe [port]
    ///  - Windows 服务（生产）：SkillHub.Api.exe --service [port]
    ///    服务名由安装脚本注册为 SkillHubSvc；日志写 bin\skillhub.log。
    /// </summary>
    internal static class Program
    {
        private static string _logPath;
        private static bool _firstLog = true;

        internal static void Log(string msg)
        {
            var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + msg;
            try { Console.WriteLine(line); } catch { }
            try
            {
                if (_firstLog) { File.WriteAllText(_logPath, line + Environment.NewLine); _firstLog = false; }
                else File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch { }
        }

        internal static void Main(string[] args)
        {
            _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "skillhub.log");

            // --reset-admin <pwd>：离线重置 admin 密码（运维恢复用，不启动服务）
            if (args.Length >= 2 && args[0] == "--reset-admin")
            {
                Infrastructure.DependencyConfig.ResetAdminPassword(args[1]);
                Console.WriteLine("admin password has been reset (must_change_password=1).");
                return;
            }

            var serviceMode = false;
            var port = "8090";
            foreach (var a in args)
            {
                if (a == "--service") serviceMode = true;
                else if (int.TryParse(a, out _)) port = a;
            }

            if (serviceMode)
            {
                ServiceBase.Run(new SkillHubService(port));
                return;
            }
            RunConsole(port);
        }

        private static void RunConsole(string port)
        {
            Console.Title = "SkillHub API (self-host)";
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log("FATAL(unhandled): " + e.ExceptionObject);
            try
            {
                StartAndBlock(port, blocking: true);
            }
            catch (Exception ex)
            {
                Log("FATAL: " + ex.GetType().Name + ": " + ex.Message);
                Log(ex.ToString());
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine();
                Console.WriteLine("Press ENTER to close...");
                Console.ResetColor();
                try { Console.ReadLine(); } catch { }
                Environment.Exit(1);
            }
        }

        /// <summary>公共启动逻辑（控制台与服务共用）。blocking=true 时用 ReadLine 等待退出。</summary>
        internal static void StartAndBlock(string port, bool blocking)
        {
            Log("Starting. exe=" + typeof(Program).Assembly.Location);
            Log("User=" + Environment.UserName + " OS=" + Environment.OSVersion + " mode=" + (blocking ? "console" : "service"));

            Log("Configuring dependencies...");
            Infrastructure.DependencyConfig.Configure();

            Log("DbUp migrating...");
            SkillHub.Data.Migrations.Run(
                ConfigurationManager.ConnectionStrings["SkillHub"].ConnectionString);

            Log("Seeding admin if absent...");
            Infrastructure.DependencyConfig.SeedAdminIfAbsent();

            // 生产模式：内嵌直出前端（bin\web）
            Startup.WebRoot = ConfigurationManager.AppSettings["WebRoot"];
            if (string.IsNullOrEmpty(Startup.WebRoot))
                Startup.WebRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "web");
            Log("WebRoot=" + Startup.WebRoot + (Directory.Exists(Startup.WebRoot) ? " (serving)" : " (dev mode: not found)"));

            // 绑定地址：生产（服务模式）加 +:port 全网卡；开发只绑本机回环
            var options = new Microsoft.Owin.Hosting.StartOptions();
            if (blocking)
            {
                options.Urls.Add("http://localhost:" + port + "/");
                options.Urls.Add("http://127.0.0.1:" + port + "/");
            }
            else
            {
                // 服务模式：全网卡（局域网可访问）；需管理员或 URL ACL（安装脚本已处理）
                options.Urls.Add("http://+:" + port + "/");
            }
            Log("Binding " + (blocking ? "localhost+127.0.0.1" : "+(all interfaces)") + ":" + port + " ...");

            var app = WebApp.Start<Startup>(options);
            Log("Backend listening at " + (blocking ? "http://localhost:" : "http://+:") + port + "/");
            Log("Health: http://localhost:" + port + "/api/health/check");

            if (!blocking) return;

            Log("Press ENTER to stop.");
            try { Console.ReadLine(); } catch { }
            Log("ENTER pressed, stopping.");
            app.Dispose();
        }
    }

    /// <summary>Windows 服务宿主：OnStart 起监听，OnStop 优雅退出。</summary>
    internal sealed class SkillHubService : ServiceBase
    {
        private readonly string _port;
        public SkillHubService(string port) { _port = port; ServiceName = "SkillHubSvc"; }

        protected override void OnStart(string[] args)
        {
            try { Program.StartAndBlock(_port, blocking: false); }
            catch (Exception ex)
            {
                try { System.IO.File.AppendAllText(
                    System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "skillhub.log"),
                    DateTime.Now + " SERVICE FATAL: " + ex + Environment.NewLine); } catch { }
                throw;
            }
        }

        protected override void OnStop()
        {
            try { Program.Log("Service stopping."); } catch { }
        }
    }
}

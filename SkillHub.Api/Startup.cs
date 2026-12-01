using System;
using System.IO;
using System.Web.Http;
using Microsoft.Owin.StaticFiles;
using Owin;

namespace SkillHub.Api
{
    /// <summary>
    /// OWIN Self-Host 启动配置（开发自宿主，不依赖 IIS/IIS Express）。
    /// IAppBuilder 定义在 Owin.dll 的 Owin 命名空间（OWIN 规范程序集）。
    /// 生产模式：内嵌 StaticFiles 中间件直出前端 dist（单端口，无需 IIS/Node）。
    /// 开发模式：vite 5173 代理到 API，不装静态中间件。
    /// </summary>
    public class Startup
    {
        public static string WebRoot { get; set; }   // 由 Program 注入；null = 开发模式（不直出静态文件）

        public void Configuration(IAppBuilder appBuilder)
        {
            var config = new HttpConfiguration();
            WebApiConfig.Register(config);
            appBuilder.UseWebApi(config);

            // 生产模式：内嵌前端静态文件 + SPA fallback（/api 之外的 GET 且无扩展名的路径回 index.html）
            if (!string.IsNullOrEmpty(WebRoot) && Directory.Exists(WebRoot))
            {
                var fileServerOptions = new FileServerOptions
                {
                    FileSystem = new Microsoft.Owin.FileSystems.PhysicalFileSystem(WebRoot),
                    EnableDirectoryBrowsing = false,
                    EnableDefaultFiles = true
                };
                appBuilder.UseFileServer(fileServerOptions);

                // SPA fallback：非 /api 且非实体文件的路径 → index.html（前端路由 history 模式）
                appBuilder.Use(async (ctx, next) =>
                {
                    await next();
                    if (ctx.Response.StatusCode == 404
                        && !ctx.Request.Path.Value.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                        && "GET".Equals(ctx.Request.Method, StringComparison.OrdinalIgnoreCase))
                    {
                        ctx.Response.StatusCode = 200;
                        ctx.Response.ContentType = "text/html; charset=utf-8";
                        var index = Path.Combine(WebRoot, "index.html");
                        if (File.Exists(index))
                        {
                            var bytes = File.ReadAllBytes(index);
                            await ctx.Response.Body.WriteAsync(bytes, 0, bytes.Length);
                        }
                    }
                });
            }
        }
    }
}

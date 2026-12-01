using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Web.Http;
using System.Web.Http.ExceptionHandling;
using System.Web.Http.Results;
using Newtonsoft.Json;

namespace SkillHub.Api.Filters
{
    /// <summary>统一异常处理：返回 {code, message, traceId}，不泄露堆栈。</summary>
    public class GlobalExceptionHandler : ExceptionHandler
    {
        public override void Handle(ExceptionHandlerContext context)
        {
            var traceId = context.Request.Properties.ContainsKey("traceId")
                ? context.Request.Properties["traceId"].ToString()
                : Guid.NewGuid().ToString("N").Substring(0, 8);

            var isBiz = context.Exception is SkillHub.Core.Services.StorageException;
            var status = isBiz ? HttpStatusCode.BadRequest : HttpStatusCode.InternalServerError;
            var message = isBiz ? context.Exception.Message : "服务内部错误，请联系管理员";

            var body = JsonConvert.SerializeObject(new
            {
                code = (int)status,
                message,
                traceId
            });

            var resp = new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            resp.Headers.Add("X-Trace-Id", traceId);
            context.Result = new ResponseMessageResult(resp);
        }
    }

    /// <summary>traceId 生成/透传 + 异常日志（写文件，自宿主下 Trace 不进控制台）。</summary>
    public class TraceIdExceptionLogger : ExceptionLogger
    {
        public override void Log(ExceptionLoggerContext context)
        {
            var line = string.Format("[ERROR][{0}] {1} {2}{3}{4}",
                context.Request?.RequestUri, context.Exception.Message,
                Environment.NewLine, context.Exception.StackTrace, Environment.NewLine);
            // 双写：Trace（IIS）+ 文件（自宿主）
            System.Diagnostics.Trace.WriteLine(line);
            try
            {
                var logPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "skillhub-errors.log");
                System.IO.File.AppendAllText(logPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ") + line + Environment.NewLine);
            }
            catch { /* 日志失败不影响响应 */ }
        }
    }
}

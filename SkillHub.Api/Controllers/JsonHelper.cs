using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace SkillHub.Api.Controllers
{
    /// <summary>
    /// 统一 JSON 响应助手：复用 WebApiConfig 配置的序列化设置（camelCase + ISO 日期），
    /// 保证手工构造的 HttpResponseMessage 与框架序列化行为一致。
    /// </summary>
    public static class JsonHelper
    {
        private static readonly Newtonsoft.Json.JsonSerializerSettings Settings =
            new Newtonsoft.Json.JsonSerializerSettings
            {
                ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver(),
                DateFormatHandling = Newtonsoft.Json.DateFormatHandling.IsoDateFormat
            };

        public static HttpResponseMessage Response(int status, object body)
        {
            return new HttpResponseMessage((HttpStatusCode)status)
            {
                Content = new StringContent(
                    Newtonsoft.Json.JsonConvert.SerializeObject(body, Settings),
                    System.Text.Encoding.UTF8, "application/json")
            };
        }
    }
}

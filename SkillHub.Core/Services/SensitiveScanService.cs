using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace SkillHub.Core.Services
{
    /// <summary>敏感信息扫描：高置信硬拦截 / 中置信告警（PRD F-13）。</summary>
    public class SensitiveScanService
    {
        // 高置信：硬拦截
        private static readonly Regex[] BlockPatterns =
        {
            new Regex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----", RegexOptions.Compiled),
            new Regex(@"AKIA[0-9A-Z]{16}", RegexOptions.Compiled),                    // AWS AK
            new Regex(@"(?i)(password|pwd)\s*=\s*['""][^'""<>]{6,}", RegexOptions.Compiled), // 连接串明文密码
        };

        // 中置信：告警
        private static readonly Regex[] WarnPatterns =
        {
            new Regex(@"\b(10|192\.168|172\.(1[6-9]|2\d|3[01]))\.[0-9.]+", RegexOptions.Compiled), // 内网 IP
            new Regex(@"(?i)(token|secret|apikey|api_key)\s*[:=]\s*\S{8,}", RegexOptions.Compiled),
        };

        private const int MaxScanBytes = 20 * 1024 * 1024;  // 单文件扫描上限 20MB

        /// <summary>扫描 zip 全部文本类内容。</summary>
        public ScanResult Scan(Stream zipStream)
        {
            var result = new ScanResult();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Read))
            {
                foreach (var e in zip.Entries)
                {
                    if (e.Length > MaxScanBytes) continue;
                    var ext = Path.GetExtension(e.FullName).ToLowerInvariant();
                    // 只扫文本类文件（避免二进制误报）
                    if (ext != ".md" && ext != ".txt" && ext != ".json" && ext != ".yml"
                        && ext != ".yaml" && ext != ".js" && ext != ".py" && ext != ".ps1"
                        && ext != ".sh" && ext != ".cs" && ext != ".sql" && ext != ".xml"
                        && ext != ".config" && ext != ".ini" && ext != ".env" && ext != ".bat")
                        continue;

                    string text;
                    using (var reader = new StreamReader(e.Open(), Encoding.UTF8, true, 4096, leaveOpen: false))
                        text = reader.ReadToEnd();

                    foreach (var p in BlockPatterns)
                    {
                        var m = p.Match(text);
                        if (m.Success)
                        {
                            result.Blocked = true;
                            result.Findings.Add("[" + e.FullName + "] 疑似敏感凭据（" + m.Value.Substring(0, Math.Min(20, m.Value.Length)) + "...）");
                        }
                    }
                    foreach (var p in WarnPatterns)
                    {
                        var m = p.Match(text);
                        if (m.Success)
                            result.Findings.Add("[警告] [" + e.FullName + "] 疑似敏感信息: " + m.Value.Substring(0, Math.Min(30, m.Value.Length)));
                    }
                }
            }
            return result;
        }
    }

    public class ScanResult
    {
        public bool Blocked { get; set; }
        public List<string> Findings { get; set; } = new List<string>();
        public bool HasWarnings { get { return Findings.Count > 0 && !Blocked; } }
    }
}

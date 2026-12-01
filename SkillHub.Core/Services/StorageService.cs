using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using SkillHub.Core.Models;

namespace SkillHub.Core.Services
{
    /// <summary>
    /// 存储服务：zip 上传安全链（流式落盘 → 路径穿越校验 → 炸弹防护 →
    /// 元数据解析 → SHA-256 → 病毒扫描占位 → 落盘一致性）。
    /// </summary>
    public class StorageService
    {
        private readonly string _root;

        public StorageService(string root)
        {
            _root = root;
            if (!Directory.Exists(root)) Directory.CreateDirectory(root);
        }

        public const long MaxUploadBytes = 50L * 1024 * 1024;   // 50MB
        public const int MaxEntries = 2000;                       // entry 数上限
        public const double MaxCompressionRatio = 100.0;          // 解压比上限

        /// <summary>保存上传 zip（原始包直接归档），返回相对路径 + 哈希。</summary>
        public StoredFile Save(int skillId, string version, Stream zipStream)
        {
            var dir = Path.Combine(_root, skillId.ToString());
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, version + ".zip");

            // 流式落盘 + SHA-256（不整包进内存）
            string hash;
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var sha = SHA256.Create())
            using (var crypto = new CryptoStream(fs, sha, CryptoStreamMode.Write))
            {
                zipStream.CopyTo(crypto);
                crypto.FlushFinalBlock();
                hash = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
            }
            return new StoredFile { RelativePath = GetRelative(path), Hash = hash, Size = new FileInfo(path).Length };
        }

        /// <summary>安全校验 + 元数据提取。任何违规抛 StorageException。</summary>
        public SkillMeta Inspect(Stream zipStream)
        {
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Read))
            {
                if (zip.Entries.Count > MaxEntries)
                    throw new StorageException("压缩包内文件数过多");

                long totalUncompressed = 0;
                long totalCompressed = 0;
                SkillMeta meta = null;

                foreach (var e in zip.Entries)
                {
                    // 路径穿越/绝对路径/盘符校验
                    if (IsUnsafePath(e.FullName))
                        throw new StorageException("检测到不安全路径: " + e.FullName);
                    // 嵌套 zip 拒绝
                    if (e.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                        throw new StorageException("不允许嵌套 zip 包");
                    totalUncompressed += e.Length;
                    totalCompressed += e.CompressedLength;

                    // 元数据解析（SKILL.md，兼容大小写/单层目录）
                    if (meta == null && IsSkillMd(e.FullName))
                    {
                        using (var reader = new StreamReader(e.Open()))
                            meta = SkillMdParser.Parse(reader.ReadToEnd());
                    }
                }

                if (totalCompressed > 0 && (double)totalUncompressed / totalCompressed > MaxCompressionRatio)
                    throw new StorageException("压缩比异常（疑似 zip 炸弹）");
                if (totalUncompressed > MaxUploadBytes)
                    throw new StorageException("解压后超过大小限制");

                return meta ?? new SkillMeta();  // 无 SKILL.md 时调用方要求补全
            }
        }

        private static bool IsUnsafePath(string entryName)
        {
            if (string.IsNullOrEmpty(entryName)) return true;
            var normalized = entryName.Replace('\\', '/');
            if (normalized.Contains("..")) return true;
            if (Path.IsPathRooted(normalized)) return true;
            if (normalized.Length > 1 && normalized[1] == ':') return true;  // 盘符
            return false;
        }

        private static bool IsSkillMd(string name)
        {
            var n = name.Replace('\\', '/');
            return n.Equals("SKILL.md", StringComparison.OrdinalIgnoreCase)
                || n.EndsWith("/SKILL.md", StringComparison.OrdinalIgnoreCase);
        }

        public Stream OpenRead(string relativePath)
        {
            var full = Path.Combine(_root, relativePath);
            // 防路径穿越：确保解析后仍在根目录内
            var rootFull = Path.GetFullPath(_root);
            var fileFull = Path.GetFullPath(full);
            if (!fileFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                throw new StorageException("非法路径");
            return File.OpenRead(fileFull);
        }

        private string GetRelative(string absolute)
        {
            return absolute.Substring(Path.GetFullPath(_root).Length).TrimStart('\\', '/').Replace('\\', '/');
        }
    }

    /// <summary>SKILL.md（YAML frontmatter）解析器，零依赖简易实现。</summary>
    public static class SkillMdParser
    {
        public static SkillMeta Parse(string content)
        {
            var meta = new SkillMeta();
            if (string.IsNullOrEmpty(content)) return meta;
            var lines = content.Replace("\r\n", "\n").Split('\n');
            bool inFront = false;
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd();
                if (line == "---") { inFront = !inFront; if (!inFront && meta.Name != null) break; continue; }
                if (!inFront) continue;
                var idx = line.IndexOf(':');
                if (idx <= 0) continue;
                var key = line.Substring(0, idx).Trim().ToLowerInvariant();
                var value = line.Substring(idx + 1).Trim().Trim('"', '\'');
                switch (key)
                {
                    case "name": meta.Name = value; break;
                    case "description": meta.Description = value; break;
                    case "version": meta.Version = value; break;
                    case "author": meta.Author = value; break;
                }
            }
            return meta;
        }
    }

    public class SkillMeta
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
    }

    public class StoredFile
    {
        public string RelativePath { get; set; }
        public string Hash { get; set; }
        public long Size { get; set; }
    }

    public class StorageException : Exception
    {
        public StorageException(string message) : base(message) { }
    }
}

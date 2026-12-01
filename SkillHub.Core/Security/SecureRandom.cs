using System;
using System.Security.Cryptography;

namespace SkillHub.Core.Security
{
    /// <summary>随机密码/盐生成（CSPRNG）。</summary>
    public static class SecureRandom
    {
        private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const string Lower = "abcdefghijkmnpqrstuvwxyz";
        private const string Digits = "23456789";
        private const string Special = "!@#$%^&*";

        /// <summary>生成 12 位随机密码：保证含大写/小写/数字/特殊字符（易混淆字符已剔除）。</summary>
        public static string GeneratePassword(int length = 12)
        {
            var all = Upper + Lower + Digits + Special;
            var data = new byte[length];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(data);

            var chars = new char[length];
            for (int i = 0; i < length; i++)
                chars[i] = all[data[i] % all.Length];

            // 强制覆盖前 4 位为四类字符，保证复杂度策略
            chars[0] = Upper[data[0] % Upper.Length];
            chars[1] = Lower[data[1] % Lower.Length];
            chars[2] = Digits[data[2] % Digits.Length];
            chars[3] = Special[data[3] % Special.Length];

            // Fisher-Yates 洗牌，避免固定位置
            var shuffle = new byte[length];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(shuffle);
            for (int i = length - 1; i > 0; i--)
            {
                int j = shuffle[i] % (i + 1);
                var t = chars[i]; chars[i] = chars[j]; chars[j] = t;
            }
            return new string(chars);
        }

        /// <summary>生成随机 token（64 字节 base64url）。</summary>
        public static string GenerateToken()
        {
            var bytes = new byte[64];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes)
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}

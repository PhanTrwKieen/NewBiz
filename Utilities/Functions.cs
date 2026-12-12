using System.Security.Cryptography;
using System.Text;

namespace NewBiz.Utilities
{
    public class Functions
    {
        // Hàm mã hóa mật khẩu MD5 chuẩn .NET hiện đại (tương thích 100% dữ liệu cũ)
        public static string MD5Hash(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            byte[] inputBytes = Encoding.UTF8.GetBytes(text);
            byte[] hashBytes = MD5.HashData(inputBytes);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        // Giữ lại để tương thích các hàm kiểm tra cơ bản (nên ưu tiên HttpContext.Session trong Controller)
        public static string USER_NAME = string.Empty;
        public static string EMAIL = string.Empty;

        public static bool IsLogin()
        {
            return !string.IsNullOrEmpty(USER_NAME);
        }
    }
}
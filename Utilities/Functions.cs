using System.Security.Cryptography;
using System.Text;

namespace aznews.Utilities
{
    public class Functions
    {
        // Session Admin
        public static int AdminUserID = 0;
        public static string AdminUserName = string.Empty;
        public static string AdminEmail = string.Empty;

        // Session Teacher (Giáo viên)
        public static int TeacherUserID = 0;
        public static string TeacherUserName = string.Empty;
        public static string TeacherFullName = string.Empty;
        public static string TeacherEmail = string.Empty;

        // Session Student (Học sinh)
        public static int StudentUserID = 0;
        public static string StudentUserName = string.Empty;
        public static string StudentName = string.Empty;
        public static string StudentEmail = string.Empty;

        public static string Message = string.Empty;

        public static string TitleSlugGeneration(string type, string? title, long id)
        {
            return type + "-" + SlugGenerator.SlugGenerator.GenerateSlug(title) + "-" + id.ToString() + ".html";
        }

        public static string getCurrentDate()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        public static string MD5Hash(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            using (MD5 md5 = MD5.Create())
            {
                byte[] result = md5.ComputeHash(Encoding.ASCII.GetBytes(text));
                StringBuilder strBuilder = new StringBuilder();
                for (int i = 0; i < result.Length; i++)
                    strBuilder.Append(result[i].ToString("x2"));
                return strBuilder.ToString();
            }
        }

        public static string MD5Password(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            string str = MD5Hash(text);
            for (int i = 0; i <= 5; i++)
                str = MD5Hash(str + str);
            return str;
        }

        // Kiểm tra đăng nhập Admin
        public static bool IsLogin()
        {
            return AdminUserID > 0 && !string.IsNullOrEmpty(AdminUserName);
        }

        // Kiểm tra đăng nhập Teacher (Giáo viên)
        public static bool IsTeacherLogin()
        {
            return TeacherUserID > 0 && !string.IsNullOrEmpty(TeacherUserName);
        }

        // Kiểm tra đăng nhập Student (Học sinh)
        public static bool IsStudentLogin()
        {
            return StudentUserID > 0 && !string.IsNullOrEmpty(StudentUserName);
        }
    }
}
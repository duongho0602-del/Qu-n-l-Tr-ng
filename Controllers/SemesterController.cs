using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class SemesterController : Controller
    {
        // Lưu học kỳ đang chọn vào Session rồi quay lại trang cũ
        public IActionResult Set(int id, string? returnUrl)
        {
            HttpContext.Session.SetInt32("SemesterID", id);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return Redirect("/");
        }
    }
}
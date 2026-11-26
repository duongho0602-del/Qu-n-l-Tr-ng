using System.Globalization;
using System.Text;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    
    public class SearchController : Controller
    {
        private readonly DataContext _context;
        public SearchController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Suggest(string? q)
        {
            if (!Functions.IsTeacherLogin())
            {
                return Unauthorized();
            }

            var key = Fold(q);
            if (key.Length < 1)
            {
                return Json(new { students = new object[0], classes = new object[0] });
            }

            var today = DateTime.Today.ToString("yyyy-MM-dd");

           
            var classList = _context.SchoolGradeClasses
                .Where(c => c.IsActive)
                .Select(c => new { c.ID, c.ClassName })
                .ToList();

            var classes = classList
                .Where(c => Fold(c.ClassName).Contains(key))
                .Take(5)
                .Select(c => new
                {
                    title = c.ClassName ?? "",
                    sub = "Lớp học",
                    url = Url.Action("Index", "Attendance", new { classId = c.ID, date = today })
                })
                .ToList();

            
            var studentList = _context.Students
                .Where(s => s.IsActive)
                .Select(s => new { s.StudentID, s.FullName, s.StudentCode, s.ClassID })
                .ToList();

            var classNames = classList.ToDictionary(c => c.ID, c => c.ClassName ?? "");

            var students = studentList
                .Where(s => Fold(s.FullName).Contains(key) || Fold(s.StudentCode).Contains(key))
                .OrderBy(s => s.FullName)
                .Take(8)
                .Select(s => new
{
    title = s.FullName ?? s.StudentCode ?? "",
    sub = (s.StudentCode ?? "") +
          (s.ClassID.HasValue && classNames.TryGetValue(s.ClassID.Value, out var cn) ? " · Lớp " + cn : ""),
    url = Url.Action("Index", "Attendance", new { classId = s.ClassID, date = today })
})
                .ToList();

            return Json(new { students, classes });
        }

       
        private static string Fold(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var ch in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString().Replace('đ', 'd').Normalize(NormalizationForm.FormC);
        }
    }
}
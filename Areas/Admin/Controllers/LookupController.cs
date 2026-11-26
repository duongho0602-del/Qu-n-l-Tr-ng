using Microsoft.AspNetCore.Mvc;
using aznews.Models;
using System.Linq;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class LookupController : Controller
    {
        private readonly DataContext _context;

        public LookupController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index(string? targetScope, string? keyword)
        {
            ViewData["TargetScope"] = targetScope ?? "All";
            ViewData["Keyword"] = keyword;

            var results = _context.Notifications.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                results = results.Where(x =>
                    (x.Title != null && x.Title.Contains(keyword)) ||
                    (x.Content != null && x.Content.Contains(keyword)));
            }

            return View(results.OrderByDescending(x => x.CreatedDate).ToList());
        }
    }
}
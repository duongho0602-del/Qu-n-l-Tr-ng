using aznews.Models;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Student.Components
{
    [ViewComponent(Name = "StudentMenu")]
    public class StudentMenuComponent : ViewComponent
    {
        private readonly DataContext _context;

        public StudentMenuComponent(DataContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Sửa lại từ _context.AdminMenus thành _context.StudentMenus (hoặc tên DbSet tương ứng trong DataContext của bạn)
            var mnList = (from mn in _context.StudentMenus
                          where (mn.IsActive == true)
                          select mn).ToList();
            
            return await Task.FromResult((IViewComponentResult)View("Default", mnList));
        }
    }
}

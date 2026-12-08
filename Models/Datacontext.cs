using Microsoft.EntityFrameworkCore;
using aznews.Areas.Admin.Models;
using aznews.Areas.Student.Models;
using aznews.Models;

namespace aznews.Models
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }
     public virtual DbSet<TblAttendance> TblAttendances { get; set; }
        public DbSet<tblMenu> Menus { get; set; }
        public DbSet<AdminMenu> AdminMenus { get; set; }
        public DbSet<tblStudentMenu> StudentMenus { get; set; }
        public DbSet<tblSchoolGradeClass> SchoolGradeClasses { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<TeacherUser> TeacherUsers { get; set; }
        public DbSet<StudentUser> StudentUsers { get; set; }
        public DbSet<tblTimetable> Timetables { get; set; }
        public DbSet<tblSubject> Subjects { get; set; }
        public DbSet<tblStudent> Students { get; set; }
        public DbSet<tblScore> Scores { get; set; }
        public DbSet<tblScoreType> ScoreTypes { get; set; }
        public DbSet<tblSemester> Semesters { get; set; }
        public DbSet<NotificationModel> Notifications { get; set; }
        public DbSet<tblTeacher> Teachers { get; set; }
        public DbSet<TeacherRegistration> TeacherRegistrations { get; set; }
        public DbSet<StudentRegistration> StudentRegistrations { get; set; }

    }
}
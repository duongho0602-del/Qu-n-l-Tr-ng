using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblMenu")]
    public class tblMenu
    {
        [Key]
        public int TeacherMenuID { get; set; }

        public string? ItemName { get; set; }
        public int ItemLevel { get; set; }
        public int ParentLevel { get; set; }

        [Range(0, 999, ErrorMessage = "Thứ tự phải từ 0 đến 999")]
        public int ItemOrder { get; set; }

        public bool? IsActive { get; set; }
        public string? ItemTarget { get; set; }
        public string? AreaName { get; set; }
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? Icon { get; set; }
        public string? IdName { get; set; }
    }
}
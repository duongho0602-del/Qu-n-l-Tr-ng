using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblScoreType")]
    public class tblScoreType
    {
        [Key]
        public int ScoreTypeID { get; set; }
        public string? TypeCode { get; set; }
        public string? TypeName { get; set; }
        public byte Coefficient { get; set; } = 1;
    }
}
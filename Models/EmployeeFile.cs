using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeePersonnelFilePortal.Models
{
    public class EmployeeFile
    {
        [Key]
        public int FileID { get; set; }

        public int EmployeeID { get; set; }  // <-- This was missing or misnamed

        public int DocumentTypeID { get; set; }

        [StringLength(510)]
        public string FilePath { get; set; }

        [StringLength(510)]
        public string FileName { get; set; }

        public DateTime UploadDate { get; set; }

        [StringLength(200)]
        public string UploadedBy { get; set; }

        // Navigation properties (optional for joins/EF)
        [ForeignKey("EmployeeID")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("DocumentTypeID")]
        public virtual DocumentType DocumentType { get; set; }

        public virtual ICollection<FileTag> FileTags { get; set; }
    }
}
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeePersonnelFilePortal.Models
{
    public class FileTag
    {
        [Key]
        public int FileTagId { get; set; }

        [Required]
        public int FileID { get; set; }   // FK to EmployeeFile

        [Required(ErrorMessage = "Tag Label is required")]
        public string TagLabel { get; set; }

        public int StartPage { get; set; }

        public int EndPage { get; set; }

        public DateTime TaggedOn { get; set; } = DateTime.Now;

        [ValidateNever]
        [ForeignKey(nameof(FileID))]
        public virtual EmployeeFile EmployeeFile { get; set; }
        [Required]
        public string TagColor { get; set; } = "#ff9800"; // default orange
    }
}
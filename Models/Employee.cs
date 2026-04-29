using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeePersonnelFilePortal.Models
{
    public partial class Employee
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string FullName { get; set; }
        public string Department { get; set; }
        public string LocationCode { get; set; }

        [ForeignKey("LocationCode")]
        public virtual Location Location { get; set; }  // ✅ Navigation Property

        public virtual ICollection<EmployeeFile> EmployeeFiles { get; set; }
    }
}
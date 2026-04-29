using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeePersonnelFilePortal.Models
{
    public class Location
    {
        [Key]
        public string LocationCode { get; set; }

        [Required]
        public string Division { get; set; }

        [Required]
        public string Region { get; set; }

        [Required]
        public string LocationName { get; set; }

        public virtual ICollection<Employee> Employees { get; set; }
    }
}

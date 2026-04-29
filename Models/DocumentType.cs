using System.Collections.Generic;

namespace EmployeePersonnelFilePortal.Models
{
    public partial class DocumentType
    {
        public int DocumentTypeId { get; set; }
        public string TypeName { get; set; }

        public virtual ICollection<EmployeeFile> EmployeeFiles { get; set; }
    }
}
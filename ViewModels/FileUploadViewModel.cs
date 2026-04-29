using Microsoft.AspNetCore.Http;

namespace EmployeePersonnelFilePortal.ViewModels
{
    public class FileUploadViewModel
    {
        public int EmployeeId { get; set; }
        public int DocumentTypeId { get; set; }
        public IFormFile File { get; set; }
    }
}
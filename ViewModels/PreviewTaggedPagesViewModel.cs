using EmployeePersonnelFilePortal.Models;
using System.Collections.Generic;

namespace EmployeePersonnelFilePortal.ViewModels
{
    public class PreviewTaggedPagesViewModel
    {
        public EmployeeFile File { get; set; }
        public List<TaggedPageViewModel> TaggedPages { get; set; }
        public List<FileTag> FileTags { get; set; }
    }
}
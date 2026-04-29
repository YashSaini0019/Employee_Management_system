using EmployeePersonnelFilePortal.Models;
using System.Collections.Generic;

namespace EmployeePersonnelFilePortal.ViewModels
{
    public class EmployeeFileStatsViewModel
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string FullName { get; set; }
        public string LocationCode { get; set; }
        public string LocationName { get; set; }
        public int UploadedFileCount { get; set; }
        public int TaggedFileCount { get; set; }

        public string Region { get; set; }
    }
}
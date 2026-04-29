using EmployeePersonnelFilePortal.Models;
using System.Collections.Generic;

namespace EmployeePersonnelFilePortal.ViewModels
{
    public class EmployeeFileFilterViewModel
    {
        public string SelectedRegion { get; set; }
        public string SelectedLocationCode { get; set; }
        public string SelectedEmployeeCode { get; set; }

        public List<string> Regions { get; set; } = new();
        public List<Location> Locations { get; set; } = new();
        public List<Employee> Employees { get; set; } = new();

        public List<EmployeeFileStatsViewModel> FilteredEmployeeStats { get; set; } = new();
    }
}

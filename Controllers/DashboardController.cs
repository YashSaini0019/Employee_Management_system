using EmployeePersonnelFilePortal.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace EmployeePersonnelFilePortal.Controllers
{
    public class DashboardController : Controller
    {
        private readonly EmployeeFileDbContext _context;

        public DashboardController(EmployeeFileDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string region = null, string location = null)
        {
            var filesQuery = _context.EmployeeFiles
                .Include(f => f.Employee)
                    .ThenInclude(e => e.Location)
                .Include(f => f.DocumentType)
                .Include(f => f.FileTags)
                .AsQueryable();

            if (!string.IsNullOrEmpty(region))
            {
                filesQuery = filesQuery.Where(f => f.Employee.Location.Region == region);
            }

            if (!string.IsNullOrEmpty(location))
            {
                filesQuery = filesQuery.Where(f => f.Employee.Location.LocationName == location);
            }

            var uploadedFilesCount = filesQuery.Count();

            var taggedFilesCount = filesQuery
                .Where(f => f.FileTags.Any())
                .Select(f => f.FileID)
                .Distinct()
                .Count();

            var docTypeStats = filesQuery
                .GroupBy(f => f.DocumentType.TypeName)
                .Select(g => new
                {
                    Label = g.Key,
                    TotalFiles = g.Count(),
                    TaggedFiles = g.Count(f => f.FileTags.Any())
                }).ToList();

            var employeeStats = filesQuery
                .GroupBy(f => f.Employee.FullName)
                .Select(g => new
                {
                    Label = g.Key,
                    TotalFiles = g.Count(),
                    TaggedFiles = g.Count(f => f.FileTags.Any())
                }).ToList();

            var tagsList = _context.FileTags
                .GroupBy(t => t.TagLabel)
                .Select(g => new
                {
                    Tag = g.Key,
                    Count = g.Count()
                }).ToList();

            ViewBag.Regions = _context.Locations
                .Select(l => l.Region)
                .Distinct()
                .OrderBy(r => r)
                .ToList();

            ViewBag.Locations = _context.Locations
                .Where(l => string.IsNullOrEmpty(region) || l.Region == region)
                .Select(l => l.LocationName)
                .Distinct()
                .OrderBy(l => l)
                .ToList();

            ViewBag.UploadedFilesCount = uploadedFilesCount;
            ViewBag.TaggedFilesCount = taggedFilesCount;
            ViewBag.DocTypeStats = docTypeStats;
            ViewBag.EmployeeStats = employeeStats;
            ViewBag.TagsList = tagsList;
            ViewBag.SelectedRegion = region;
            ViewBag.SelectedLocation = location;

            var recentUploads = filesQuery
                .OrderByDescending(f => f.UploadDate)
                .Take(5)
                .Select(f => new
                {
                    f.FileName,
                    EmployeeName = f.Employee.FullName,
                    DocumentType = f.DocumentType.TypeName,
                    UploadDate = f.UploadDate,
                    IsTagged = f.FileTags.Any()
                })
                .ToList();

            ViewBag.RecentUploads = recentUploads;

            return View();
        }
    }
}

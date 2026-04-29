using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeePersonnelFilePortal.Models;
using EmployeePersonnelFilePortal.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering; // Required for SelectList

namespace EmployeePersonnelFilePortal.Controllers
{
    public class EmployeeFilesController : Controller
    {
        private readonly EmployeeFileDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EmployeeFilesController(EmployeeFileDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public IActionResult Upload()
        {
            ViewBag.Employees = _context.Employees.ToList();
            ViewBag.DocumentTypes = _context.DocumentTypes.ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Upload(FileUploadViewModel model)
        {

             if (!ModelState.IsValid)
             {
                foreach (var kv in ModelState)
                {
                    var errors = string.Join(", ", kv.Value.Errors.Select(e => e.ErrorMessage));
                    Console.WriteLine($"{kv.Key} => {errors}");
                }
             }

            if (model.File != null && model.File.Length > 0)
            {
                var fileName = Path.GetFileName(model.File.FileName);
                var uploadPath = Path.Combine(_env.WebRootPath, "Uploads");
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                var filePath = Path.Combine(uploadPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.File.CopyToAsync(stream);
                }

                var entity = new EmployeeFile
                {
                    EmployeeID = model.EmployeeId,
                    DocumentTypeID = model.DocumentTypeId,
                    FileName = fileName,
                    FilePath = "/Uploads/" + fileName,
                    UploadDate = DateTime.Now,
                    UploadedBy = User.Identity?.Name ?? "System"
                };

                _context.EmployeeFiles.Add(entity);
                await _context.SaveChangesAsync();
                ViewBag.Message = "File uploaded successfully.";
            }

            ViewBag.Employees = _context.Employees.ToList();
            ViewBag.DocumentTypes = _context.DocumentTypes.ToList();
            return View();
        }
        public IActionResult List(string region, string location, int? employeeId, int? docTypeId, string tagLabel)
        {
            // Region List (Distinct from Locations table)
            ViewBag.RegionList = _context.Locations
                .Select(l => l.Region)
                .Distinct()
                .OrderBy(r => r)
                .ToList();

            // Location List based on Region Filter
            var locationsQuery = _context.Locations.AsQueryable();
            if (!string.IsNullOrEmpty(region))
                locationsQuery = locationsQuery.Where(l => l.Region == region);

            ViewBag.LocationList = new SelectList(
                locationsQuery.OrderBy(l => l.LocationName).ToList(),
                "LocationCode",
                "LocationName",
                location
            );

            // Employee List based on Region & Location
            var employeesQuery = _context.Employees.AsQueryable();
            if (!string.IsNullOrEmpty(region))
                employeesQuery = employeesQuery.Where(e => _context.Locations
                                                                .Where(l => l.Region == region)
                                                                .Select(l => l.LocationCode)
                                                                .Contains(e.LocationCode));
            if (!string.IsNullOrEmpty(location))
                employeesQuery = employeesQuery.Where(e => e.LocationCode == location);

            ViewBag.EmployeeList = new SelectList(
                employeesQuery.OrderBy(e => e.FullName).ToList(),
                "EmployeeId",
                "FullName",
                employeeId
            );

            // Document Type List based on Employee Filter
            var docTypesQuery = _context.DocumentTypes.AsQueryable();

            ViewBag.DocTypeList = new SelectList(
                docTypesQuery.OrderBy(d => d.TypeName).ToList(),
                "DocumentTypeId",
                "TypeName",
                docTypeId
            );

            // Tag Labels based on Employee Filter
            var tagsQuery = _context.FileTags.AsQueryable();

            if (employeeId.HasValue)
            {
                tagsQuery = tagsQuery.Where(t => t.EmployeeFile.EmployeeID == employeeId.Value);
            }

            ViewBag.TagLabels = tagsQuery
                .Select(t => t.TagLabel)
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            // Main Files Query with filters applied
            var query = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.DocumentType)
                .Include(f => f.FileTags)
                .AsQueryable();

            if (!string.IsNullOrEmpty(region))
                query = query.Where(f => _context.Locations
                                .Where(l => l.Region == region)
                                .Select(l => l.LocationCode)
                                .Contains(f.Employee.LocationCode));

            if (!string.IsNullOrEmpty(location))
                query = query.Where(f => f.Employee.LocationCode == location);

            if (employeeId.HasValue)
                query = query.Where(f => f.EmployeeID == employeeId.Value);

            if (docTypeId.HasValue)
                query = query.Where(f => f.DocumentTypeID == docTypeId.Value);

            if (!string.IsNullOrEmpty(tagLabel))
                query = query.Where(f => f.FileTags.Any(t => t.TagLabel.ToLower() == tagLabel.ToLower()));

            return View(query.OrderByDescending(f => f.UploadDate).ToList());
        }

        public IActionResult Preview(int id)
        {
            var file = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.DocumentType)
                .Include(f => f.FileTags) // Include tags directly
                .FirstOrDefault(f => f.FileID == id);

            if (file == null) return NotFound();

            // Create a dictionary: page -> list of tag labels
            var pageTags = file.FileTags
                .SelectMany(tag => Enumerable.Range(tag.StartPage, tag.EndPage - tag.StartPage + 1)
                    .Select(p => new { Page = p, tag.TagLabel }))
                .GroupBy(t => t.Page)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TagLabel).Distinct().ToList());

            ViewBag.FileTags = _context.FileTags.Where(t => t.FileID == file.FileID).ToList();

            ViewBag.TaggedPages = System.Text.Json.JsonSerializer.Serialize(pageTags);

            return View(file);
        }

        [HttpPost]
        public IActionResult AddTag(FileTag tag)
        {
            if (ModelState.IsValid)
            {
                _context.FileTags.Add(tag);
                _context.SaveChanges();
                return RedirectToAction("Preview", new { id = tag.FileID });
            }

            // Reload file and tags
            var file = _context.EmployeeFiles.FirstOrDefault(f => f.FileID == tag.FileID);
            ViewBag.FileTags = _context.FileTags.Where(t => t.FileID == tag.FileID).ToList();
            return View("Preview", file);
        }

        public IActionResult TagSearch(string tagLabel, int? employeeId, int? docTypeId)
        {
            ViewBag.EmployeeList = new SelectList(_context.Employees.ToList(), "EmployeeId", "FullName", employeeId);
            ViewBag.DocTypeList = new SelectList(_context.DocumentTypes.ToList(), "DocumentTypeId", "TypeName", docTypeId);

            var query = _context.FileTags
                .Include(t => t.EmployeeFile)
                .ThenInclude(f => f.Employee)
                .Include(t => t.EmployeeFile)
                .ThenInclude(f => f.DocumentType)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tagLabel))
                query = query.Where(t => t.TagLabel.Contains(tagLabel));

            if (employeeId.HasValue)
                query = query.Where(t => t.EmployeeFile.EmployeeID == employeeId);

            if (docTypeId.HasValue)
                query = query.Where(t => t.EmployeeFile.DocumentTypeID == docTypeId);

            return View(query.ToList());
        }

        // GET: Edit Tag
        public IActionResult EditTag(int id)
        {
            var tag = _context.FileTags.FirstOrDefault(t => t.FileTagId == id);
            if (tag == null) return NotFound();
            return View(tag);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditTag(int id, [Bind("FileTagId,FileID,TagLabel,StartPage,EndPage,TaggedOn")] FileTag tag)
        {
            if (!ModelState.IsValid)
            {
                var existing = _context.FileTags.FirstOrDefault(t => t.FileTagId == id);
                return View(existing ?? tag);
            }

            var originalTag = _context.FileTags.FirstOrDefault(t => t.FileTagId == id);
            if (originalTag == null)
                return NotFound();

            // Update only editable fields
            originalTag.TagLabel = tag.TagLabel;
            originalTag.StartPage = tag.StartPage;
            originalTag.EndPage = tag.EndPage;
            originalTag.TaggedOn = tag.TaggedOn;

            _context.SaveChanges();
            return RedirectToAction("Preview", new { id = tag.FileID });
        }

        // GET: Delete Tag
        public IActionResult DeleteTag(int id)
        {
            var tag = _context.FileTags.FirstOrDefault(t => t.FileTagId == id);
            if (tag == null) return NotFound();
            return View(tag);
        }

        // POST: Delete Tag
        [HttpPost, ActionName("DeleteTag")]
        public IActionResult DeleteConfirmed(int id)
        {
            var tag = _context.FileTags.FirstOrDefault(t => t.FileTagId == id);
            if (tag != null)
            {
                var fileId = tag.FileID;
                _context.FileTags.Remove(tag);
                _context.SaveChanges();
                return RedirectToAction("Preview", new { id = fileId });
            }
            return NotFound();
        }

        public IActionResult PreviewTaggedPages(int id)
        {
            var file = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.DocumentType)
                .Include(f => f.FileTags)
                .FirstOrDefault(f => f.FileID == id);

            if (file == null) return NotFound();

            var fileTags = file.FileTags
                .Where(t => t.StartPage > 0 && t.EndPage >= t.StartPage)
                .ToList();

            // Build dictionary: page -> list of tag objects (label + color)
            var pageTags = fileTags
                .SelectMany(tag => Enumerable.Range(tag.StartPage, tag.EndPage - tag.StartPage + 1)
                    .Select(p => new { Page = p, tag.TagLabel, tag.TagColor }))
                .GroupBy(x => x.Page)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(t => new
                    {
                        label = t.TagLabel,
                        color = string.IsNullOrEmpty(t.TagColor) ? "#ff9800" : t.TagColor
                    }).ToList()
                );

            var viewModel = new PreviewTaggedPagesViewModel
            {
                File = file,
                FileTags = fileTags
            };

            // Send tag info as JSON to the view
            ViewBag.TaggedPages = System.Text.Json.JsonSerializer.Serialize(pageTags);

            return View("PreviewTaggedPages", viewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteFile(int id)
        {
            var file = _context.EmployeeFiles.FirstOrDefault(f => f.FileID == id);
            if (file == null)
                return NotFound();

            // Delete physical file if it exists
            var physicalPath = Path.Combine(_env.WebRootPath, file.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }

            // Remove related tags
            var tags = _context.FileTags.Where(t => t.FileID == id).ToList();
            _context.FileTags.RemoveRange(tags);

            // Remove file record
            _context.EmployeeFiles.Remove(file);
            _context.SaveChanges();

            TempData["Message"] = "File deleted successfully.";
            return RedirectToAction("List");
        }
        public IActionResult EmployeeFilter(string region, string locationCode, string employeeCode)
        {
            var viewModel = new EmployeeFileFilterViewModel
            {
                Regions = _context.Locations.Select(l => l.Region).Distinct().ToList(),
                SelectedRegion = region,
                SelectedLocationCode = locationCode,
                SelectedEmployeeCode = employeeCode
            };

            if (!string.IsNullOrEmpty(region))
            {
                viewModel.Locations = _context.Locations
                    .Where(l => l.Region == region)
                    .ToList();

                var employeesQuery = _context.Employees.AsQueryable();

                if (!string.IsNullOrEmpty(locationCode))
                {
                    employeesQuery = employeesQuery.Where(e => e.LocationCode == locationCode);
                }
                else
                {
                    var regionLocations = viewModel.Locations.Select(l => l.LocationCode).ToList();
                    employeesQuery = employeesQuery.Where(e => regionLocations.Contains(e.LocationCode));
                }

                viewModel.Employees = employeesQuery.ToList();

                if (!string.IsNullOrEmpty(employeeCode))
                {
                    var emp = viewModel.Employees.FirstOrDefault(e => e.EmployeeCode == employeeCode);
                    if (emp != null)
                    {
                        var uploaded = _context.EmployeeFiles.Where(f => f.EmployeeID == emp.EmployeeId).ToList();
                        var tagged = uploaded.Where(f => f.FileTags != null && f.FileTags.Any());

                        var location = _context.Locations.FirstOrDefault(l => l.LocationCode == emp.LocationCode);

                        viewModel.FilteredEmployeeStats.Add(new EmployeeFileStatsViewModel
                        {
                            EmployeeCode = emp.EmployeeCode,
                            FullName = emp.FullName,
                            LocationCode = emp.LocationCode,
                            LocationName = location?.LocationName ?? "Unknown",
                            UploadedFileCount = uploaded.Count,
                            TaggedFileCount = tagged.Count(),
                            EmployeeId = emp.EmployeeId,
                            Region = location?.Region ?? "Unknown"
                        });
                    }
                }
                else
                {
                    foreach (var emp in viewModel.Employees)
                    {
                        var uploaded = _context.EmployeeFiles.Where(f => f.EmployeeID == emp.EmployeeId).ToList();
                        var tagged = uploaded.Where(f => f.FileTags != null && f.FileTags.Any());

                        var location = _context.Locations.FirstOrDefault(l => l.LocationCode == emp.LocationCode);

                        viewModel.FilteredEmployeeStats.Add(new EmployeeFileStatsViewModel
                        {
                            EmployeeCode = emp.EmployeeCode,
                            FullName = emp.FullName,
                            LocationCode = emp.LocationCode,
                            LocationName = location?.LocationName ?? "Unknown",
                            UploadedFileCount = uploaded.Count,
                            TaggedFileCount = tagged.Count(),
                            EmployeeId = emp.EmployeeId,
                            Region = location?.Region ?? "Unknown"
                        });
                    }
                }
            }

            return View(viewModel);
        }

        [HttpGet]
        public JsonResult GetLocations(string region)
        {
            var locations = _context.Locations
                .Where(l => string.IsNullOrEmpty(region) || l.Region == region)
                .Select(l => new { value = l.LocationCode, text = l.LocationName })
                .Distinct()
                .ToList();
            return Json(locations);
        }

        [HttpGet]
        public JsonResult GetEmployees(string region, string location)
        {
            var employees = _context.Employees
                .Where(e =>
                    (string.IsNullOrEmpty(region) || e.LocationCode != null && _context.Locations.Any(l => l.LocationCode == e.LocationCode && l.Region == region)) &&
                    (string.IsNullOrEmpty(location) || e.LocationCode == location))
                .Select(e => new { value = e.EmployeeId, text = e.FullName })
                .Distinct()
                .ToList();
            return Json(employees);
        }

        [HttpGet]
        public JsonResult GetDocumentTypes(string region, string location, int? employeeId)
        {

            var query = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.DocumentType)
                .AsQueryable();

            if (!string.IsNullOrEmpty(region))
            {
                query = query.Where(f => _context.Locations.Any(l => l.LocationCode == f.Employee.LocationCode && l.Region == region));
            }
            if (!string.IsNullOrEmpty(location))
            {
                query = query.Where(f => f.Employee.LocationCode == location);
            }
            if (employeeId.HasValue)
            {
                query = query.Where(f => f.EmployeeID == employeeId.Value);
            }

            var docTypes = query
                .Select(f => new { value = f.DocumentTypeID, text = f.DocumentType.TypeName })
                .Distinct()
                .ToList();

            return Json(docTypes);
        }

        [HttpGet]
        public JsonResult GetTags(string region, string location, int? employeeId)
        {
            var query = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.FileTags)
                .AsQueryable();

            if (!string.IsNullOrEmpty(region))
            {
                query = query.Where(f => _context.Locations.Any(l => l.LocationCode == f.Employee.LocationCode && l.Region == region));
            }
            if (!string.IsNullOrEmpty(location))
            {
                query = query.Where(f => f.Employee.LocationCode == location);
            }
            if (employeeId.HasValue)
            {
                query = query.Where(f => f.EmployeeID == employeeId.Value);
            }

            var tags = query
                .SelectMany(f => f.FileTags)
                .Select(t => new { value = t.TagLabel, text = t.TagLabel })
                .Distinct()
                .ToList();

            return Json(tags);
        }

        public IActionResult ListByEmployee(int employeeId, string region, string location, string docTypeId, string tagLabel)
        {
            // Get employee details
            var employee = _context.Employees.FirstOrDefault(e => e.EmployeeId == employeeId);
            if (employee == null)
                return NotFound();

            // Prepare filtered files as per original List logic
            var files = _context.EmployeeFiles
                .Include(f => f.Employee)
                .Include(f => f.DocumentType)
                .Include(f => f.FileTags)
                .Where(f => f.EmployeeID == employeeId)
                .ToList();

            // 👇 This fetches the Location entity using LocationCode
            var locationEmp = _context.Locations.FirstOrDefault(l => l.LocationCode == employee.LocationCode);

            ViewBag.EmployeeCode = employee.EmployeeCode;
            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeLocation = locationEmp?.LocationName ?? "Unknown";
            ViewBag.EmployeeRegion = locationEmp?.Region ?? "Unknown";
            ViewBag.EmployeeId = employeeId;
            ViewBag.EmployeeLocationCode = employee.LocationCode;

            // Also bind dropdown ViewBags (if needed)
            ViewBag.RegionList = (from e in _context.Employees
                                  join l in _context.Locations on e.LocationCode equals l.LocationCode
                                  select l.Region)
                                  .Distinct()
                                  .ToList();

            return View("ListByEmployee", files);
        }

    }
}
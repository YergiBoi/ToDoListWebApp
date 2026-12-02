using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToDoListWebApp.Data;
using ToDoListWebApp.Models;
using ToDoListWebApp.Models.Enums;
using ToDoListWebApp.ViewModels;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace ToDoListWebApp.Controllers
{
    public class TasksController : Controller
    {
        private readonly ToDoDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public TasksController(ToDoDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private async Task<string> SaveUploadAsync(IFormFile fileUpload)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + fileUpload.FileName;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            await using var fileStream = new FileStream(filePath, FileMode.Create);
            await fileUpload.CopyToAsync(fileStream);

            return "/uploads/" + uniqueFileName;
        }

        private string GetWebRootFilePath(string relativePath)
        {
            return Path.Combine(_environment.WebRootPath, relativePath.TrimStart('/'));
        }

        public async Task<IActionResult> Index(string? searchString, ItemStatus? statusFilter, int page = 1)
        {
            const int pageSize = 3;
            var query = _context.Tasks.Where(t => !t.IsDelete).AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(t => t.Title.Contains(searchString));
            }

            if (statusFilter.HasValue)
            {
                query = query.Where(t => t.Status == statusFilter.Value);
            }

            var totalTasks = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalTasks / (double)pageSize);

            var tasks = await query
                .OrderByDescending(t => t.DueDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SearchString = searchString;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.PendingCount = await query.Where(t => t.Status == ItemStatus.Pending).CountAsync();
            ViewBag.InProgressCount = await query.Where(t => t.Status == ItemStatus.InProgress).CountAsync();
            ViewBag.CompletedCount = await query.Where(t => t.Status == ItemStatus.Completed).CountAsync();
            var taskViewModels = tasks.Select(t => new TaskViewModel
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                DueDate = t.DueDate,
                Status = t.Status,
                FilePath = t.FilePath
            }).ToList();

            return View(taskViewModels);
        }
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Description,DueDate,Status,FileUpload")] TaskViewModel taskVM)
        {
            if (ModelState.IsValid)
            {
                var task = new TaskItem
                {
                    Title = taskVM.Title,
                    Description = taskVM.Description,
                    DueDate = taskVM.DueDate,
                    Status = taskVM.Status
                };

                if (taskVM.FileUpload != null && taskVM.FileUpload.Length > 0)
                {
                    task.FilePath = await SaveUploadAsync(taskVM.FileUpload);
                }

                _context.Add(task);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(taskVM);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();
            return View(task);
        }


        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task != null)
            {
                if (!string.IsNullOrEmpty(task.FilePath))
                {
                    var filePath = GetWebRootFilePath(task.FilePath);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                task.IsDelete = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }


        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            var taskVM = new TaskViewModel
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Status = task.Status,
                FilePath = task.FilePath
            };
            return View(taskVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,DueDate,Status,FileUpload")] TaskViewModel taskVM)
        {
            if (id != taskVM.Id) return NotFound();
            if (ModelState.IsValid)
            {
                var task = await _context.Tasks.FindAsync(id);
                if (task != null)
                {
                    task.Title = taskVM.Title;
                    task.Description = taskVM.Description;
                    task.DueDate = taskVM.DueDate;
                    task.Status = taskVM.Status;

                    if (taskVM.FileUpload != null && taskVM.FileUpload.Length > 0)
                    {
                        if (!string.IsNullOrEmpty(task.FilePath))
                        {
                            var oldFilePath = GetWebRootFilePath(task.FilePath);
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        task.FilePath = await SaveUploadAsync(taskVM.FileUpload);
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }
            return View(taskVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task != null)
            {
                task.Status = task.Status == ItemStatus.Completed ? ItemStatus.Pending : ItemStatus.Completed;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}

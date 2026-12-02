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

        public TasksController(ToDoDbContext context)
        {
            _context = context;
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
            return View(tasks);
           
        }
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Description,DueDate,Status")] TaskViewModel taskVM)
        {
            ViewBag.DebugMessage = "POST action executed. ModelState IsValid: " + ModelState.IsValid;

            if (ModelState.IsValid)
            {
                var task = new TaskItem
                {
                    Title = taskVM.Title,
                    Description = taskVM.Description,
                    DueDate = taskVM.DueDate,
                    Status = taskVM.Status
                };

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
                task.IsDelete = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var task = await _context.Tasks.FirstOrDefaultAsync(m => m.Id == id && !m.IsDelete);
            if (task == null) return NotFound();

            var taskVM = new TaskViewModel
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Status = task.Status
            };
            return View(taskVM);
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
                Status = task.Status
            };
            return View(taskVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,DueDate,Status")] TaskViewModel taskVM)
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

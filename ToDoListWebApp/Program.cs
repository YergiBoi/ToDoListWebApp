using Microsoft.EntityFrameworkCore;
using ToDoListWebApp.Data;
using ToDoListWebApp.Models;
using ToDoListWebApp.Models.Enums;
namespace ToDoListWebApp;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllersWithViews();

        // Add database context
        builder.Services.AddDbContext<ToDoDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<ToDoDbContext>();

            if (!context.Tasks.Any())
            {
                context.Tasks.AddRange(
                    new TaskItem { Title = "Buy groceries", Description = "Milk, bread, eggs", DueDate = DateTime.Now.AddDays(1), Status = ItemStatus.Pending },
                    new TaskItem { Title = "Finish backend course", Description = "Complete EF Core module", DueDate = DateTime.Now.AddDays(7), Status = ItemStatus.InProgress },
                    new TaskItem { Title = "Play Dota 2", Description = "Reach Ancient rank", DueDate = DateTime.Now.AddDays(14), Status = ItemStatus.Completed }
                );
                context.SaveChanges();
            }
        }

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Tasks}/{action=Index}/{id?}");
            

        app.Run();
    }
}
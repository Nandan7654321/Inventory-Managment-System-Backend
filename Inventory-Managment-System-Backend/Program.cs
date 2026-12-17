using Inventory_Managment_System_Backend.Database;
using Inventory_Managment_System_Backend.Exceptions;
using Inventory_Managment_System_Backend.Repository.Interface;
using Inventory_Managment_System_Backend.Service.Implementation.Inventory_Managment_System_Backend.Service.Implementations;
using Inventory_Managment_System_Backend.Service.Implementations;
using Inventory_Managment_System_Backend.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory_Managment_System_Backend
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IProductService, ProductService>();

            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("ReactDev", policy =>
                {
                    policy.WithOrigins("http://localhost:5173")
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            var app = builder.Build();

            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors("ReactDev");
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
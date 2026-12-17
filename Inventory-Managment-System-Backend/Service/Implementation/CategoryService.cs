using Inventory_Managment_System_Backend.Database;
using Inventory_Managment_System_Backend.DTO;
using Inventory_Managment_System_Backend.Exceptions;
using Inventory_Managment_System_Backend.Model;
using Inventory_Managment_System_Backend.Repository.Interface;
using Inventory_Managment_System_Backend.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory_Managment_System_Backend.Service.Implementations
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;

        public CategoryService(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. GET all (optional search), including how many products each category has
        public async Task<List<CategoryResponseDto>> GetAllAsync(string? search)
        {
            var query = _context.Categories.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(c => c.CategoryName.Contains(term));
            }

            var rows = await query
                .OrderBy(c => c.CategoryName)
                .Select(c => new { Category = c, ProductCount = c.Products.Count() })
                .ToListAsync();

            return rows.Select(r => ToDto(r.Category, r.ProductCount)).ToList();
        }

        // 2. GET by id
        public async Task<CategoryResponseDto> GetByIdAsync(int id)
        {
            var category = await FindCategoryAsync(id);
            var productCount = await CountProductsAsync(id);

            return ToDto(category, productCount);
        }

        // 3. POST
        public async Task<CategoryResponseDto> CreateAsync(CategoryRequestDto dto)
        {
            var (name, description) = CleanAndValidate(dto);
            await EnsureNameIsFreeAsync(name);

            var now = DateTime.UtcNow;

            var category = new Category
            {
                CategoryName = name,
                Description = description,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return ToDto(category, 0);
        }

        // 4. PUT
        public async Task<CategoryResponseDto> UpdateAsync(int id, CategoryRequestDto dto)
        {
            var category = await FindCategoryAsync(id);

            var (name, description) = CleanAndValidate(dto);
            await EnsureNameIsFreeAsync(name, id);

            category.CategoryName = name;
            category.Description = description;
            category.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var productCount = await CountProductsAsync(id);

            return ToDto(category, productCount);
        }

        // 5. DELETE (blocked while the category has products)
        public async Task DeleteAsync(int id)
        {
            var category = await FindCategoryAsync(id);

            var hasProducts = await _context.Products.AnyAsync(p => p.CategoryId == id);

            if (hasProducts)
            {
                throw new AppException("Cannot delete a category that has products.", 409);
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
        }

        // ---------- helpers ----------

        private async Task<Category> FindCategoryAsync(int id)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.CategoryId == id);

            if (category == null)
            {
                throw new AppException("Category not found.", 404);
            }

            return category;
        }

        private async Task<int> CountProductsAsync(int categoryId)
        {
            return await _context.Products.CountAsync(p => p.CategoryId == categoryId);
        }

        private async Task EnsureNameIsFreeAsync(string name, int ignoreId = 0)
        {
            var taken = await _context.Categories
                .AnyAsync(c => c.CategoryName == name && c.CategoryId != ignoreId);

            if (taken)
            {
                throw new AppException($"A category named '{name}' already exists.", 409);
            }
        }

        private static (string Name, string? Description) CleanAndValidate(CategoryRequestDto dto)
        {
            var name = dto.CategoryName?.Trim();
            var description = dto.Description?.Trim();

            if (string.IsNullOrEmpty(name))
            {
                throw new AppException("Category name is required.", 400);
            }

            if (name.Length < 3 || name.Length > 60)
            {
                throw new AppException("Category name must be between 3 and 60 characters.", 400);
            }

            if (description != null && description.Length > 250)
            {
                throw new AppException("Description cannot be longer than 250 characters.", 400);
            }

            if (string.IsNullOrEmpty(description))
            {
                description = null;
            }

            return (name, description);
        }

        private static CategoryResponseDto ToDto(Category category, int productCount)
        {
            return new CategoryResponseDto
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                ProductCount = productCount,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt
            };
        }
    }
}
namespace Inventory_Managment_System_Backend.Service.Implementation
{
    using global::Inventory_Managment_System_Backend.Database;
    using global::Inventory_Managment_System_Backend.DTO;
    using global::Inventory_Managment_System_Backend.Exceptions;
    using global::Inventory_Managment_System_Backend.Model;
    using global::Inventory_Managment_System_Backend.Model.Inventory_Managment_System_Backend.Model;
    using global::Inventory_Managment_System_Backend.Service.Interfaces;
    using Microsoft.EntityFrameworkCore;
    using System.Text.RegularExpressions;

    namespace Inventory_Managment_System_Backend.Service.Implementations
    {
        public class ProductService : IProductService
        {
            // Stock rule: 0 = out of stock, 1 to 10 = low stock, above 10 = normal stock
            private const int LowStockLimit = 10;

            private readonly ApplicationDbContext _context;

            public ProductService(ApplicationDbContext context)
            {
                _context = context;
            }

            // 1. GET list: search, filters, sorting, paging
            public async Task<PagedResultDto<ProductResponseDto>> GetAllAsync(ProductQueryDto filter)
            {
                IQueryable<Product> query = _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category);

                if (!string.IsNullOrWhiteSpace(filter.Search))
                {
                    var term = filter.Search.Trim();
                    query = query.Where(p =>
                        p.ProductName.Contains(term) || p.ProductCode.Contains(term));
                }

                if (filter.CategoryId.HasValue)
                {
                    var categoryId = filter.CategoryId.Value;
                    query = query.Where(p => p.CategoryId == categoryId);
                }

                if (filter.IsActive.HasValue)
                {
                    var isActive = filter.IsActive.Value;
                    query = query.Where(p => p.IsActive == isActive);
                }

                if (!string.IsNullOrWhiteSpace(filter.Stock))
                {
                    query = ApplyStockFilter(query, filter.Stock);
                }

                var totalCount = await query.CountAsync();

                var page = filter.Page < 1 ? 1 : filter.Page;
                var pageSize = Math.Clamp(filter.PageSize, 1, 100);

                var products = await ApplySorting(query, filter.SortBy, filter.SortDir)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return new PagedResultDto<ProductResponseDto>
                {
                    Items = products.Select(ToDto).ToList(),
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                };
            }

            // 2. GET by id
            public async Task<ProductResponseDto> GetByIdAsync(int id)
            {
                var product = await FindProductAsync(id);
                return ToDto(product);
            }

            // 3. POST
            public async Task<ProductResponseDto> CreateAsync(ProductRequestDto dto)
            {
                var (code, name, description, unitPrice, quantity, isActive, categoryId) =
                    CleanAndValidate(dto);

                var category = await FindCategoryAsync(categoryId);
                await EnsureProductCodeIsFreeAsync(code);

                var now = DateTime.UtcNow;

                var product = new Product
                {
                    ProductCode = code,
                    ProductName = name,
                    Description = description,
                    UnitPrice = unitPrice,
                    Quantity = quantity,
                    IsActive = isActive,
                    CategoryId = categoryId,
                    Category = category,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                return ToDto(product);
            }

            // 4. PUT
            public async Task<ProductResponseDto> UpdateAsync(int id, ProductRequestDto dto)
            {
                var product = await FindProductAsync(id);

                var (code, name, description, unitPrice, quantity, isActive, categoryId) =
                    CleanAndValidate(dto);

                var category = await FindCategoryAsync(categoryId);
                await EnsureProductCodeIsFreeAsync(code, id);

                product.ProductCode = code;
                product.ProductName = name;
                product.Description = description;
                product.UnitPrice = unitPrice;
                product.Quantity = quantity;
                product.IsActive = isActive;
                product.CategoryId = categoryId;
                product.Category = category;
                product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return ToDto(product);
            }

            // 5. DELETE
            public async Task DeleteAsync(int id)
            {
                var product = await FindProductAsync(id);

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }


            // GET summary counts for the dashboard cards
            public async Task<ProductSummaryDto> GetSummaryAsync()
            {
                var total = await _context.Products.CountAsync();
                var active = await _context.Products.CountAsync(p => p.IsActive);
                var lowStock = await _context.Products
                    .CountAsync(p => p.Quantity >= 1 && p.Quantity <= LowStockLimit);
                var outOfStock = await _context.Products.CountAsync(p => p.Quantity == 0);

                return new ProductSummaryDto
                {
                    TotalProducts = total,
                    ActiveProducts = active,
                    LowStockProducts = lowStock,
                    OutOfStockProducts = outOfStock
                };
            }



            // ---------- helpers ----------

            private static IQueryable<Product> ApplyStockFilter(IQueryable<Product> query, string stock)
            {
                switch (stock.Trim().ToLower())
                {
                    case "normal":
                        return query.Where(p => p.Quantity > LowStockLimit);
                    case "low":
                        return query.Where(p => p.Quantity >= 1 && p.Quantity <= LowStockLimit);
                    case "outofstock":
                        return query.Where(p => p.Quantity == 0);
                    default:
                        throw new AppException(
                            "Stock filter must be 'normal', 'low' or 'outofstock'.", 400);
                }
            }

            private static IOrderedQueryable<Product> ApplySorting(
                IQueryable<Product> query, string? sortBy, string? sortDir)
            {
                var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
                var key = string.IsNullOrWhiteSpace(sortBy) ? "name" : sortBy.Trim().ToLower();

                IOrderedQueryable<Product> ordered = key switch
                {
                    "name" => descending
                        ? query.OrderByDescending(p => p.ProductName)
                        : query.OrderBy(p => p.ProductName),
                    "code" => descending
                        ? query.OrderByDescending(p => p.ProductCode)
                        : query.OrderBy(p => p.ProductCode),
                    "price" => descending
                        ? query.OrderByDescending(p => p.UnitPrice)
                        : query.OrderBy(p => p.UnitPrice),
                    "quantity" => descending
                        ? query.OrderByDescending(p => p.Quantity)
                        : query.OrderBy(p => p.Quantity),
                    _ => throw new AppException(
                        "sortBy must be 'name', 'code', 'price' or 'quantity'.", 400)
                };

                // Tie-breaker, so rows with equal values keep a stable order between pages
                return ordered.ThenBy(p => p.ProductId);
            }

            private async Task<Product> FindProductAsync(int id)
            {
                var product = await _context.Products
                    .Include(p => p.Category)
                    .FirstOrDefaultAsync(p => p.ProductId == id);

                if (product == null)
                {
                    throw new AppException("Product not found.", 404);
                }

                return product;
            }

            private async Task<Category> FindCategoryAsync(int categoryId)
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.CategoryId == categoryId);

                if (category == null)
                {
                    throw new AppException("The selected category does not exist.", 400);
                }

                return category;
            }

            private async Task EnsureProductCodeIsFreeAsync(string code, int ignoreId = 0)
            {
                var taken = await _context.Products
                    .AnyAsync(p => p.ProductCode == code && p.ProductId != ignoreId);

                if (taken)
                {
                    throw new AppException($"A product with code '{code}' already exists.", 409);
                }
            }

            private static (
                string Code,
                string Name,
                string? Description,
                decimal UnitPrice,
                int Quantity,
                bool IsActive,
                int CategoryId
            ) CleanAndValidate(ProductRequestDto dto)
            {
                var code = dto.ProductCode?.Trim();
                var name = dto.ProductName?.Trim();
                var description = dto.Description?.Trim();

                if (string.IsNullOrEmpty(code))
                {
                    throw new AppException("Product code is required.", 400);
                }

                if (code.Length < 2 || code.Length > 30)
                {
                    throw new AppException("Product code must be between 2 and 30 characters.", 400);
                }

                if (!Regex.IsMatch(code, "^[A-Za-z0-9_-]+$"))
                {
                    throw new AppException(
                        "Product code can contain only letters, numbers, hyphens and underscores.", 400);
                }

                if (string.IsNullOrEmpty(name))
                {
                    throw new AppException("Product name is required.", 400);
                }

                if (name.Length < 3 || name.Length > 100)
                {
                    throw new AppException("Product name must be between 3 and 100 characters.", 400);
                }

                if (description != null && description.Length > 250)
                {
                    throw new AppException("Description cannot be longer than 250 characters.", 400);
                }

                if (!dto.UnitPrice.HasValue)
                {
                    throw new AppException("Unit price is required.", 400);
                }

                var unitPrice = dto.UnitPrice.Value;

                if (unitPrice < 0)
                {
                    throw new AppException("Unit price cannot be negative.", 400);
                }

                if (decimal.Round(unitPrice, 2) != unitPrice)
                {
                    throw new AppException("Unit price can have at most two decimal places.", 400);
                }

                if (unitPrice > 999999999.99m)
                {
                    throw new AppException("Unit price is too large.", 400);
                }

                if (!dto.Quantity.HasValue)
                {
                    throw new AppException("Quantity is required.", 400);
                }

                var quantity = dto.Quantity.Value;

                if (quantity < 0)
                {
                    throw new AppException("Quantity cannot be negative.", 400);
                }

                if (!dto.CategoryId.HasValue || dto.CategoryId.Value <= 0)
                {
                    throw new AppException("Category is required.", 400);
                }

                if (string.IsNullOrEmpty(description))
                {
                    description = null;
                }

                return (code, name, description, unitPrice, quantity, dto.IsActive, dto.CategoryId.Value);
            }

            private static string GetStockStatus(int quantity)
            {
                if (quantity == 0)
                {
                    return "OutOfStock";
                }

                return quantity <= LowStockLimit ? "Low" : "Normal";
            }

            private static ProductResponseDto ToDto(Product product)
            {
                return new ProductResponseDto
                {
                    ProductId = product.ProductId,
                    ProductCode = product.ProductCode,
                    ProductName = product.ProductName,
                    Description = product.Description,
                    UnitPrice = product.UnitPrice,
                    Quantity = product.Quantity,
                    StockStatus = GetStockStatus(product.Quantity),
                    IsActive = product.IsActive,
                    CategoryId = product.CategoryId,
                    CategoryName = product.Category.CategoryName,
                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt
                };
            }
        }
    }
}

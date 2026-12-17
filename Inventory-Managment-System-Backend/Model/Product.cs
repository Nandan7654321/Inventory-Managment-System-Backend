namespace Inventory_Managment_System_Backend.Model
{
    namespace Inventory_Managment_System_Backend.Model
    {
        public class Product
        {
            public int ProductId { get; set; }

            public string ProductName { get; set; } = string.Empty;

            // sku means stock keeping unit, which is a unique identifier for each product e.g., LAP-001
            public string SKU { get; set; } = string.Empty;

            public string? Description { get; set; }

            public decimal Price { get; set; }

            // Foreign Key
            public int CategoryId { get; set; }

            // Navigation Property
            public Category Category { get; set; } = null!;

            public DateTime CreatedAt { get; set; }

            public DateTime UpdatedAt { get; set; }
        }
    }
}

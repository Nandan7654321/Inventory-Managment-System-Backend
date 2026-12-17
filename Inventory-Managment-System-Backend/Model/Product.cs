namespace Inventory_Managment_System_Backend.Model
{
    namespace Inventory_Managment_System_Backend.Model
    {
       
            public class Product
            {
                public int ProductId { get; set; }
                public string ProductCode { get; set; } = string.Empty;
                public string ProductName { get; set; } = string.Empty;
                public string? Description { get; set; }
                public decimal UnitPrice { get; set; }
                public int Quantity { get; set; }
                public bool IsActive { get; set; } = true;
                public DateTime CreatedAt { get; set; }
                public DateTime UpdatedAt { get; set; }

                public int CategoryId { get; set; }
                public Category Category { get; set; } = null!;
            }
        
    }
}

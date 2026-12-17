namespace Inventory_Managment_System_Backend.DTO
{
    public class ProductRequestDto
    {
        public string? ProductCode { get; set; }
        public string? ProductName { get; set; }
        public string? Description { get; set; }
        public decimal? UnitPrice { get; set; }
        public int? Quantity { get; set; }
        public bool IsActive { get; set; } = true;
        public int? CategoryId { get; set; }
    }
}

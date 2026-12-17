using Inventory_Managment_System_Backend.Model.Inventory_Managment_System_Backend.Model;

namespace Inventory_Managment_System_Backend.Model
{
    public class Category
    {

        public int CategoryId { get; set; }
        public string CategoryName { get; set;  }= string.Empty;
        
        public string? Description { get; set;  } = string.Empty;

 
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }


        //  navigation property for the related products

        public ICollection<Product> Products { get; set; } = new List<Product>();


    }
}

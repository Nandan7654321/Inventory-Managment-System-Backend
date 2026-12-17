using Inventory_Managment_System_Backend.DTO;
using Inventory_Managment_System_Backend.Model;

namespace Inventory_Managment_System_Backend.Repository.Interface
{
    public interface ICategoryService
    {
        Task<List<CategoryResponseDto>> GetAllAsync(string? search);
        Task<CategoryResponseDto> GetByIdAsync(int id);
        Task<CategoryResponseDto> CreateAsync(CategoryRequestDto dto);
        Task<CategoryResponseDto> UpdateAsync(int id, CategoryRequestDto dto);
        Task DeleteAsync(int id);
    }
}

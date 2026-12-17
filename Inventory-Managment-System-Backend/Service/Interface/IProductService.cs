using Inventory_Managment_System_Backend.DTO;

namespace Inventory_Managment_System_Backend.Service.Interfaces
{
    public interface IProductService
    {
        Task<PagedResultDto<ProductResponseDto>> GetAllAsync(ProductQueryDto filter);
        Task<ProductResponseDto> GetByIdAsync(int id);

        Task<ProductSummaryDto> GetSummaryAsync();
        Task<ProductResponseDto> CreateAsync(ProductRequestDto dto);
        Task<ProductResponseDto> UpdateAsync(int id, ProductRequestDto dto);
        Task DeleteAsync(int id);
    }
}
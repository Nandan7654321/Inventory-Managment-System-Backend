using Inventory_Managment_System_Backend.DTO;
using Inventory_Managment_System_Backend.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Inventory_Managment_System_Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        // 1. GET all products with optional search and category filter
        [HttpGet]
        public async Task<ActionResult<PagedResultDto<ProductResponseDto>>> GetAll(
     [FromQuery] ProductQueryDto filter)
        {
            var result = await _productService.GetAllAsync(filter);
            return Ok(result);
        }

        // 2. GET product by id
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductResponseDto>> GetById(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            return Ok(product);
        }

        // 3. POST - Create product
        [HttpPost]
        public async Task<ActionResult<ProductResponseDto>> Create(
            ProductRequestDto dto)
        {
            var product = await _productService.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = product.ProductId },
                product
            );
        }

        // 4. PUT - Update product
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ProductResponseDto>> Update(
            int id,
            ProductRequestDto dto)
        {
            var product = await _productService.UpdateAsync(id, dto);

            return Ok(product);
        }

        // 5. DELETE product
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _productService.DeleteAsync(id);

            return NoContent();
        }

        [HttpGet("summary")]
        public async Task<ActionResult<ProductSummaryDto>> GetSummary()
        {
            var summary = await _productService.GetSummaryAsync();
            return Ok(summary);
        }
    }
}
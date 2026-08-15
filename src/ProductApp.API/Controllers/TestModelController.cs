using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProductApp.Application.Common.Dtos;
using ProductApp.Application.Common.Interfaces;

namespace ProductApp.API.Controllers
{
    public class TestModelController : ApiControllerBase
    {
        private readonly ITestModelService _service;

        public TestModelController(ITestModelService service)
        {
            _service = service;
        }

        [HttpGet("Getall")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<TestModelDto>))]
        public async Task<ActionResult<IEnumerable<TestModelDto>>> GetAll()
        {
            var results = await _service.GetAllAsync();
            return Ok(results);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(TestModelDto))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TestModelDto>> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null)
            {
                return NotFound(new { Message = $"Record with ID {id} not found." });
            }
            return Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(TestModelDto))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TestModelDto>> Create([FromForm] CreateProductRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string? documentPath = null;
            if (request.File != null && request.File.Length > 0)
            {
                var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "File", "Product");
                if (!Directory.Exists(uploadDir))
                {
                    Directory.CreateDirectory(uploadDir);
                }

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.File.FileName);
                var filePath = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.File.CopyToAsync(stream);
                }

                documentPath = $"/File/Product/{fileName}";
            }

            var dto = new CreateTestModelDto
            {
                Name = request.Name,
                Description = request.Description ?? string.Empty,
                Price = request.Price,
                Stock = request.Stock,
                CreatedBy = request.CreatedBy,
                DocumentPath = documentPath
            };

            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Updatex(int id, [FromForm] UpdateProductRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);  
            }

            var original = await _service.GetByIdAsync(id);
            if (original == null)
            {
                return NotFound(new { Message = $"Record with ID {id} not found." });
            }

            string? documentPath = original.DocumentPath;

            if (request.File != null && request.File.Length > 0)
            {
                var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "File", "Product");
                if (!Directory.Exists(uploadDir))
                {
                    Directory.CreateDirectory(uploadDir);
                }

                // If old image exists, try to delete it
                if (!string.IsNullOrEmpty(original.DocumentPath))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", original.DocumentPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        try { System.IO.File.Delete(oldFilePath); } catch {}
                    }
                }

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.File.FileName);
                var filePath = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.File.CopyToAsync(stream);
                }

                documentPath = $"/File/Product/{fileName}";
            }

            var dto = new UpdateTestModelDto
            {
                Name = request.Name,
                Description = request.Description ?? string.Empty,
                Price = request.Price,
                Stock = request.Stock,
                CreatedBy = request.CreatedBy,
                DocumentPath = documentPath
            };

            var updated = await _service.UpdateAsync(id, dto);
            if (!updated)
            {
                return NotFound(new { Message = $"Record with ID {id} not found." });
            }

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _service.DeleteAsync(id);
            if (!deleted)
            {
                return NotFound(new { Message = $"Record with ID {id} not found or could not be deleted." });
            }

            return NoContent();
        }

        [HttpPost("upload-image/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UploadProductImage(int id, IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { Message = "No file uploaded." });
            }

            // Verify product exists
            var product = await _service.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { Message = $"Product with ID {id} not found." });
            }

            // Path: wwwroot/File/Product
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "File", "Product");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var fileName = $"{id}.jpg";
            var filePath = Path.Combine(uploadDir, fileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relativePath = $"/File/Product/{fileName}";

            // Update database record with document path
            var updateDto = new UpdateTestModelDto
            {
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                CreatedBy = product.CreatedBy,
                DocumentPath = relativePath
            };

            await _service.UpdateAsync(id, updateDto);

            return Ok(new { FilePath = relativePath });
        }
    }

    public class CreateProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? CreatedBy { get; set; }
        public IFormFile? File { get; set; }
    }

    public class UpdateProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? CreatedBy { get; set; }
        public IFormFile? File { get; set; }
    }
}

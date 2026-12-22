
using ApiInventario.DTOs.Producto;
using ApiInventario.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiInventario.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductosController : ControllerBase
    {
        private readonly ProductoService _productoService;

        public ProductosController(ProductoService productoService)
        {
            _productoService = productoService;
        }

        // GET: api/Productos
        // Devuelve la lista completa para Inicio y Movimientos.
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var productos = await _productoService.GetAllAsync();

            return Ok(productos);
        }

        // GET: api/Productos/paginado
        // Devuelve productos aplicando búsqueda, filtros y paginación.
        [HttpGet("paginado")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] ProductoQueryDto filtros)
        {
            var productos = await _productoService.GetPagedAsync(filtros);

            return Ok(productos);
        }

        // GET: api/Productos/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var producto = await _productoService.GetByIdAsync(id);

            return producto is null
                ? Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Producto no encontrado")
                : Ok(producto);
        }

        // POST: api/Productos
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] ProductoCreateDto dto)
        {
            try
            {
                var result = await _productoService.CreateAsync(dto);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = result.Id },
                    result);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflicto de concurrencia",
                    detail: "El producto cambió durante la operación. Consulta su estado actual y vuelve a intentarlo.");
            }
        }

        // PUT: api/Productos/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] ProductoUpdateDto dto)
        {
            try
            {
                var result = await _productoService.UpdateAsync(id, dto);

                return result is null
                    ? Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Producto no encontrado")
                    : Ok(result);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflicto de concurrencia",
                    detail: "El producto cambió durante la operación. Consulta su estado actual y vuelve a intentarlo.");
            }
        }

        // DELETE: api/Productos/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await _productoService.DeleteAsync(id);

                return deleted
                    ? NoContent()
                    : Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Producto no encontrado");
            }
            catch (DbUpdateConcurrencyException)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflicto de concurrencia",
                    detail: "El producto cambió durante la operación. Consulta su estado actual y vuelve a intentarlo.");
            }
        }
    }
}

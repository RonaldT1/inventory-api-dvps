
using ApiInventario.Exceptions;
using ApiInventario.Data;
using ApiInventario.DTOs.Producto;
using ApiInventario.Models;
using Microsoft.EntityFrameworkCore;
using ApiInventario.DTOs.Common;

namespace ApiInventario.Services
{
    public class ProductoService
    {
        private readonly ApiInventarioDbContext _context;

        public ProductoService(ApiInventarioDbContext context)
        {
            _context = context;
        }

        public async Task<List<ProductoResponseDto>> GetAllAsync()
        {
            return await _context.Productos
                .Include(p => p.Categoria)
                .Select(p => MapToResponse(p))
                .ToListAsync();
        }

        public async Task<PagedResponseDto<ProductoResponseDto>> GetPagedAsync(
            ProductoQueryDto filtros)
        {
            // Consulta inicial: incluir productos activos e inactivos.
            var query = _context.Productos
                .AsNoTracking()
                .AsQueryable();

            // Aplicar búsqueda por nombre o código.
            if (!string.IsNullOrWhiteSpace(filtros.Search))
            {
                var search = filtros.Search.Trim().ToLower();

                query = query.Where(p =>
                    p.Nombre.ToLower().Contains(search) ||
                    p.Codigo.ToLower().Contains(search)
                );
            }

            // Filtrar por categoría cuando se proporcione.
            if (filtros.CategoriaId.HasValue)
            {
                query = query.Where(p =>
                    p.CategoriaId == filtros.CategoriaId.Value
                );
            }

            // Filtrar por estado, incluyendo false.
            if (filtros.IsActive.HasValue)
            {
                query = query.Where(p =>
                    p.IsActive == filtros.IsActive.Value
                );
            }

            // Contar los registros después de aplicar todos los filtros.
            var totalItems = await query.CountAsync();

            // Calcular el total de páginas.
            var totalPages = (int)Math.Ceiling(
                totalItems / (double)filtros.PageSize
            );

            // Calcular el desplazamiento evitando desbordamientos.
            var skip = (long)(filtros.Page - 1) * filtros.PageSize;

            List<ProductoResponseDto> items;

            if (skip > int.MaxValue)
            {
                items = new List<ProductoResponseDto>();
            }
            else
            {
                // Ordenar por nombre y después por ID.
                items = await query
                    .OrderBy(p => p.Nombre)
                    .ThenBy(p => p.Id)
                    .Skip((int)skip)
                    .Take(filtros.PageSize)
                    .Select(p => new ProductoResponseDto
                    {
                        Id = p.Id,
                        Nombre = p.Nombre,
                        Descripcion = p.Descripcion,
                        Codigo = p.Codigo,
                        Precio = p.Precio,
                        StockActual = p.StockActual,
                        CategoriaId = p.CategoriaId,
                        CategoriaNombre = p.Categoria.Nombre,
                        IsActive = p.IsActive,
                        CreatedAt = p.CreatedAt
                    })
                    .ToListAsync();
            }

            // Construir la respuesta paginada.
            return new PagedResponseDto<ProductoResponseDto>
            {
                Items = items,
                Page = filtros.Page,
                PageSize = filtros.PageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            };
        }

        public async Task<ProductoResponseDto?> GetByIdAsync(int id)
        {
            var producto = await _context.Productos
                .Include(p => p.Categoria)
                .FirstOrDefaultAsync(p => p.Id == id);

            return producto is null ? null : MapToResponse(producto);
        }

        public async Task<ProductoResponseDto> CreateAsync(ProductoCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Nombre))
                throw new BusinessRuleException("El nombre del producto es obligatorio.");

            if (await _context.Productos.AnyAsync(p => p.Nombre == dto.Nombre))
                throw new BusinessRuleException($"Ya existe un producto con el nombre '{dto.Nombre}'.", BusinessError.Conflict);

            if (dto.Precio <= 0)
                throw new BusinessRuleException("El precio debe ser mayor a 0.");

            if (!await _context.Categorias.AnyAsync(c => c.Id == dto.CategoriaId))
                throw new BusinessRuleException($"La categoría con Id {dto.CategoriaId} no existe.");

            if (await _context.Productos.AnyAsync(p => p.Codigo == dto.Codigo))
                throw new BusinessRuleException($"Ya existe un producto con el código '{dto.Codigo}'.", BusinessError.Conflict);

            var producto = new Producto
            {
                Nombre = dto.Nombre.Trim(),
                Descripcion = dto.Descripcion?.Trim(),
                Codigo = dto.Codigo.Trim(),
                Precio = dto.Precio,
                StockActual = 0,
                CategoriaId = dto.CategoriaId
            };

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();

            await _context.Entry(producto).Reference(p => p.Categoria).LoadAsync();
            return MapToResponse(producto);
        }

        public async Task<ProductoResponseDto?> UpdateAsync(int id, ProductoUpdateDto dto)
        {
            var producto = await _context.Productos
                .Include(p => p.Categoria)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (producto is null)
                return null;

            if (string.IsNullOrWhiteSpace(dto.Nombre))
                throw new BusinessRuleException("El nombre del producto es obligatorio.");

            if (dto.Precio <= 0)
                throw new BusinessRuleException("El precio debe ser mayor a 0.");

            if (!await _context.Categorias.AnyAsync(c => c.Id == dto.CategoriaId))
                throw new BusinessRuleException($"La categoría con Id {dto.CategoriaId} no existe.");

            producto.Nombre = dto.Nombre.Trim();
            producto.Descripcion = dto.Descripcion?.Trim();
            producto.Precio = dto.Precio;
            producto.CategoriaId = dto.CategoriaId;
            producto.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();

            await _context.Entry(producto).Reference(p => p.Categoria).LoadAsync();
            return MapToResponse(producto);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var producto = await _context.Productos
                .Include(p => p.Movimientos)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (producto is null)
                return false;

            if (producto.Movimientos.Count != 0)
                throw new BusinessRuleException("No se puede eliminar el producto porque tiene movimientos registrados. Considere desactivarlo.", BusinessError.Conflict);

            // Soft delete
            producto.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        private static ProductoResponseDto MapToResponse(Producto p) => new()
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            Codigo = p.Codigo,
            Precio = p.Precio,
            StockActual = p.StockActual,
            CategoriaId = p.CategoriaId,
            CategoriaNombre = p.Categoria.Nombre,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt
        };
    }
}

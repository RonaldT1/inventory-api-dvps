
using System.ComponentModel.DataAnnotations;

namespace ApiInventario.DTOs.Producto
{
    public class ProductoQueryDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor o igual a 1.")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
        public int PageSize { get; set; } = 10;

        public string? Search { get; set; }

        public int? CategoriaId { get; set; }

        public bool? IsActive { get; set; }
    }
}

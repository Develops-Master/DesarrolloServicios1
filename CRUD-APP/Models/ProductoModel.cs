using System.ComponentModel.DataAnnotations;

namespace CRUD_APP.Models
{
    public class ProductoModel
    {
        [Key]
        [Display(Name = "Id Producto")]
        public int idProducto { get; set; }

        [Display(Name = "Descripción")]
        [Required]
        public required string descripcion { get; set; }

        [Display(Name = "Und Medida")]
        [Required]
        public required string uMedida { get; set; }

        [Display(Name = "Precio Unitario")]
        public decimal precio { get; set; }

        [Display(Name = "Stock")]
        public int stock { get; set; }
    }
}

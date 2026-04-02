using System;
using System.Collections.Generic;

namespace CRUD_APP.Models
{
    public class ProductoIndexViewModel
    {
        public IEnumerable<ProductoModel> Productos { get; set; } = Array.Empty<ProductoModel>();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalItems { get; set; } = 0;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalItems / PageSize) : 0;
    }
}
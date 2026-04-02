using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using CRUD_APP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CRUD_APP.Controllers
{
    public class ProductoController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<ProductoController> _logger;

        public ProductoController(IConfiguration config, ILogger<ProductoController> logger)
        {
            _config = config;
            _logger = logger;
        }

        // Llama a dbo.usp_productos_search_paged para búsqueda/paginación
        private async Task<(List<ProductoModel> Items, int Total)> GetProductosSearchPagedAsync(int page, int pageSize, string? search, CancellationToken ct = default)
        {   
            var items = new List<ProductoModel>();
            int total = 0;

            var conn = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(conn))
                throw new InvalidOperationException("Connection string 'DefaultConnection' no configurada.");

            await using var cn = new SqlConnection(conn);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.usp_productos_search_paged", cn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add(new SqlParameter("@Page", SqlDbType.Int) { Value = page });
            cmd.Parameters.Add(new SqlParameter("@PageSize", SqlDbType.Int) { Value = pageSize });
            cmd.Parameters.Add(new SqlParameter("@Search", SqlDbType.VarChar, 100) { Value = (object?)search ?? DBNull.Value });

            var pTotal = new SqlParameter("@TotalCount", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pTotal);

            await using var dr = await cmd.ExecuteReaderAsync(ct);
            while (await dr.ReadAsync(ct))
            {
                items.Add(new ProductoModel
                {
                    idProducto = !dr.IsDBNull(0) ? dr.GetInt32(0) : 0,
                    descripcion = !dr.IsDBNull(1) ? dr.GetString(1) : string.Empty,
                    uMedida = !dr.IsDBNull(2) ? dr.GetString(2) : string.Empty,
                    precio = !dr.IsDBNull(3) ? dr.GetDecimal(3) : 0m,
                    stock = !dr.IsDBNull(4) ? dr.GetInt32(4) : 0
                });
            }

            await dr.CloseAsync();
            total = pTotal.Value != DBNull.Value && pTotal.Value != null ? Convert.ToInt32(pTotal.Value) : items.Count;
            return (items, total);
        }

        // Obtener un producto por id (usp_obtener_producto)
        private async Task<ProductoModel?> GetProductoByIdAsync(int id, CancellationToken ct = default)
        {
            var conn = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(conn))
                throw new InvalidOperationException("Connection string 'DefaultConnection' no configurada.");

            await using var cn = new SqlConnection(conn);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.usp_obtener_producto", cn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

            await using var dr = await cmd.ExecuteReaderAsync(ct);
            if (await dr.ReadAsync(ct))
            {
                var producto = new ProductoModel
                {
                    idProducto = !dr.IsDBNull(0) ? dr.GetInt32(0) : 0,
                    descripcion = !dr.IsDBNull(1) ? dr.GetString(1) : string.Empty,
                    uMedida = !dr.IsDBNull(2) ? dr.GetString(2) : string.Empty,
                    precio = !dr.IsDBNull(3) ? dr.GetDecimal(3) : 0m,
                    stock = !dr.IsDBNull(4) ? dr.GetInt32(4) : 0
                };
                return producto;
            }

            return null;
        }

        // Index con búsqueda opcional
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string? q = null, CancellationToken ct = default)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;

                var (items, total) = await GetProductosSearchPagedAsync(page, pageSize, q, ct);

                var vm = new ProductoIndexViewModel
                {
                    Productos = items,
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = total
                };

                ViewData["q"] = q;
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Index error");
                TempData["mensaje"] = "No se pudieron cargar los productos.";
                return View(new ProductoIndexViewModel());
            }
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductoModel obj, CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return View(obj);

            var conn = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(conn))
            {
                TempData["mensaje"] = "Configuración de BD incorrecta.";
                return RedirectToAction("Index");
            }

            await using var cn = new SqlConnection(conn);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.usp_insertar_producto", cn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@descripcion", SqlDbType.VarChar, 70) { Value = (object?)obj.descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@uMedida", SqlDbType.VarChar, 50) { Value = (object?)obj.uMedida ?? DBNull.Value });

            var pPrecio = new SqlParameter("@precio", SqlDbType.Decimal) { Value = obj.precio };
            pPrecio.Precision = 10; pPrecio.Scale = 2;
            cmd.Parameters.Add(pPrecio);

            cmd.Parameters.Add(new SqlParameter("@stock", SqlDbType.Int) { Value = obj.stock });

            await cmd.ExecuteNonQueryAsync(ct);
            TempData["mensaje"] = "Producto creado.";
            return RedirectToAction("Index");
        }

        // Details
        public async Task<IActionResult> Details(int id, CancellationToken ct = default)
        {
            var model = await GetProductoByIdAsync(id, ct);
            if (model == null) return NotFound();
            return View(model);
        }

        // Edit GET
        public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
        {
            var model = await GetProductoByIdAsync(id, ct);
            if (model == null) return NotFound();
            return View(model);
        }

        // Edit POST -> usp_actualizar_producto
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductoModel obj, CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return View(obj);

            var conn = _config.GetConnectionString("DefaultConnection");
            await using var cn = new SqlConnection(conn);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.usp_actualizar_producto", cn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idProducto", SqlDbType.Int) { Value = obj.idProducto });
            cmd.Parameters.Add(new SqlParameter("@descripcion", SqlDbType.VarChar, 70) { Value = (object?)obj.descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@uMedida", SqlDbType.VarChar, 50) { Value = (object?)obj.uMedida ?? DBNull.Value });
            var pPrecio = new SqlParameter("@precio", SqlDbType.Decimal) { Value = obj.precio }; pPrecio.Precision = 10; pPrecio.Scale = 2;
            cmd.Parameters.Add(pPrecio);
            cmd.Parameters.Add(new SqlParameter("@stock", SqlDbType.Int) { Value = obj.stock });

            await using var dr = await cmd.ExecuteReaderAsync(ct);
            // opcional: leer RowsAffected si el SP lo devuelve
            await dr.CloseAsync();

            TempData["mensaje"] = "Producto actualizado.";
            return RedirectToAction("Index");
        }

        // Delete GET (confirm)
        public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
        {
            var model = await GetProductoByIdAsync(id, ct);
            if (model == null) return NotFound();
            return View(model);
        }

        // Delete POST -> usp_eliminar_producto
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct = default)
        {
            var conn = _config.GetConnectionString("DefaultConnection");
            await using var cn = new SqlConnection(conn);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.usp_eliminar_producto", cn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idProducto", SqlDbType.Int) { Value = id });

            await using var dr = await cmd.ExecuteReaderAsync(ct);
            await dr.CloseAsync();

            TempData["mensaje"] = "Producto eliminado.";
            return RedirectToAction("Index");
        }
    }
}

-- Ejecutar en DB_NEGOCIOS
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- usp_obtener_producto
IF OBJECT_ID('dbo.usp_obtener_producto', 'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_obtener_producto;
GO
CREATE PROCEDURE dbo.usp_obtener_producto
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT idProducto, descripcion, 
           CASE WHEN COL_LENGTH('dbo.producto','uMedida') IS NOT NULL THEN uMedida
                WHEN COL_LENGTH('dbo.producto','uMedidad') IS NOT NULL THEN uMedidad
                ELSE '' END AS uMedida,
           precio, stock
    FROM dbo.producto
    WHERE idProducto = @Id;
END
GO

-- usp_actualizar_producto
IF OBJECT_ID('dbo.usp_actualizar_producto', 'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_actualizar_producto;
GO
CREATE PROCEDURE dbo.usp_actualizar_producto
    @idProducto INT,
    @descripcion VARCHAR(70),
    @uMedida VARCHAR(50),
    @precio DECIMAL(10,2),
    @stock INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.producto
    SET descripcion = @descripcion,
        uMedida = @uMedida,
        precio = @precio,
        stock = @stock
    WHERE idProducto = @idProducto;
    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

-- usp_eliminar_producto
IF OBJECT_ID('dbo.usp_eliminar_producto', 'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_eliminar_producto;
GO
CREATE PROCEDURE dbo.usp_eliminar_producto
    @idProducto INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.producto WHERE idProducto = @idProducto;
    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

-- usp_productos_search_paged (@Page,@PageSize,@Search,@TotalCount OUTPUT)
IF OBJECT_ID('dbo.usp_productos_search_paged', 'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_productos_search_paged;
GO
CREATE PROCEDURE dbo.usp_productos_search_paged
    @Page INT,
    @PageSize INT,
    @Search VARCHAR(100),
    @TotalCount INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @Search IS NULL SET @Search = '';

    SELECT @TotalCount = COUNT(1)
    FROM dbo.producto
    WHERE descripcion LIKE '%' + @Search + '%';

    SELECT idProducto,
           descripcion,
           CASE WHEN COL_LENGTH('dbo.producto','uMedida') IS NOT NULL THEN uMedida
                WHEN COL_LENGTH('dbo.producto','uMedidad') IS NOT NULL THEN uMedidad
                ELSE '' END AS uMedida,
           precio,
           stock
    FROM dbo.producto
    WHERE descripcion LIKE '%' + @Search + '%'
    ORDER BY idProducto
    OFFSET (@Page - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO
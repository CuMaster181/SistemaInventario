using System.Text.Json;
using System.Text.Json.Serialization;
using SistemaInventario.Models;

namespace SistemaInventario.Services
{
    /// <summary>
    /// Servicio central del inventario.
    /// Gestiona la lista de productos en memoria y su persistencia en productos.json.
    ///
    /// Flujo de persistencia:
    ///   Inicio → CargarDesdeArchivo() → operaciones CRUD → GuardarEnArchivo() automático
    ///
    /// Manejo de excepciones:
    ///   - FileNotFoundException  : archivo inexistente → se crea vacío
    ///   - JsonException          : JSON corrupto → se hace backup y se inicia limpio
    ///   - UnauthorizedAccessException: sin permisos → notifica al usuario
    ///   - IOException general    : otros errores de disco
    /// </summary>
    public class InventarioService
    {
        // ══════════════════════════════════════════════════════════
        // Configuración de persistencia
        // ══════════════════════════════════════════════════════════

        /// <summary>Nombre del archivo JSON donde se persisten los productos.</summary>
        private const string ARCHIVO_JSON = "productos.json";

        /// <summary>
        /// Opciones de serialización:
        ///   - Indented: JSON legible para humanos
        ///   - WriteIndented: formato bonito
        ///   - PropertyNameCaseInsensitive: tolerante al deserializar
        /// </summary>
        private static readonly JsonSerializerOptions _opcionesJson = new()
        {
            WriteIndented            = true,
            PropertyNameCaseInsensitive = true,
            Converters               = { new JsonStringEnumConverter() }
        };

        // ══════════════════════════════════════════════════════════
        // Estado en memoria
        // ══════════════════════════════════════════════════════════

        /// <summary>Lista principal de productos cargada en memoria desde el JSON.</summary>
        private List<Producto> _productos = new();

        /// <summary>Ruta absoluta del archivo JSON (junto al ejecutable).</summary>
        public string RutaArchivo { get; private set; }

        /// <summary>Último mensaje de error/operación para mostrar en la UI.</summary>
        public string UltimoMensaje { get; private set; } = string.Empty;

        // ══════════════════════════════════════════════════════════
        // Constructor — carga automática al iniciar
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Al instanciar el servicio se carga automáticamente el archivo JSON.
        /// Si no existe, se crea con datos de demostración.
        /// </summary>
        public InventarioService()
        {
            // Guardar junto al ejecutable (o en directorio de trabajo)
            RutaArchivo = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                ARCHIVO_JSON);

            CargarDesdeArchivo();
        }

        // ══════════════════════════════════════════════════════════
        // PERSISTENCIA — Guardar (Serialización JSON)
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Serializa la lista de productos a JSON y la escribe en disco.
        /// Se llama automáticamente después de cada operación CRUD.
        ///
        /// Excepciones manejadas:
        ///   - UnauthorizedAccessException: sin permisos de escritura
        ///   - IOException: disco lleno, ruta inválida, etc.
        /// </summary>
        /// <returns>True si se guardó correctamente; false si hubo error.</returns>
        public bool GuardarEnArchivo()
        {
            try
            {
                // Serializar: List<Producto> → string JSON formateado
                string json = JsonSerializer.Serialize(_productos, _opcionesJson);

                // Escritura atómica: primero a archivo temporal, luego renombramos
                // Esto evita corrupción si el proceso se interrumpe a mitad
                string rutaTemporal = RutaArchivo + ".tmp";
                File.WriteAllText(rutaTemporal, json, System.Text.Encoding.UTF8);
                File.Move(rutaTemporal, RutaArchivo, overwrite: true);

                UltimoMensaje = $"✔ Datos guardados en {ARCHIVO_JSON} ({_productos.Count} productos)";
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                UltimoMensaje = $"✖ Sin permisos para escribir en {RutaArchivo}: {ex.Message}";
                return false;
            }
            catch (IOException ex)
            {
                UltimoMensaje = $"✖ Error de disco al guardar: {ex.Message}";
                return false;
            }
            catch (JsonException ex)
            {
                UltimoMensaje = $"✖ Error al serializar JSON: {ex.Message}";
                return false;
            }
        }

        // ══════════════════════════════════════════════════════════
        // PERSISTENCIA — Cargar (Deserialización JSON)
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Deserializa el archivo JSON y carga los productos en memoria.
        /// Si el archivo no existe, lo crea con datos de demostración.
        /// Si el JSON está corrupto, hace backup y empieza limpio.
        ///
        /// Excepciones manejadas:
        ///   - FileNotFoundException  : no existe → crear nuevo
        ///   - JsonException          : JSON dañado → backup + reinicio
        ///   - UnauthorizedAccessException: sin permisos
        ///   - IOException            : otros errores
        /// </summary>
        public void CargarDesdeArchivo()
        {
            try
            {
                if (!File.Exists(RutaArchivo))
                {
                    // Archivo no existe → cargamos demo y guardamos por primera vez
                    UltimoMensaje = $"ℹ Archivo {ARCHIVO_JSON} no encontrado. Se creará uno nuevo.";
                    _productos = GenerarDatosDemo();
                    GuardarEnArchivo();
                    return;
                }

                // Leer el contenido del archivo
                string json = File.ReadAllText(RutaArchivo, System.Text.Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(json))
                {
                    // Archivo vacío → comenzar con demo
                    _productos = GenerarDatosDemo();
                    GuardarEnArchivo();
                    UltimoMensaje = "ℹ Archivo vacío. Se cargaron datos de demostración.";
                    return;
                }

                // ► DESERIALIZACIÓN JSON: string → List<Producto>
                var lista = JsonSerializer.Deserialize<List<Producto>>(json, _opcionesJson);
                _productos = lista ?? new List<Producto>();

                UltimoMensaje = $"✔ {_productos.Count} productos cargados desde {ARCHIVO_JSON}";
            }
            catch (FileNotFoundException)
            {
                // No debería llegar aquí por el File.Exists arriba, pero por seguridad:
                _productos = GenerarDatosDemo();
                GuardarEnArchivo();
                UltimoMensaje = "ℹ Archivo no encontrado. Se crearon datos de demostración.";
            }
            catch (JsonException ex)
            {
                // JSON corrupto → hacer backup y empezar limpio
                try
                {
                    string backup = RutaArchivo + $".bak_{DateTime.Now:yyyyMMdd_HHmmss}";
                    File.Copy(RutaArchivo, backup, overwrite: true);
                    UltimoMensaje = $"⚠ JSON corrupto. Backup guardado en {Path.GetFileName(backup)}. {ex.Message}";
                }
                catch { /* Si no se puede hacer backup, ignorar */ }

                _productos = GenerarDatosDemo();
                GuardarEnArchivo();
            }
            catch (UnauthorizedAccessException ex)
            {
                _productos = new List<Producto>();
                UltimoMensaje = $"✖ Sin permisos para leer {ARCHIVO_JSON}: {ex.Message}";
            }
            catch (IOException ex)
            {
                _productos = new List<Producto>();
                UltimoMensaje = $"✖ Error de E/S al cargar: {ex.Message}";
            }
            catch (Exception ex)
            {
                // Captura genérica como red de seguridad
                _productos = new List<Producto>();
                UltimoMensaje = $"✖ Error inesperado al cargar: {ex.GetType().Name} — {ex.Message}";
            }
        }

        // ══════════════════════════════════════════════════════════
        // CRUD — Agregar
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Agrega un nuevo producto al inventario y persiste automáticamente.
        /// Valida que el código no exista ya en el sistema.
        /// </summary>
        public (bool exito, string mensaje) Agregar(Producto producto)
        {
            try
            {
                // Validaciones de negocio
                if (string.IsNullOrWhiteSpace(producto.Codigo))
                    return (false, "El código del producto no puede estar vacío.");

                if (string.IsNullOrWhiteSpace(producto.Nombre))
                    return (false, "El nombre del producto no puede estar vacío.");

                if (producto.Precio < 0)
                    return (false, "El precio no puede ser negativo.");

                if (producto.Existencia < 0)
                    return (false, "La existencia no puede ser negativa.");

                // Verificar código único (case-insensitive)
                string codigoNorm = producto.Codigo.Trim().ToUpper();
                if (_productos.Any(p => p.Codigo.Equals(codigoNorm, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"Ya existe un producto con el código '{codigoNorm}'.");

                producto.Codigo            = codigoNorm;
                producto.FechaRegistro     = DateTime.Now;
                producto.UltimaModificacion = DateTime.Now;

                _productos.Add(producto);
                GuardarEnArchivo();  // ← Persistencia automática

                return (true, $"Producto '{producto.Nombre}' agregado correctamente.");
            }
            catch (Exception ex)
            {
                return (false, $"Error al agregar: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════
        // CRUD — Editar
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza los datos de un producto existente identificado por su código.
        /// Persiste automáticamente tras la modificación.
        /// </summary>
        public (bool exito, string mensaje) Editar(string codigoOriginal, Producto productoActualizado)
        {
            try
            {
                var existente = _productos.FirstOrDefault(p =>
                    p.Codigo.Equals(codigoOriginal, StringComparison.OrdinalIgnoreCase));

                if (existente is null)
                    return (false, $"No se encontró el producto con código '{codigoOriginal}'.");

                if (string.IsNullOrWhiteSpace(productoActualizado.Nombre))
                    return (false, "El nombre no puede estar vacío.");

                if (productoActualizado.Precio < 0)
                    return (false, "El precio no puede ser negativo.");

                if (productoActualizado.Existencia < 0)
                    return (false, "La existencia no puede ser negativa.");

                // Si cambia el código, verificar que el nuevo no exista
                string nuevoCodigo = productoActualizado.Codigo.Trim().ToUpper();
                if (!nuevoCodigo.Equals(codigoOriginal, StringComparison.OrdinalIgnoreCase) &&
                    _productos.Any(p => p.Codigo.Equals(nuevoCodigo, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"El código '{nuevoCodigo}' ya lo usa otro producto.");

                // Actualizar campos
                existente.Codigo             = nuevoCodigo;
                existente.Nombre             = productoActualizado.Nombre.Trim();
                existente.Precio             = productoActualizado.Precio;
                existente.Existencia         = productoActualizado.Existencia;
                existente.Categoria          = productoActualizado.Categoria.Trim();
                existente.UltimaModificacion = DateTime.Now;

                GuardarEnArchivo();  // ← Persistencia automática

                return (true, $"Producto '{existente.Nombre}' actualizado correctamente.");
            }
            catch (Exception ex)
            {
                return (false, $"Error al editar: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════
        // CRUD — Eliminar
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Elimina un producto del inventario por su código y persiste el cambio.
        /// </summary>
        public (bool exito, string mensaje) Eliminar(string codigo)
        {
            try
            {
                var producto = _productos.FirstOrDefault(p =>
                    p.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase));

                if (producto is null)
                    return (false, $"No se encontró el producto con código '{codigo}'.");

                _productos.Remove(producto);
                GuardarEnArchivo();  // ← Persistencia automática

                return (true, $"Producto '{producto.Nombre}' eliminado correctamente.");
            }
            catch (Exception ex)
            {
                return (false, $"Error al eliminar: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════
        // CRUD — Buscar / Listar
        // ══════════════════════════════════════════════════════════

        /// <summary>Retorna todos los productos ordenados por nombre.</summary>
        public List<Producto> ObtenerTodos() =>
            _productos.OrderBy(p => p.Nombre).ToList();

        /// <summary>
        /// Búsqueda en tiempo real por código, nombre o categoría.
        /// Case-insensitive. Retorna lista filtrada ordenada por nombre.
        /// </summary>
        public List<Producto> Buscar(string termino)
        {
            if (string.IsNullOrWhiteSpace(termino))
                return ObtenerTodos();

            string t = termino.Trim().ToLower();

            return _productos
                .Where(p =>
                    p.Codigo.ToLower().Contains(t)   ||
                    p.Nombre.ToLower().Contains(t)   ||
                    p.Categoria.ToLower().Contains(t))
                .OrderBy(p => p.Nombre)
                .ToList();
        }

        /// <summary>Busca un producto exacto por código. Retorna null si no existe.</summary>
        public Producto? BuscarPorCodigo(string codigo) =>
            _productos.FirstOrDefault(p =>
                p.Codigo.Equals(codigo.Trim(), StringComparison.OrdinalIgnoreCase));

        // ══════════════════════════════════════════════════════════
        // ESTADÍSTICAS
        // ══════════════════════════════════════════════════════════

        /// <summary>Total de productos registrados.</summary>
        public int TotalProductos => _productos.Count;

        /// <summary>Suma de todas las existencias.</summary>
        public int TotalUnidades => _productos.Sum(p => p.Existencia);

        /// <summary>Valor total del inventario (suma de Precio × Existencia).</summary>
        public decimal ValorTotalInventario => _productos.Sum(p => p.ValorTotal);

        /// <summary>Precio promedio de todos los productos.</summary>
        public decimal PrecioPromedio =>
            _productos.Count > 0 ? _productos.Average(p => p.Precio) : 0;

        /// <summary>Productos con existencia cero.</summary>
        public int ProductosSinStock => _productos.Count(p => p.Existencia == 0);

        /// <summary>Productos con existencia entre 1 y 5 (stock bajo).</summary>
        public int ProductosStockBajo => _productos.Count(p => p.Existencia is > 0 and <= 5);

        /// <summary>Lista de categorías únicas registradas.</summary>
        public List<string> Categorias =>
            _productos.Select(p => p.Categoria).Distinct().OrderBy(c => c).ToList();

        /// <summary>Producto más caro del inventario.</summary>
        public Producto? ProductoMasCaro =>
            _productos.OrderByDescending(p => p.Precio).FirstOrDefault();

        /// <summary>Producto con mayor valor en inventario (precio × existencia).</summary>
        public Producto? MayorValorInventario =>
            _productos.OrderByDescending(p => p.ValorTotal).FirstOrDefault();

        // ══════════════════════════════════════════════════════════
        // DATOS DE DEMOSTRACIÓN
        // ══════════════════════════════════════════════════════════

        /// <summary>Genera productos de ejemplo para el primer arranque.</summary>
        private static List<Producto> GenerarDatosDemo() => new()
        {
            new("ELEC001", "Laptop Dell Inspiron 15",      18_500m,  12, "Electrónica"),
            new("ELEC002", "Monitor LG 27\" 4K",            6_200m,   8, "Electrónica"),
            new("ELEC003", "Teclado Mecánico Redragon",     1_350m,  25, "Electrónica"),
            new("ELEC004", "Mouse Inalámbrico Logitech",      890m,  30, "Electrónica"),
            new("ELEC005", "Audífonos Sony WH-1000XM5",    4_800m,   3, "Electrónica"),
            new("OFIC001", "Silla Ergonómica de Oficina",   4_500m,   5, "Mobiliario"),
            new("OFIC002", "Escritorio de Madera 120cm",    3_200m,   2, "Mobiliario"),
            new("OFIC003", "Lámpara LED de Escritorio",       450m,  40, "Mobiliario"),
            new("SOFT001", "Licencia Microsoft Office 365", 2_100m,  50, "Software"),
            new("SOFT002", "Antivirus Kaspersky 1 año",       650m,  20, "Software"),
            new("PERI001", "Impresora HP LaserJet Pro",     5_800m,   0, "Periféricos"),
            new("PERI002", "Webcam Full HD Logitech C920",  1_750m,  15, "Periféricos"),
            new("PERI003", "Hub USB-C 7 puertos",             780m,  18, "Periféricos"),
            new("REDES01", "Router WiFi 6 TP-Link",         1_990m,   7, "Redes"),
            new("REDES02", "Switch 24 puertos Cisco",        9_400m,   1, "Redes"),
        };
    }
}

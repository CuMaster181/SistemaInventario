using System.Text.Json.Serialization;

namespace SistemaInventario.Models
{
    /// <summary>
    /// Representa un producto dentro del inventario.
    /// Esta clase se serializa/deserializa automáticamente hacia/desde productos.json.
    /// </summary>
    public class Producto
    {
        // ══════════════════════════════════════════════════════════
        // Propiedades (serializables con System.Text.Json)
        // ══════════════════════════════════════════════════════════

        /// <summary>Código único del producto. Clave de identificación.</summary>
        [JsonPropertyName("codigo")]
        public string Codigo { get; set; } = string.Empty;

        /// <summary>Nombre descriptivo del producto.</summary>
        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>Precio unitario de venta en pesos mexicanos.</summary>
        [JsonPropertyName("precio")]
        public decimal Precio { get; set; }

        /// <summary>Unidades disponibles en almacén.</summary>
        [JsonPropertyName("existencia")]
        public int Existencia { get; set; }

        /// <summary>Categoría del producto para agrupación y filtrado.</summary>
        [JsonPropertyName("categoria")]
        public string Categoria { get; set; } = "General";

        /// <summary>Fecha y hora en que se registró el producto por primera vez.</summary>
        [JsonPropertyName("fechaRegistro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        /// <summary>Fecha y hora de la última modificación del producto.</summary>
        [JsonPropertyName("ultimaModificacion")]
        public DateTime UltimaModificacion { get; set; } = DateTime.Now;

        // ══════════════════════════════════════════════════════════
        // Propiedades calculadas (no serializadas)
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// Valor total del producto en inventario (Precio × Existencia).
        /// No se persiste; se recalcula en tiempo de ejecución.
        /// </summary>
        [JsonIgnore]
        public decimal ValorTotal => Precio * Existencia;

        /// <summary>
        /// Estado del stock según las existencias actuales.
        /// </summary>
        [JsonIgnore]
        public string EstadoStock =>
            Existencia == 0 ? "Sin stock" :
            Existencia <= 5 ? "Stock bajo" :
            Existencia <= 20 ? "Normal" : "Abundante";

        // ══════════════════════════════════════════════════════════
        // Constructor
        // ══════════════════════════════════════════════════════════

        /// <summary>Constructor sin parámetros requerido por el serializador JSON.</summary>
        public Producto() { }

        /// <summary>Constructor completo para crear productos de forma programática.</summary>
        public Producto(string codigo, string nombre, decimal precio, int existencia, string categoria = "General")
        {
            Codigo             = codigo.Trim().ToUpper();
            Nombre             = nombre.Trim();
            Precio             = precio;
            Existencia         = existencia;
            Categoria          = categoria.Trim();
            FechaRegistro      = DateTime.Now;
            UltimaModificacion = DateTime.Now;
        }

        /// <summary>Representación de texto del producto para listas y logs.</summary>
        public override string ToString() =>
            $"[{Codigo}] {Nombre} — ${Precio:N2} (Exist: {Existencia})";
    }
}

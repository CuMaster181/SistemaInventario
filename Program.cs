namespace SistemaInventario
{
    /// <summary>
    /// Punto de entrada — Sistema de Inventario Persistente (.NET 8 Windows Forms)
    /// Al iniciar, InventarioService carga automáticamente productos.json.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.Run(new FormPrincipal());
        }
    }
}

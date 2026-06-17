using SistemaInventario.Models;
using SistemaInventario.Services;
using SistemaInventario.Forms;

namespace SistemaInventario
{
    /// <summary>
    /// Formulario principal del Sistema de Inventario Persistente.
    ///
    /// Funciones principales:
    ///   ► CRUD completo (Agregar, Editar, Eliminar, Buscar)
    ///   ► Buscador en tiempo real
    ///   ► DataGridView con colores por estado de stock
    ///   ► Panel de estadísticas
    ///   ► Indicador de archivo JSON (ruta y estado)
    /// </summary>
    public class FormPrincipal : Form
    {
        // ── Servicios ──
        private readonly InventarioService _servicio = new();

        // ── Controles principales ──
        private DataGridView dgv          = null!;
        private TextBox      txtBuscar    = null!;
        private Label        lblStatus    = null!;
        private Label        lblArchivo   = null!;
        private System.Windows.Forms.Timer timerStatus = null!;

        // Tarjetas de estadísticas
        private Label lblStatTotal    = null!;
        private Label lblStatValor    = null!;
        private Label lblStatSinStock = null!;
        private Label lblStatBajo     = null!;
        private Label lblStatUnidades = null!;
        private Label lblStatPromedio = null!;

        // Botones
        private Button btnAgregar   = null!;
        private Button btnEditar    = null!;
        private Button btnEliminar  = null!;
        private Button btnExportar  = null!;
        private Button btnRefrescar = null!;

        // ══════════════════════════════════════════════════════════
        // Constructor
        // ══════════════════════════════════════════════════════════

        public FormPrincipal()
        {
            Build();
            MostrarStatus(_servicio.UltimoMensaje);
            RefrescarTodo();
        }

        // ══════════════════════════════════════════════════════════
        // Construcción de la UI
        // ══════════════════════════════════════════════════════════

        private void Build()
        {
            Text          = "📦  Sistema de Inventario Persistente";
            Size          = new Size(1140, 700);
            MinimumSize   = new Size(1000, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor     = Color.FromArgb(242, 244, 250);
            Font          = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildSidebar();
            BuildToolbar();
            BuildGrid();
            BuildStatusBar();
        }

        // ─── Encabezado ───
        private void BuildHeader()
        {
            var pnl = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(22, 52, 105) };

            var lblTit = new Label
            {
                Text = "  📦  SISTEMA DE INVENTARIO PERSISTENTE",
                ForeColor = Color.White, Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                Location = new Point(0, 12), AutoSize = true
            };
            var lblSub = new Label
            {
                Text = "  Datos persistidos automáticamente en productos.json",
                ForeColor = Color.FromArgb(170, 195, 240),
                Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                Location = new Point(0, 38), AutoSize = true
            };
            pnl.Controls.AddRange(new Control[] { lblTit, lblSub });
            Controls.Add(pnl);
        }

        // ─── Panel lateral: estadísticas ───
        private void BuildSidebar()
        {
            var sidebar = new Panel
            {
                Dock = DockStyle.Right, Width = 220,
                BackColor = Color.White,
                Padding   = new Padding(12)
            };
            sidebar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(220, 224, 235)),
                    0, 0, 0, sidebar.Height);

            var lblTitulo = new Label
            {
                Text = "📊  Estadísticas",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 52, 105),
                Location = new Point(12, 10), AutoSize = true
            };
            sidebar.Controls.Add(lblTitulo);

            // Tarjetas de estadísticas
            int y = 42;
            lblStatTotal    = AgregarStat(sidebar, "Total de productos",    "—", Color.FromArgb(22, 52, 105),  y); y += 72;
            lblStatValor    = AgregarStat(sidebar, "Valor total inventario","—", Color.FromArgb(20, 115, 55),  y); y += 72;
            lblStatUnidades = AgregarStat(sidebar, "Total de unidades",     "—", Color.FromArgb(80, 60, 150),  y); y += 72;
            lblStatPromedio = AgregarStat(sidebar, "Precio promedio",       "—", Color.FromArgb(100, 90, 20),  y); y += 72;
            lblStatSinStock = AgregarStat(sidebar, "Sin stock",             "—", Color.FromArgb(185, 30, 30),  y); y += 72;
            lblStatBajo     = AgregarStat(sidebar, "Stock bajo (≤5)",       "—", Color.FromArgb(185, 110, 0),  y);

            // Separador + info archivo
            y += 80;
            var sepLine = new Panel
            {
                Location = new Point(8, y), Size = new Size(196, 1),
                BackColor = Color.FromArgb(220, 224, 235)
            };
            sidebar.Controls.Add(sepLine);
            y += 10;

            var lblArchivoTit = new Label
            {
                Text = "📄 Archivo de datos:",
                Location = new Point(8, y), AutoSize = true,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Color.Gray
            };
            y += 18;
            lblArchivo = new Label
            {
                Text = "productos.json",
                Location = new Point(8, y), AutoSize = false, Size = new Size(200, 36),
                Font = new Font("Consolas", 7.5f),
                ForeColor = Color.FromArgb(40, 100, 160),
                AutoEllipsis = true
            };
            sidebar.Controls.AddRange(new Control[] { sepLine, lblArchivoTit, lblArchivo });

            Controls.Add(sidebar);
        }

        // ─── Barra de herramientas ───
        private void BuildToolbar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top, Height = 52, BackColor = Color.FromArgb(248, 249, 252)
            };
            bar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(218, 222, 234)),
                    0, bar.Height - 1, bar.Width, bar.Height - 1);

            // Buscador
            var lblBus = new Label
            {
                Text = "🔍", Location = new Point(14, 16), AutoSize = true,
                Font = new Font("Segoe UI", 12f)
            };
            txtBuscar = new TextBox
            {
                Location = new Point(36, 14), Size = new Size(260, 24),
                Font = new Font("Segoe UI", 10f),
                PlaceholderText = "Buscar por código, nombre o categoría..."
            };
            txtBuscar.TextChanged += (_, _) => FiltrarGrid();

            var btnLimpiar = new Button
            {
                Text = "✕", Location = new Point(298, 14), Size = new Size(26, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(235, 238, 245),
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8f)
            };
            btnLimpiar.FlatAppearance.BorderSize = 0;
            btnLimpiar.Click += (_, _) => txtBuscar.Clear();

            var sep1 = new Panel { Location = new Point(340, 10), Size = new Size(1, 30), BackColor = Color.FromArgb(200, 205, 220) };

            // Botones CRUD
            btnAgregar  = MkBtn("➕  Agregar",  360, Color.FromArgb(22, 52, 105));
            btnEditar   = MkBtn("✏️  Editar",    476, Color.FromArgb(60, 110, 170));
            btnEliminar = MkBtn("🗑  Eliminar",  592, Color.FromArgb(185, 35, 35));
            btnRefrescar = MkBtn("🔄  Refrescar", 708, Color.FromArgb(80, 80, 100));
            btnExportar = MkBtn("📋  Ver JSON",  824, Color.FromArgb(40, 130, 80));

            btnAgregar.Click   += BtnAgregar_Click;
            btnEditar.Click    += BtnEditar_Click;
            btnEliminar.Click  += BtnEliminar_Click;
            btnRefrescar.Click += (_, _) => { _servicio.CargarDesdeArchivo(); RefrescarTodo(); MostrarStatus("Datos recargados desde disco."); };
            btnExportar.Click  += BtnVerJson_Click;

            bar.Controls.AddRange(new Control[]
                { lblBus, txtBuscar, btnLimpiar, sep1,
                  btnAgregar, btnEditar, btnEliminar, btnRefrescar, btnExportar });
            Controls.Add(bar);
        }

        // ─── DataGridView ───
        private void BuildGrid()
        {
            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows    = false,
                AllowUserToDeleteRows = false,
                ReadOnly              = true,
                SelectionMode         = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect           = false,
                BackgroundColor       = Color.White,
                BorderStyle           = BorderStyle.None,
                RowHeadersVisible     = false,
                GridColor             = Color.FromArgb(230, 233, 242),
                Font                  = new Font("Segoe UI", 9.5f),
                AutoSizeColumnsMode   = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing,
                ColumnHeadersHeight   = 38
            };

            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(22, 52, 105), ForeColor = Color.White,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding   = new Padding(6, 0, 0, 0)
            };
            dgv.EnableHeadersVisualStyles = false;

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                SelectionBackColor = Color.FromArgb(200, 215, 245),
                SelectionForeColor = Color.FromArgb(15, 30, 70),
                Padding            = new Padding(4, 2, 4, 2)
            };
            dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor          = Color.FromArgb(246, 248, 254),
                SelectionBackColor = Color.FromArgb(200, 215, 245),
                SelectionForeColor = Color.FromArgb(15, 30, 70)
            };

            dgv.CellDoubleClick    += (_, _) => BtnEditar_Click(null, EventArgs.Empty);
            dgv.SelectionChanged   += (_, _) => ActualizarEstadoBotones();
            dgv.CellFormatting     += Dgv_CellFormatting;

            Controls.Add(dgv);
        }

        // ─── Barra de estado inferior ───
        private void BuildStatusBar()
        {
            var bar = new Panel { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.FromArgb(230, 234, 245) };
            bar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(200, 206, 225)), 0, 0, bar.Width, 0);

            lblStatus = new Label
            {
                Location = new Point(10, 6), AutoSize = false, Size = new Size(700, 18),
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(50, 70, 120)
            };

            var lblVer = new Label
            {
                Text = "v1.0  —  .NET 8  |  System.Text.Json",
                Location = new Point(bar.Width - 280, 6), Anchor = AnchorStyles.Right | AnchorStyles.Top,
                AutoSize = true, Font = new Font("Segoe UI", 8f), ForeColor = Color.Gray
            };

            bar.Controls.AddRange(new Control[] { lblStatus, lblVer });
            Controls.Add(bar);

            timerStatus = new System.Windows.Forms.Timer { Interval = 5000 };
            timerStatus.Tick += (_, _) => { lblStatus.ForeColor = Color.FromArgb(50, 70, 120); timerStatus.Stop(); };
        }

        // ══════════════════════════════════════════════════════════
        // ACTUALIZACIÓN DE LA UI
        // ══════════════════════════════════════════════════════════

        /// <summary>Recarga la grilla, estadísticas y ruta del archivo.</summary>
        private void RefrescarTodo()
        {
            FiltrarGrid();
            ActualizarEstadisticas();
            ActualizarEstadoBotones();
            lblArchivo.Text = _servicio.RutaArchivo;
        }

        /// <summary>
        /// Filtra y muestra los productos en el DataGridView.
        /// Aplica búsqueda en tiempo real usando el texto del buscador.
        /// </summary>
        private void FiltrarGrid()
        {
            var lista = string.IsNullOrWhiteSpace(txtBuscar.Text)
                ? _servicio.ObtenerTodos()
                : _servicio.Buscar(txtBuscar.Text);

            ConstruirColumnas();

            dgv.Rows.Clear();

            foreach (var p in lista)
            {
                dgv.Rows.Add(
                    p.Codigo,
                    p.Nombre,
                    p.Categoria,
                    $"${p.Precio:N2}",
                    p.Existencia,
                    $"${p.ValorTotal:N2}",
                    p.EstadoStock,
                    p.UltimaModificacion.ToString("dd/MM/yyyy HH:mm")
                );
            }

            MostrarStatus($"{lista.Count} producto(s) mostrado(s)  —  Total en sistema: {_servicio.TotalProductos}");
        }

        /// <summary>Define las columnas del DataGridView (se recrea al filtrar).</summary>
        private void ConstruirColumnas()
        {
            dgv.Columns.Clear();

            var cols = new[]
            {
                ("Código",          "colCodigo",   60),
                ("Nombre",          "colNombre",   160),
                ("Categoría",       "colCat",      90),
                ("Precio",          "colPrecio",   80),
                ("Existencia",      "colExist",    70),
                ("Valor Inventario","colValor",    100),
                ("Estado",          "colEstado",   90),
                ("Últ. Modificación","colFecha",   120)
            };

            foreach (var (header, name, w) in cols)
            {
                var col = new DataGridViewTextBoxColumn
                {
                    HeaderText = header, Name = name
                };
                // Precio, Valor y Existencia: alineación derecha
                if (name is "colPrecio" or "colValor" or "colExist")
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

                dgv.Columns.Add(col);
            }

            dgv.Columns["colNombre"].AutoSizeMode   = DataGridViewAutoSizeColumnMode.Fill;
            dgv.Columns["colCodigo"].AutoSizeMode   = DataGridViewAutoSizeColumnMode.AllCells;
            dgv.Columns["colEstado"].AutoSizeMode   = DataGridViewAutoSizeColumnMode.AllCells;
        }

        /// <summary>Coloreado condicional de celdas según el estado del stock.</summary>
        private void Dgv_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgv.Columns[e.ColumnIndex].Name != "colEstado") return;

            string? val = e.Value?.ToString();
            e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            (e.CellStyle.ForeColor, e.CellStyle.BackColor) = val switch
            {
                "Sin stock"   => (Color.FromArgb(160, 20, 20), Color.FromArgb(255, 230, 230)),
                "Stock bajo"  => (Color.FromArgb(160, 90,  0), Color.FromArgb(255, 240, 205)),
                "Abundante"   => (Color.FromArgb(20, 110, 50), Color.FromArgb(225, 250, 225)),
                _             => (Color.FromArgb(30, 80, 140), Color.FromArgb(235, 243, 255))
            };
        }

        /// <summary>Actualiza las tarjetas de estadísticas.</summary>
        private void ActualizarEstadisticas()
        {
            lblStatTotal.Text    = _servicio.TotalProductos.ToString("N0");
            lblStatValor.Text    = $"${_servicio.ValorTotalInventario:N2}";
            lblStatUnidades.Text = _servicio.TotalUnidades.ToString("N0");
            lblStatPromedio.Text = $"${_servicio.PrecioPromedio:N2}";
            lblStatSinStock.Text = _servicio.ProductosSinStock.ToString();
            lblStatBajo.Text     = _servicio.ProductosStockBajo.ToString();

            lblStatSinStock.ForeColor = _servicio.ProductosSinStock > 0
                ? Color.FromArgb(185, 30, 30) : Color.FromArgb(20, 110, 50);
            lblStatBajo.ForeColor = _servicio.ProductosStockBajo > 0
                ? Color.FromArgb(185, 110, 0) : Color.FromArgb(20, 110, 50);
        }

        private void ActualizarEstadoBotones()
        {
            bool sel = dgv.SelectedRows.Count > 0;
            btnEditar.Enabled   = sel;
            btnEliminar.Enabled = sel;
        }

        // ══════════════════════════════════════════════════════════
        // CRUD — Eventos
        // ══════════════════════════════════════════════════════════

        private void BtnAgregar_Click(object? s, EventArgs e)
        {
            using var form = new FormProducto(_servicio.Categorias);
            if (form.ShowDialog(this) != DialogResult.OK || form.ProductoResultante is null) return;

            var (ok, msg) = _servicio.Agregar(form.ProductoResultante);
            MostrarStatus(msg, ok);
            if (ok) RefrescarTodo();
        }

        private void BtnEditar_Click(object? s, EventArgs e)
        {
            if (dgv.SelectedRows.Count == 0) return;

            string codigo  = dgv.SelectedRows[0].Cells["colCodigo"].Value?.ToString() ?? "";
            var    producto = _servicio.BuscarPorCodigo(codigo);
            if (producto is null) { MostrarStatus($"Producto '{codigo}' no encontrado.", false); return; }

            using var form = new FormProducto(_servicio.Categorias, producto);
            if (form.ShowDialog(this) != DialogResult.OK || form.ProductoResultante is null) return;

            var (ok, msg) = _servicio.Editar(codigo, form.ProductoResultante);
            MostrarStatus(msg, ok);
            if (ok) RefrescarTodo();
        }

        private void BtnEliminar_Click(object? s, EventArgs e)
        {
            if (dgv.SelectedRows.Count == 0) return;

            string codigo = dgv.SelectedRows[0].Cells["colCodigo"].Value?.ToString() ?? "";
            string nombre = dgv.SelectedRows[0].Cells["colNombre"].Value?.ToString() ?? "";

            var confirm = MessageBox.Show(
                $"¿Eliminar el producto?\n\n  [{codigo}]  {nombre}\n\nEsta acción no se puede deshacer.",
                "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes) return;

            var (ok, msg) = _servicio.Eliminar(codigo);
            MostrarStatus(msg, ok);
            if (ok) RefrescarTodo();
        }

        /// <summary>Muestra el contenido actual del archivo JSON en un visor de texto.</summary>
        private void BtnVerJson_Click(object? s, EventArgs e)
        {
            try
            {
                if (!File.Exists(_servicio.RutaArchivo))
                { MostrarStatus("El archivo JSON no existe aún.", false); return; }

                string json = File.ReadAllText(_servicio.RutaArchivo);

                using var visor = new Form
                {
                    Text = $"📄 {Path.GetFileName(_servicio.RutaArchivo)}  —  Contenido JSON",
                    Size = new Size(680, 520), StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(30, 32, 40), Font = new Font("Consolas", 9.5f)
                };

                var txt = new RichTextBox
                {
                    Dock = DockStyle.Fill, Text = json, ReadOnly = true,
                    BackColor = Color.FromArgb(30, 32, 40), ForeColor = Color.FromArgb(190, 215, 255),
                    Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.None,
                    ScrollBars = RichTextBoxScrollBars.Both, WordWrap = false
                };

                var bar = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.FromArgb(22, 52, 105) };
                var btnCopy = new Button
                {
                    Text = "📋 Copiar", Location = new Point(8, 6), Size = new Size(90, 24),
                    BackColor = Color.FromArgb(50, 90, 160), ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btnCopy.FlatAppearance.BorderSize = 0;
                btnCopy.Click += (_, _) => { Clipboard.SetText(json); };

                var lblInfo = new Label
                {
                    Text = $"  {_servicio.RutaArchivo}  ({json.Length:N0} bytes)",
                    ForeColor = Color.FromArgb(180, 200, 240), Location = new Point(108, 10),
                    AutoSize = true, Font = new Font("Segoe UI", 8.5f)
                };

                bar.Controls.AddRange(new Control[] { btnCopy, lblInfo });
                visor.Controls.AddRange(new Control[] { txt, bar });
                visor.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MostrarStatus($"Error al abrir JSON: {ex.Message}", false);
            }
        }

        // ══════════════════════════════════════════════════════════
        // HELPERS DE UI
        // ══════════════════════════════════════════════════════════

        private void MostrarStatus(string msg, bool? exito = null)
        {
            lblStatus.Text = msg;
            lblStatus.ForeColor = exito switch
            {
                true  => Color.FromArgb(20, 110, 50),
                false => Color.FromArgb(180, 30, 30),
                null  => Color.FromArgb(50, 70, 120)
            };
            timerStatus.Stop();
            timerStatus.Start();
        }

        private static Button MkBtn(string texto, int x, Color bg)
        {
            var b = new Button
            {
                Text = texto, Location = new Point(x, 11), Size = new Size(106, 30),
                BackColor = bg, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static Label AgregarStat(Panel parent, string titulo, string valor, Color acento, int y)
        {
            var pnl = new Panel { Location = new Point(8, y), Size = new Size(196, 60), BackColor = Color.White };
            pnl.Paint += (s, e) =>
            {
                e.Graphics.FillRectangle(new SolidBrush(acento), 0, 0, 4, pnl.Height);
                ControlPaint.DrawBorder(e.Graphics, pnl.ClientRectangle,
                    Color.FromArgb(220, 224, 235), ButtonBorderStyle.Solid);
            };

            var lTit = new Label
            {
                Text = titulo, Location = new Point(10, 6), AutoSize = false, Size = new Size(180, 16),
                Font = new Font("Segoe UI", 7.5f), ForeColor = Color.Gray
            };
            var lVal = new Label
            {
                Text = valor, Name = "val", Location = new Point(10, 24), AutoSize = false, Size = new Size(180, 28),
                Font = new Font("Segoe UI", 14f, FontStyle.Bold), ForeColor = acento, AutoEllipsis = true
            };
            pnl.Controls.AddRange(new Control[] { lTit, lVal });
            parent.Controls.Add(pnl);
            return lVal;
        }
    }
}

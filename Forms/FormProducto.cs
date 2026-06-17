using SistemaInventario.Models;

namespace SistemaInventario.Forms
{
    /// <summary>
    /// Formulario modal para agregar o editar un producto.
    /// Valida todos los campos antes de confirmar.
    /// </summary>
    public class FormProducto : Form
    {
        // ── Estado ──
        public Producto? ProductoResultante { get; private set; }
        private readonly Producto? _productoEditar;
        private readonly bool      _modoEdicion;
        private readonly List<string> _categorias;

        // ── Controles ──
        private TextBox       txtCodigo     = null!;
        private TextBox       txtNombre     = null!;
        private TextBox       txtPrecio     = null!;
        private NumericUpDown nudExistencia = null!;
        private ComboBox      cboCat        = null!;
        private Label         lblValorTotal = null!;
        private Label         lblEstado     = null!;
        private Button        btnGuardar    = null!;
        private Button        btnCancelar   = null!;
        private Label         lblError      = null!;

        public FormProducto(List<string> categorias, Producto? productoEditar = null)
        {
            _categorias    = categorias;
            _productoEditar = productoEditar;
            _modoEdicion   = productoEditar is not null;
            Build();
            if (_modoEdicion) PrecargarDatos();
        }

        private void Build()
        {
            // ─── Ventana ───
            Text            = _modoEdicion ? "✏️  Editar Producto" : "➕  Nuevo Producto";
            Size            = new Size(480, 500);
            StartPosition   = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox     = false;
            MinimizeBox     = false;
            BackColor       = Color.FromArgb(248, 249, 252);
            Font            = new Font("Segoe UI", 9.5f);

            // ─── Banda superior ───
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top, Height = 60,
                BackColor = Color.FromArgb(22, 52, 105)
            };
            pnlTop.Controls.Add(new Label
            {
                Text = _modoEdicion ? "  ✏️  Editar Producto" : "  ➕  Nuevo Producto",
                ForeColor = Color.White, Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
            });

            // ─── Panel de campos ───
            var grp = new Panel
            {
                Location  = new Point(24, 76),
                Size      = new Size(420, 320),
                BackColor = Color.White,
                Padding   = new Padding(0)
            };
            grp.Paint += (s, e) =>
                ControlPaint.DrawBorder(e.Graphics, grp.ClientRectangle,
                    Color.FromArgb(220, 225, 235), ButtonBorderStyle.Solid);

            // ─── Campo: Código ───
            int y = 18;
            grp.Controls.Add(MkLabel("Código *", 16, y));
            txtCodigo = MkTextBox(16, y + 22, 160);
            txtCodigo.CharacterCasing = CharacterCasing.Upper;
            txtCodigo.PlaceholderText = "Ej. PROD001";
            if (_modoEdicion) txtCodigo.ReadOnly = true;
            grp.Controls.Add(txtCodigo);

            grp.Controls.Add(MkLabel("Categoría *", 200, y));
            cboCat = new ComboBox
            {
                Location = new Point(200, y + 22), Size = new Size(200, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            foreach (string c in _categorias) cboCat.Items.Add(c);
            if (!_categorias.Contains("General")) cboCat.Items.Add("General");
            cboCat.Items.Add("+ Nueva categoría...");
            cboCat.SelectedIndex = 0;
            cboCat.SelectedIndexChanged += CboCat_Changed;
            grp.Controls.Add(cboCat);

            // ─── Campo: Nombre ───
            y += 60;
            grp.Controls.Add(MkLabel("Nombre del Producto *", 16, y));
            txtNombre = MkTextBox(16, y + 22, 384);
            txtNombre.PlaceholderText = "Descripción del producto";
            grp.Controls.Add(txtNombre);

            // ─── Campo: Precio ───
            y += 60;
            grp.Controls.Add(MkLabel("Precio Unitario ($) *", 16, y));
            txtPrecio = MkTextBox(16, y + 22, 160);
            txtPrecio.Text = "0.00";
            txtPrecio.TextChanged += (_, _) => ActualizarPreview();
            grp.Controls.Add(txtPrecio);

            grp.Controls.Add(MkLabel("Existencia *", 200, y));
            nudExistencia = new NumericUpDown
            {
                Location = new Point(200, y + 22), Size = new Size(90, 24),
                Minimum = 0, Maximum = 99999, Value = 0
            };
            nudExistencia.ValueChanged += (_, _) => ActualizarPreview();
            grp.Controls.Add(nudExistencia);

            // ─── Vista previa dinámica ───
            y += 70;
            grp.Controls.Add(MkLabel("Vista previa", 16, y));

            var pnlPreview = new Panel
            {
                Location  = new Point(16, y + 20),
                Size      = new Size(384, 58),
                BackColor = Color.FromArgb(245, 248, 255)
            };
            pnlPreview.Paint += (s, e) =>
                ControlPaint.DrawBorder(e.Graphics, pnlPreview.ClientRectangle,
                    Color.FromArgb(200, 210, 235), ButtonBorderStyle.Dashed);

            lblValorTotal = new Label
            {
                Location = new Point(8, 6), AutoSize = false, Size = new Size(368, 22),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 52, 105)
            };
            lblEstado = new Label
            {
                Location = new Point(8, 30), AutoSize = false, Size = new Size(368, 18),
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.Gray
            };
            pnlPreview.Controls.AddRange(new Control[] { lblValorTotal, lblEstado });
            grp.Controls.Add(pnlPreview);

            // ─── Error ───
            lblError = new Label
            {
                Location = new Point(24, 405), AutoSize = false, Size = new Size(420, 22),
                ForeColor = Color.FromArgb(190, 30, 30),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            // ─── Botones ───
            btnGuardar = new Button
            {
                Text = "💾  Guardar", Location = new Point(230, 435), Size = new Size(110, 34),
                BackColor = Color.FromArgb(22, 52, 105), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGuardar.FlatAppearance.BorderSize = 0;
            btnGuardar.Click += BtnGuardar_Click;

            btnCancelar = new Button
            {
                Text = "Cancelar", Location = new Point(350, 435), Size = new Size(95, 34),
                BackColor = Color.FromArgb(235, 238, 245), ForeColor = Color.FromArgb(60, 60, 80),
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
            };
            btnCancelar.FlatAppearance.BorderSize = 0;
            btnCancelar.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { pnlTop, grp, lblError, btnGuardar, btnCancelar });
            ActualizarPreview();
        }

        // ── Precarga datos para edición ──
        private void PrecargarDatos()
        {
            txtCodigo.Text    = _productoEditar!.Codigo;
            txtNombre.Text    = _productoEditar.Nombre;
            txtPrecio.Text    = _productoEditar.Precio.ToString("F2");
            nudExistencia.Value = _productoEditar.Existencia;

            int idx = cboCat.Items.IndexOf(_productoEditar.Categoria);
            if (idx >= 0) cboCat.SelectedIndex = idx;
            else
            {
                cboCat.Items.Insert(cboCat.Items.Count - 1, _productoEditar.Categoria);
                cboCat.SelectedItem = _productoEditar.Categoria;
            }
            ActualizarPreview();
        }

        // ── Vista previa dinámica ──
        private void ActualizarPreview()
        {
            if (decimal.TryParse(txtPrecio.Text, out decimal precio))
            {
                decimal valor = precio * (int)nudExistencia.Value;
                lblValorTotal.Text = $"Valor en inventario: ${valor:N2}  ({(int)nudExistencia.Value} unidades × ${precio:N2})";
                string estado = (int)nudExistencia.Value == 0 ? "Sin stock" :
                                (int)nudExistencia.Value <= 5 ? "⚠ Stock bajo" :
                                (int)nudExistencia.Value <= 20 ? "Stock normal" : "Stock abundante";
                lblEstado.Text = $"Estado: {estado}";
                lblEstado.ForeColor = (int)nudExistencia.Value == 0 ? Color.DarkRed :
                                      (int)nudExistencia.Value <= 5 ? Color.DarkOrange : Color.FromArgb(20, 110, 50);
            }
            else
            {
                lblValorTotal.Text = "Precio inválido";
                lblValorTotal.ForeColor = Color.DarkRed;
            }
        }

        // ── Nueva categoría dinámica ──
        private void CboCat_Changed(object? s, EventArgs e)
        {
            if (cboCat.SelectedItem?.ToString() != "+ Nueva categoría...") return;

            string? nueva = Microsoft.VisualBasic.Interaction.InputBox(
                "Nombre de la nueva categoría:", "Nueva Categoría", "").Trim();

            if (!string.IsNullOrEmpty(nueva))
            {
                cboCat.Items.Insert(cboCat.Items.Count - 1, nueva);
                cboCat.SelectedItem = nueva;
            }
            else cboCat.SelectedIndex = 0;
        }

        // ── Guardar ──
        private void BtnGuardar_Click(object? sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
            { lblError.Text = "⚠ El código es obligatorio."; return; }

            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            { lblError.Text = "⚠ El nombre es obligatorio."; return; }

            if (!decimal.TryParse(txtPrecio.Text, out decimal precio) || precio < 0)
            { lblError.Text = "⚠ El precio debe ser un número positivo."; return; }

            string cat = cboCat.SelectedItem?.ToString() ?? "General";

            ProductoResultante = new Producto
            {
                Codigo     = txtCodigo.Text.Trim().ToUpper(),
                Nombre     = txtNombre.Text.Trim(),
                Precio     = precio,
                Existencia = (int)nudExistencia.Value,
                Categoria  = cat,
                FechaRegistro = _productoEditar?.FechaRegistro ?? DateTime.Now,
                UltimaModificacion = DateTime.Now
            };

            DialogResult = DialogResult.OK;
            Close();
        }

        // ── Helpers de UI ──
        private static Label MkLabel(string texto, int x, int y) => new()
        {
            Text = texto, Location = new Point(x, y), AutoSize = true,
            Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(80, 90, 110)
        };
        private static TextBox MkTextBox(int x, int y, int w) => new()
        {
            Location = new Point(x, y), Size = new Size(w, 24)
        };
    }
}

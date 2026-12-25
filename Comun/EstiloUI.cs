using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CajaRegistradora
{
    /// <summary>Paleta y helpers visuales compartidos por toda la aplicación.</summary>
    public static class EstiloUI
    {
        public static readonly Color FondoOscuro = Color.FromArgb(0x1B, 0x2B, 0x42);
        public static readonly Color HoverOscuro = Color.FromArgb(0x3A, 0x50, 0x6B);
        public static readonly Color Acento = Color.FromArgb(0x3A, 0x50, 0x6B);
        public static readonly Color AcentoHover = Color.FromArgb(0x4A, 0x60, 0x7B);
        public static readonly Color FondoClaro = Color.FromArgb(0xF4, 0xF6, 0xF9);
        public static readonly Color FondoPergamino = Color.AliceBlue;
        public static readonly Color Blanco = Color.White;
        public static readonly Color TextoOscuro = Color.FromArgb(0x2B, 0x2D, 0x42);
        public static readonly Color GrisBorde = Color.FromArgb(0xCF, 0xD8, 0xE3);
        public static readonly Color HoverSecundario = Color.FromArgb(0xED, 0xF0, 0xF4);
        public static readonly Color BordeSecundarioHover = Color.FromArgb(0xB4, 0xB9, 0xC2);
        public static readonly Color AlertaRojo = Color.FromArgb(0xFF, 0xCD, 0xCD);
        public static readonly Color VerdeExito = Color.FromArgb(0x2E, 0x7D, 0x32);
        public static readonly Color FondoVerdeClaro = Color.FromArgb(0xC8, 0xE6, 0xC9);

        public const string FuenteBase = "Segoe UI";

        public static Font TituloSeccion() => new Font(FuenteBase, 14f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Subtitulo() => new Font(FuenteBase, 11f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Etiqueta() => new Font(FuenteBase, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font BotonMenu() => new Font(FuenteBase, 10f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font BotonPrincipal() => new Font(FuenteBase, 10f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font TextoGrande() => new Font(FuenteBase, 16f, FontStyle.Bold, GraphicsUnit.Point);

        public static void EstilizarBotonPrimario(Button boton)
        {
            if (boton == null) return;
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.FlatAppearance.MouseOverBackColor = Acento;
            boton.FlatAppearance.MouseDownBackColor = FondoOscuro;
            boton.BackColor = FondoOscuro;
            boton.ForeColor = Blanco;
            boton.Font = BotonPrincipal();
            boton.Cursor = Cursors.Hand;
            boton.Height = 40;
            boton.UseVisualStyleBackColor = false;
            boton.MouseEnter += (_, _) => boton.BackColor = Acento;
            boton.MouseLeave += (_, _) => boton.BackColor = FondoOscuro;
        }

        public static void EstilizarBotonSecundario(Button boton)
        {
            if (boton == null) return;
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.FlatAppearance.MouseOverBackColor = HoverSecundario;
            boton.FlatAppearance.MouseDownBackColor = GrisBorde;
            boton.BackColor = Color.FromArgb(0xE2, 0xEA, 0xFC);
            boton.ForeColor = FondoOscuro;
            boton.Font = BotonPrincipal();
            boton.Cursor = Cursors.Hand;
            boton.Height = 40;
            boton.UseVisualStyleBackColor = false;
            Color hoverColor = Color.FromArgb(0xD0, 0xDC, 0xF0);
            boton.MouseEnter += (_, _) => boton.BackColor = hoverColor;
            boton.MouseLeave += (_, _) => boton.BackColor = Color.FromArgb(0xE2, 0xEA, 0xFC);
        }

        public static Label CrearEtiqueta(string texto)
        {
            return new Label
            {
                Text = texto,
                AutoSize = true,
                Font = Etiqueta(),
                ForeColor = TextoOscuro,
                Margin = new Padding(3, 8, 3, 2)
            };
        }

        public static void EstilizarEntrada(Control control)
        {
            if (control == null) return;
            control.Font = new Font(FuenteBase, 10f, FontStyle.Regular, GraphicsUnit.Point);
            control.ForeColor = TextoOscuro;
            control.BackColor = Blanco;
            control.Margin = new Padding(3, 0, 12, 6);
            if (control is TextBoxBase tb)
                tb.BorderStyle = BorderStyle.FixedSingle;
            else if (control is ComboBox cb)
            {
                cb.DropDownStyle = ComboBoxStyle.DropDownList;
                cb.FlatStyle = FlatStyle.Flat;
            }
        }

        public static void EstablecerPlaceholder(TextBox textBox, string texto)
        {
            NativeMethods.SendMessage(textBox.Handle, NativeMethods.EM_SETCUEBANNER, IntPtr.Zero, texto);
        }

        public static string RemoverTildes(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return texto;
            string normalized = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static string FormatoMoneda(decimal valor) => valor.ToString("C2", new CultureInfo("es-MX"));

        internal static class NativeMethods
        {
            public const int EM_SETCUEBANNER = 0x1501;
            [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GUI.Estilos
{
    public class MenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Color AcentoPorDefecto = GUI.Tema.RosaPrimario;
        private static readonly Color ResaltadoDropdown = Tema.RosaPalido;
        private static readonly Color ColorResaltoSistema = Tema.FondoInfo;

        private static readonly Dictionary<string, Color> _paleta =
            new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            ["panelControlToolStripMenuItem"]     = Color.White,
            ["ventanaToolStripMenuItem"]           = Tema.PanelClaro,
            ["suscriptoresToolStripMenuItem"]      = Tema.FondoError,
            ["inventarioToolStripMenuItem"]        = Tema.FondoAlerta,
            ["ventasToolStripMenuItem"]            = Tema.FondoExito,
            ["auditoriaToolStripMenuItem"]         = Tema.FondoInfo,
            ["gestionToolStripMenuItem"]           = Tema.Borde,
            ["usuarioToolStripMenuItem"]           = Tema.PanelClaro,
            ["alertasItem"]                        = Tema.RosaOscuro,
        };

        private static Color Aclarar(Color c, int cantidad) => Color.FromArgb(
            Math.Min(255, c.R + cantidad), Math.Min(255, c.G + cantidad), Math.Min(255, c.B + cantidad));

        private static Color Oscurecer(Color c, int cantidad) => Color.FromArgb(
            Math.Max(0, c.R - cantidad), Math.Max(0, c.G - cantidad), Math.Max(0, c.B - cantidad));

        private static Color ColorCategoria(ToolStripItem item)
        {
            var actual = item;
            while (actual != null)
            {
                if (_paleta.TryGetValue(actual.Name ?? string.Empty, out var color)) return color;
                actual = actual.OwnerItem;
            }
            return AcentoPorDefecto;
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (!item.IsOnDropDown)
            {
                Color baseColor = ColorCategoria(item);
                Color fondo = item.Pressed ? Oscurecer(baseColor, 25)
                            : item.Selected ? Aclarar(baseColor, 20)
                            : baseColor;

                var rect = new Rectangle(0, 0, item.Width - 1, item.Height - 1);
                using (var path = Redondeado(rect, 6))
                using (var br = new SolidBrush(fondo))
                    g.FillPath(br, path);
                return;
            }

            var rectItem = new Rectangle(Point.Empty, item.Size);
            Color fondoDropdown = item.BackColor.ToArgb() == ColorResaltoSistema.ToArgb()
                ? item.BackColor
                : Color.White;
            using (var br = new SolidBrush(fondoDropdown))
                g.FillRectangle(br, rectItem);

            if (item.Selected || item.Pressed)
            {
                var rectResalte = new Rectangle(2, 1, Math.Max(1, item.Width - 4), Math.Max(1, item.Height - 2));
                using (var path = Redondeado(rectResalte, 4))
                using (var br = new SolidBrush(ResaltadoDropdown))
                    g.FillPath(br, path);
            }

            using (var br = new SolidBrush(ColorCategoria(item)))
                g.FillRectangle(br, 0, 1, 4, Math.Max(0, item.Height - 2));
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var g = e.Graphics;
            var item = e.Item;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int cy = item.Height / 2;
            int cx = item.Width / 2;
            using (var br = new SolidBrush(Tema.Borde))
            {
                for (int i = -1; i <= 1; i++)
                    g.FillEllipse(br, cx + i * 10 - 2, cy - 2, 4, 4);
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Tema.TextoMuted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Color fondo = e.ToolStrip is MenuStrip ? e.ToolStrip.BackColor : Color.White;
            using (var br = new SolidBrush(fondo))
                e.Graphics.FillRectangle(br, e.AffectedBounds);
        }

        private static GraphicsPath Redondeado(Rectangle b, int r)
        {
            int d = r * 2;
            var path = new GraphicsPath();
            path.AddArc(b.X,         b.Y,          d, d, 180, 90);
            path.AddArc(b.Right - d, b.Y,          d, d, 270, 90);
            path.AddArc(b.Right - d, b.Bottom - d, d, d,   0, 90);
            path.AddArc(b.X,         b.Bottom - d, d, d,  90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BotaoAlerta
{
    /// <summary>
    /// Botão circular com um anel claro em volta. Continua funcionando pelo teclado, como um Button comum.
    /// </summary>
    internal sealed class BotaoRedondo : Button
    {
        private bool _sobre;
        private bool _pressionado;
        private bool _destaqueAlerta;
        private Timer _timerPiscar;
        private int _ciclosRestantes;

        public BotaoRedondo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _sobre = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseLeave(EventArgs e) { _sobre = false; _pressionado = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) _pressionado = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e) { _pressionado = false; Invalidate(); base.OnMouseUp(e); }

        // Só o círculo é clicável, não os cantos.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (var caminho = new GraphicsPath())
            {
                caminho.AddEllipse(0, 0, Width, Height);
                Region?.Dispose();
                Region = new Region(caminho);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? SystemColors.Control);

            var anel = new RectangleF(1, 1, Width - 2, Height - 2);
            using (var pincel = new SolidBrush(Color.FromArgb(250, 218, 218)))
                g.FillEllipse(pincel, anel);

            var miolo = RectangleF.Inflate(anel, -Width / 16f, -Height / 16f);
            Color corPadrao = _destaqueAlerta ? Color.FromArgb(255, 115, 115) : BackColor;
            var cor = _pressionado ? Color.FromArgb(160, 18, 18)
                    : _sobre ? Color.FromArgb(226, 52, 52)
                    : corPadrao;
            using (var pincel = new SolidBrush(cor))
                g.FillEllipse(pincel, miolo);

            if (Focused && ShowFocusCues)
            {
                using (var caneta = new Pen(Color.White, 2) { DashStyle = DashStyle.Dot })
                    g.DrawEllipse(caneta, RectangleF.Inflate(miolo, -6, -6));
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        public void PiscarAlerta()
        {
            if (_timerPiscar is null)
            {
                _timerPiscar = new Timer { Interval = 250 };
                _timerPiscar.Tick += AoPiscar;
            }

            _ciclosRestantes = 10;
            _destaqueAlerta = true;
            Invalidate();
            _timerPiscar.Start();
        }

        private void AoPiscar(object sender, EventArgs e)
        {
            _ciclosRestantes--;
            if (_ciclosRestantes <= 0)
            {
                _timerPiscar.Stop();
                _destaqueAlerta = false;
                Invalidate();
                return;
            }

            _destaqueAlerta = !_destaqueAlerta;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timerPiscar?.Dispose();
            base.Dispose(disposing);
        }
    }
}

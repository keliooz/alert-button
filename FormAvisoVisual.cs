using System;
using System.Drawing;
using System.Windows.Forms;

namespace BotaoAlerta
{
    /// <summary>
    /// Aviso visual próprio em primeiro plano para alertas no modo mudo, sem depender das notificações do Windows.
    /// </summary>
    internal sealed class FormAvisoVisual : Form
    {
        private static readonly Color VermelhoEscuro = Color.FromArgb(190, 24, 24);
        private static readonly Color VermelhoClaro = Color.FromArgb(235, 58, 58);

        private readonly Label _titulo;
        private readonly Label _detalhe;
        private readonly Timer _timerPiscar;
        private readonly Timer _timerFechar;
        private bool _alternarCor;

        protected override bool ShowWithoutActivation => true;

        public FormAvisoVisual()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(320, 88);
            BackColor = VermelhoEscuro;
            Padding = new Padding(12);

            _titulo = new Label
            {
                Text = "ALERTA (MODO MUDO)",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(14, 12),
                Size = new Size(264, 24)
            };

            _detalhe = new Label
            {
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.White,
                Location = new Point(14, 38),
                Size = new Size(292, 38)
            };

            Label fechar = new Label
            {
                Text = "X",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(288, 8),
                Size = new Size(24, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            fechar.Click += (s, e) => Ocultar();

            _timerPiscar = new Timer { Interval = 350 };
            _timerPiscar.Tick += (s, e) =>
            {
                _alternarCor = !_alternarCor;
                BackColor = _alternarCor ? VermelhoClaro : VermelhoEscuro;
            };

            _timerFechar = new Timer { Interval = 8000 };
            _timerFechar.Tick += (s, e) => Ocultar();

            Controls.Add(_titulo);
            Controls.Add(_detalhe);
            Controls.Add(fechar);
            ResumeLayout(false);
        }

        public void ExibirAlerta(string usuario, string computador)
        {
            _detalhe.Text = $"{usuario} ({computador}) às {DateTime.Now:HH:mm:ss}";

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);

            _alternarCor = false;
            BackColor = VermelhoEscuro;
            _timerPiscar.Stop();
            _timerFechar.Stop();
            _timerPiscar.Start();
            _timerFechar.Start();

            if (!Visible) Show();
        }

        private void Ocultar()
        {
            _timerPiscar.Stop();
            _timerFechar.Stop();
            Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timerPiscar.Dispose();
                _timerFechar.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

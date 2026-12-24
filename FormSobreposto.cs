using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BotaoAlerta
{
    /// <summary>
    /// Botão flutuante sempre no topo, arrastável e redimensionável ao passar o mouse.
    /// </summary>
    internal sealed class FormSobreposto : Form
    {
        private const int TamanhoPadrao = 116;
        private const int TamanhoMinimo = 72;
        private const int TamanhoMaximo = 260;
        private const int TamanhoAlca = 22;
        private const int DistanciaMinimaArraste = 5;

        private static readonly Color CorTransparente = Color.Magenta;
        private static readonly Color CorBotao = Color.FromArgb(200, 30, 30);
        private static readonly Color CorAlca = Color.FromArgb(45, 48, 56);

        private readonly BotaoRedondo _botaoAlerta;
        private readonly Panel _botaoRestaurar;
        private readonly Panel _alcaRedimensionar;
        private readonly ToolTip _dicas;
        private readonly Timer _temporizadorHover;

        private readonly Action _aoDispararAlerta;
        private readonly Action _aoVoltarParaJanela;
        private readonly Action _aoSair;

        private Point _pontoInicialTela;
        private Point _posicaoInicialForm;
        private int _tamanhoInicial;
        private bool _arrastando;
        private bool _foiArraste;
        private bool _redimensionando;
        private Font _fonteBotao;

        public FormSobreposto(Action aoDispararAlerta, Action aoVoltarParaJanela, Action aoSair)
        {
            _aoDispararAlerta = aoDispararAlerta;
            _aoVoltarParaJanela = aoVoltarParaJanela;
            _aoSair = aoSair;

            (Point? posicaoSalva, int tamanhoSalvo) = Preferencias.LerSobreposto(
                TamanhoPadrao, TamanhoMinimo, TamanhoMaximo);

            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = CorTransparente;
            TransparencyKey = CorTransparente;
            Size = new Size(tamanhoSalvo, tamanhoSalvo);
            Location = ResolverPosicaoInicial(posicaoSalva, tamanhoSalvo);

            _botaoAlerta = new BotaoRedondo
            {
                Text = "ALERTA",
                BackColor = CorBotao,
                ForeColor = Color.White,
                TabStop = false
            };
            _botaoAlerta.MouseDown += AoPressionarBotao;
            _botaoAlerta.MouseMove += AoMoverSobreBotao;
            _botaoAlerta.MouseUp += AoSoltarBotao;
            _botaoAlerta.Click += AoClicarBotao;

            _botaoRestaurar = new Panel
            {
                Size = new Size(TamanhoAlca, TamanhoAlca),
                BackColor = CorTransparente,
                Cursor = Cursors.Hand,
                Visible = false
            };
            _botaoRestaurar.Paint += DesenharBotaoRestaurar;
            _botaoRestaurar.Click += (s, e) => _aoVoltarParaJanela?.Invoke();

            _alcaRedimensionar = new Panel
            {
                Size = new Size(TamanhoAlca, TamanhoAlca),
                BackColor = CorTransparente,
                Cursor = Cursors.SizeNWSE,
                Visible = false
            };
            _alcaRedimensionar.Paint += DesenharAlcaRedimensionar;
            _alcaRedimensionar.MouseDown += AoIniciarRedimensionamento;
            _alcaRedimensionar.MouseMove += AoRedimensionar;
            _alcaRedimensionar.MouseUp += AoFinalizarRedimensionamento;

            _dicas = new ToolTip();
            _dicas.SetToolTip(_botaoRestaurar, "Voltar para janela");
            _dicas.SetToolTip(_alcaRedimensionar, "Arraste para aumentar ou diminuir");

            _temporizadorHover = new Timer { Interval = 120 };
            _temporizadorHover.Tick += AoVerificarHover;

            ContextMenuStrip = CriarMenuContexto();

            Controls.Add(_botaoRestaurar);
            Controls.Add(_alcaRedimensionar);
            Controls.Add(_botaoAlerta);
            _botaoRestaurar.BringToFront();
            _alcaRedimensionar.BringToFront();

            RegistrarEventosHover(_botaoAlerta);
            RegistrarEventosHover(_botaoRestaurar);
            RegistrarEventosHover(_alcaRedimensionar);

            AplicarLayout(tamanhoSalvo);
            ResumeLayout(false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AjustarParaTelaVisivel();
        }

        public void PiscarAlerta() => _botaoAlerta.PiscarAlerta();

        private ContextMenuStrip CriarMenuContexto()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripItem tocar = menu.Items.Add("Tocar alerta", null, (s, e) => _aoDispararAlerta?.Invoke());
            tocar.Font = new Font(tocar.Font, FontStyle.Bold);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Abrir janela", null, (s, e) => _aoVoltarParaJanela?.Invoke());
            menu.Items.Add("Sair", null, (s, e) => _aoSair?.Invoke());
            return menu;
        }

        private void RegistrarEventosHover(Control controle)
        {
            controle.MouseEnter += (s, e) => MostrarControlesHover(true);
            controle.MouseLeave += (s, e) => _temporizadorHover.Start();
        }

        private void AoVerificarHover(object sender, EventArgs e)
        {
            if (_redimensionando || _arrastando) return;

            Point posicaoLocal = PointToClient(MousePosition);
            if (!ClientRectangle.Contains(posicaoLocal))
            {
                _temporizadorHover.Stop();
                MostrarControlesHover(false);
            }
        }

        private void MostrarControlesHover(bool visivel)
        {
            if (_botaoRestaurar.Visible == visivel && _alcaRedimensionar.Visible == visivel) return;

            _botaoRestaurar.Visible = visivel;
            _alcaRedimensionar.Visible = visivel;
        }

        private void AoPressionarBotao(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            _arrastando = true;
            _foiArraste = false;
            _pontoInicialTela = MousePosition;
            _posicaoInicialForm = Location;
        }

        private void AoMoverSobreBotao(object sender, MouseEventArgs e)
        {
            if (!_arrastando || e.Button != MouseButtons.Left) return;

            int deltaX = MousePosition.X - _pontoInicialTela.X;
            int deltaY = MousePosition.Y - _pontoInicialTela.Y;

            if (!_foiArraste
                && (Math.Abs(deltaX) >= DistanciaMinimaArraste || Math.Abs(deltaY) >= DistanciaMinimaArraste))
            {
                _foiArraste = true;
            }

            if (_foiArraste)
                Location = new Point(_posicaoInicialForm.X + deltaX, _posicaoInicialForm.Y + deltaY);
        }

        private void AoSoltarBotao(object sender, MouseEventArgs e)
        {
            if (!_arrastando) return;

            _arrastando = false;
            if (_foiArraste)
            {
                AjustarParaTelaVisivel();
                Preferencias.SalvarSobreposto(Location, Width);
            }
            _foiArraste = false;
        }

        private void AoClicarBotao(object sender, EventArgs e)
        {
            if (_foiArraste)
            {
                _foiArraste = false;
                return;
            }

            _aoDispararAlerta?.Invoke();
        }

        private void AoIniciarRedimensionamento(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            _redimensionando = true;
            _pontoInicialTela = MousePosition;
            _tamanhoInicial = Width;
        }

        private void AoRedimensionar(object sender, MouseEventArgs e)
        {
            if (!_redimensionando || e.Button != MouseButtons.Left) return;

            int delta = Math.Max(MousePosition.X - _pontoInicialTela.X, MousePosition.Y - _pontoInicialTela.Y);
            int novoTamanho = Math.Max(TamanhoMinimo, Math.Min(TamanhoMaximo, _tamanhoInicial + delta));
            if (novoTamanho == Width) return;

            Size = new Size(novoTamanho, novoTamanho);
            AplicarLayout(novoTamanho);
        }

        private void AoFinalizarRedimensionamento(object sender, MouseEventArgs e)
        {
            if (!_redimensionando) return;

            _redimensionando = false;
            AjustarParaTelaVisivel();
            Preferencias.SalvarSobreposto(Location, Width);
        }

        private void AplicarLayout(int tamanho)
        {
            _botaoAlerta.Bounds = new Rectangle(0, 0, tamanho, tamanho);

            float tamanhoFonte = Math.Max(8.5f, tamanho * 0.12f);
            Font novaFonte = new Font("Segoe UI", tamanhoFonte, FontStyle.Bold);
            _botaoAlerta.Font = novaFonte;
            _fonteBotao?.Dispose();
            _fonteBotao = novaFonte;

            _botaoRestaurar.Location = new Point(tamanho - TamanhoAlca, 0);
            _alcaRedimensionar.Location = new Point(tamanho - TamanhoAlca, tamanho - TamanhoAlca);
        }

        private static void DesenharBotaoRestaurar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush pincel = new SolidBrush(CorAlca))
                g.FillEllipse(pincel, 1, 1, TamanhoAlca - 3, TamanhoAlca - 3);

            using (Pen caneta = new Pen(Color.White, 1.8f))
            {
                g.DrawRectangle(caneta, 6, 6, 9, 8);
                g.DrawLine(caneta, 6, 8, 15, 8);
            }
        }

        private static void DesenharAlcaRedimensionar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush pincel = new SolidBrush(CorAlca))
                g.FillEllipse(pincel, 1, 1, TamanhoAlca - 3, TamanhoAlca - 3);

            using (Pen caneta = new Pen(Color.White, 1.6f))
            {
                g.DrawLine(caneta, 8, 14, 14, 8);
                g.DrawLine(caneta, 11, 15, 15, 11);
            }
        }

        private static Point ResolverPosicaoInicial(Point? posicaoSalva, int tamanho)
        {
            if (posicaoSalva is Point ponto)
            {
                Rectangle areaForm = new Rectangle(ponto, new Size(tamanho, tamanho));
                foreach (Screen tela in Screen.AllScreens)
                {
                    if (tela.WorkingArea.IntersectsWith(areaForm)) return ponto;
                }
            }

            Rectangle principal = Screen.PrimaryScreen.WorkingArea;
            return new Point(principal.Right - tamanho - 24, principal.Bottom - tamanho - 24);
        }

        private void AjustarParaTelaVisivel()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int x = Math.Max(area.Left, Math.Min(area.Right - Width, Left));
            int y = Math.Max(area.Top, Math.Min(area.Bottom - Height, Top));
            Location = new Point(x, y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fonteBotao?.Dispose();
                _temporizadorHover.Dispose();
                _dicas.Dispose();
                ContextMenuStrip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

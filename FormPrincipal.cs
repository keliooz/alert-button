using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BotaoAlerta
{
    internal sealed class FormPrincipal : Form
    {
        private static readonly Color Vermelho = Color.FromArgb(200, 30, 30);
        private static readonly Color Fundo = Color.FromArgb(245, 246, 248);
        private static readonly Color Texto = Color.FromArgb(35, 38, 45);
        private static readonly Color TextoSuave = Color.FromArgb(105, 110, 120);

        private readonly RegistroLog _log = new RegistroLog();
        private readonly SomAlerta _som;
        private readonly RedeAlerta _rede = new RedeAlerta();
        private readonly EventWaitHandle _pedidoParaAbrir;
        private RegisteredWaitHandle _esperaParaAbrir;

        private readonly BotaoRedondo _botaoAlerta;
        private readonly Panel _botaoMudo;
        private readonly Label _status;
        private readonly Label _valorVolume;
        private readonly TrackBar _volume;
        private readonly NotifyIcon _bandeja;
        private readonly ToolTip _dicas = new ToolTip();
        private FormSobreposto _sobreposto;
        private FormAvisoVisual _avisoVisual;

        private bool _sair;
        private bool _avisouBandeja;
        private bool _verificandoAtualizacao;
        private int _volumeTestado;
        private int _volumeAntesDoMudo = 100;

        public FormPrincipal(EventWaitHandle pedidoParaAbrir)
        {
            _pedidoParaAbrir = pedidoParaAbrir;
            ConfiguracaoApp config = Preferencias.Obter();
            _som = new SomAlerta { Volume = config.Volume, Repeticoes = config.RepeticoesSom };

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Botão de Alerta";
            ClientSize = new Size(340, 456);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Fundo;
            ForeColor = Texto;
            Font = new Font("Segoe UI", 10F);
            Icon = Icones.Criar();

            var titulo = new Label
            {
                Text = "Botão de Alerta",
                Font = new Font("Segoe UI Semibold", 15F),
                Location = new Point(20, 16),
                Size = new Size(300, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var subtitulo = new Label
            {
                Text = "Toca a sirene em todos os PCs da rede",
                Font = new Font("Segoe UI", 9F),
                ForeColor = TextoSuave,
                Location = new Point(20, 46),
                Size = new Size(300, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _botaoAlerta = new BotaoRedondo
            {
                Text = "ALERTA",
                Location = new Point(77, 78),
                Size = new Size(186, 186),
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                BackColor = Vermelho,
                ForeColor = Color.White
            };
            _botaoAlerta.Click += AoClicarAlerta;

            _status = new Label
            {
                Text = "Pronto.",
                Location = new Point(20, 272),
                Size = new Size(300, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = TextoSuave
            };

            var cartaoVolume = new Panel
            {
                Location = new Point(20, 322),
                Size = new Size(300, 76),
                BackColor = Color.White
            };

            var rotuloVolume = new Label
            {
                Text = "Volume",
                Location = new Point(12, 8),
                Size = new Size(150, 20)
            };

            _valorVolume = new Label
            {
                Location = new Point(188, 8),
                Size = new Size(100, 20),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = TextoSuave
            };

            _botaoMudo = new Panel
            {
                Location = new Point(10, 37),
                Size = new Size(26, 26),
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            _botaoMudo.Paint += DesenharBotaoMudo;
            _botaoMudo.Click += AoAlternarMudo;
            _dicas.SetToolTip(_botaoMudo, "Silenciar / Ativar som");

            _volume = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                SmallChange = 5,
                LargeChange = 10,
                TickStyle = TickStyle.None,
                AutoSize = false,
                Location = new Point(40, 34),
                Size = new Size(256, 34),
                BackColor = Color.White,
                Value = _som.Volume,
                AccessibleName = "Volume"
            };
            _volumeTestado = _som.Volume;
            if (_som.Volume > 0) _volumeAntesDoMudo = _som.Volume;
            _volume.ValueChanged += AoMudarVolume;
            _volume.MouseUp += (s, e) => TestarVolume();
            _volume.KeyUp += (s, e) => TestarVolume();

            cartaoVolume.Controls.Add(rotuloVolume);
            cartaoVolume.Controls.Add(_valorVolume);
            cartaoVolume.Controls.Add(_botaoMudo);
            cartaoVolume.Controls.Add(_volume);

            Button historico = new Button
            {
                Text = "Histórico",
                Location = new Point(20, 410),
                Size = new Size(94, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            historico.FlatAppearance.BorderColor = Color.FromArgb(210, 213, 219);
            historico.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 238, 242);
            historico.Click += AoAbrirHistorico;

            Button modoFlutuante = new Button
            {
                Text = "Flutuante",
                Location = new Point(122, 410),
                Size = new Size(94, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            modoFlutuante.FlatAppearance.BorderColor = Color.FromArgb(210, 213, 219);
            modoFlutuante.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 238, 242);
            modoFlutuante.Click += (s, e) => EntrarModoSobreposto();

            Button configuracoes = new Button
            {
                Text = "Config.",
                Location = new Point(224, 410),
                Size = new Size(96, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            configuracoes.FlatAppearance.BorderColor = Color.FromArgb(210, 213, 219);
            configuracoes.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 238, 242);
            configuracoes.Click += AoAbrirConfiguracoes;

            Controls.Add(titulo);
            Controls.Add(subtitulo);
            Controls.Add(_botaoAlerta);
            Controls.Add(_status);
            Controls.Add(cartaoVolume);
            Controls.Add(historico);
            Controls.Add(modoFlutuante);
            Controls.Add(configuracoes);
            ResumeLayout(false);

            var menu = new ContextMenuStrip();
            var tocar = menu.Items.Add("Tocar alerta", null, AoClicarAlerta);
            tocar.Font = new Font(tocar.Font, FontStyle.Bold); // negrito: é a ação do clique no ícone
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Abrir", null, (s, e) => Abrir());
            menu.Items.Add("Modo flutuante", null, (s, e) => EntrarModoSobreposto());
            menu.Items.Add("Histórico", null, AoAbrirHistorico);
            menu.Items.Add("Configurações", null, AoAbrirConfiguracoes);
            menu.Items.Add("Verificar atualização", null, AoVerificarAtualizacao);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair", null, (s, e) => Sair());

            _bandeja = new NotifyIcon
            {
                Icon = Icon,
                ContextMenuStrip = menu,
                Visible = true
            };
            // Clique esquerdo toca na hora, sem abrir a janela. Clique duplo conta como um só.
            _bandeja.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) AoClicarAlerta(s, e); };
            _bandeja.BalloonTipClicked += (s, e) => Abrir();
            AtualizarEstadoVolume(aoIniciar: true);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Atualizador.LimparResiduos();

            // Abrir o .exe de novo traz esta janela de volta.
            _esperaParaAbrir = ThreadPool.RegisterWaitForSingleObject(_pedidoParaAbrir,
                (estado, expirou) => NaTela(Abrir), null, Timeout.Infinite, executeOnlyOnce: false);

            _rede.AlertaRecebido += AoReceberAlerta;
            ConfiguracaoApp config = Preferencias.Obter();
            try
            {
                _rede.Iniciar(config.PortaUdp);
            }
            catch (SocketException)
            {
                MostrarErro($"Porta {config.PortaUdp} indisponível: este PC não receberá alertas.");
            }

            if (config.ModoInicial == (int)ModoInicialAplicativo.ModoFlutuante)
                BeginInvoke((Action)EntrarModoSobreposto);
            else if (config.ModoInicial == (int)ModoInicialAplicativo.Bandeja)
                BeginInvoke((Action)Esconder);
        }

        // Fechar ou minimizar só esconde: o aplicativo continua recebendo alertas.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_sair && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Esconder();
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && _bandeja != null) Esconder();
        }

        private void Esconder()
        {
            Hide();
            if (_avisouBandeja) return;

            _avisouBandeja = true;
            _bandeja.ShowBalloonTip(5000, "Botão de Alerta",
                "Continua ativo em segundo plano. Clique no ícone perto do relógio para TOCAR o alerta; botão direito para abrir.",
                ToolTipIcon.Info);
        }

        private void Abrir()
        {
            _sobreposto?.Hide();
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void EntrarModoSobreposto()
        {
            if (_sobreposto is null || _sobreposto.IsDisposed)
            {
                _sobreposto = new FormSobreposto(
                    () => AoClicarAlerta(this, EventArgs.Empty),
                    Abrir,
                    Sair);
            }

            Hide();
            _sobreposto.Show();
        }

        private void Sair()
        {
            _sair = true;
            Close();
        }

        /// <summary>Executa na thread da tela uma ação vinda de outra thread.</summary>
        private void NaTela(Action acao)
        {
            try
            {
                BeginInvoke(acao);
            }
            catch (InvalidOperationException)
            {
                // A janela fechou enquanto o aviso chegava.
            }
        }

        private async void AoClicarAlerta(object sender, EventArgs e)
        {
            var usuario = Environment.UserName;
            var computador = Environment.MachineName;

            _som.Tocar();
            var gravou = Registrar("Enviado", usuario, computador, "Local");
            if (gravou) MostrarStatus($"Alerta enviado às {DateTime.Now:HH:mm:ss}");

            var enviado = await _rede.EnviarAsync(usuario, computador);
            if (enviado || IsDisposed) return;

            const string semRede = "Sem rede: o alerta tocou só neste PC.";
            if (gravou) MostrarErro(semRede);
            // Tocou pela bandeja: com a janela escondida, o erro só aparece em notificação.
            if (!Visible) _bandeja.ShowBalloonTip(10000, Text, semRede, ToolTipIcon.Error);
        }

        private void AoReceberAlerta(string usuario, string computador, string ipOrigem)
        {
            NaTela(() =>
            {
                _som.Tocar();
                bool estaMudo = _som.Volume <= 0;
                string tituloNotificacao = estaMudo ? "ALERTA (MUDO)" : "ALERTA";

                // Notificação do Windows: aparece mesmo com a janela escondida.
                _bandeja.ShowBalloonTip(10000, tituloNotificacao, $"{usuario} ({computador})", ToolTipIcon.Warning);

                if (estaMudo)
                {
                    _botaoAlerta.PiscarAlerta();
                    _sobreposto?.PiscarAlerta();
                    PiscarNaBarraDeTarefas();

                    bool telaVisivel = Visible || (_sobreposto is not null && _sobreposto.Visible);
                    if (!telaVisivel) MostrarAvisoVisual(usuario, computador);
                }

                if (Registrar("Recebido", usuario, computador, ipOrigem))
                {
                    string texto = $"Alerta de {usuario} ({computador}) às {DateTime.Now:HH:mm:ss}";
                    if (estaMudo)
                        MostrarErro("MUDO — " + texto);
                    else
                        MostrarStatus(texto);
                }
            });
        }

        internal int VolumeAtual => _volume.Value;

        internal void AlternarMudo(bool testarSom = true)
        {
            if (_volume.Value > 0)
            {
                _volumeAntesDoMudo = _volume.Value;
                _volume.Value = 0;
            }
            else
            {
                _volume.Value = _volumeAntesDoMudo > 0 ? _volumeAntesDoMudo : 100;
                if (testarSom) _som.Testar();
            }

            _volumeTestado = _volume.Value;
        }

        private void AoAlternarMudo(object sender, EventArgs e) => AlternarMudo();

        private void AoMudarVolume(object sender, EventArgs e)
        {
            _som.Volume = _volume.Value;
            if (_volume.Value > 0) _volumeAntesDoMudo = _volume.Value;
            Preferencias.SalvarVolume(_volume.Value);
            AtualizarEstadoVolume(aoIniciar: false);
        }

        private void AtualizarEstadoVolume(bool aoIniciar)
        {
            bool mudo = _volume.Value == 0;
            _valorVolume.Text = mudo ? "Mudo" : _volume.Value + "%";
            _valorVolume.ForeColor = mudo ? Vermelho : TextoSuave;
            _botaoMudo.Invalidate();

            if (_bandeja is not null)
            {
                _bandeja.Text = mudo
                    ? "Botão de Alerta (MUDO): clique para tocar"
                    : "Botão de Alerta: clique para tocar";
            }

            if (mudo)
            {
                MostrarErro("Modo silencioso ativo (apenas avisos visuais).");
            }
            else if (!aoIniciar && _status.Text.StartsWith("Modo silencioso", StringComparison.Ordinal))
            {
                MostrarStatus("Pronto.");
            }
        }

        private void DesenharBotaoMudo(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool mudo = _volume.Value == 0;
            Color corIcone = mudo ? Vermelho : Texto;

            using (SolidBrush pincel = new SolidBrush(corIcone))
            {
                Point[] cone =
                {
                    new Point(4, 10),
                    new Point(8, 10),
                    new Point(13, 5),
                    new Point(13, 21),
                    new Point(8, 16),
                    new Point(4, 16)
                };
                g.FillPolygon(pincel, cone);
            }

            using (Pen caneta = new Pen(corIcone, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (mudo)
                {
                    g.DrawLine(caneta, 16, 9, 22, 17);
                    g.DrawLine(caneta, 22, 9, 16, 17);
                }
                else
                {
                    g.DrawArc(caneta, 13, 9, 6, 8, -55, 110);
                    if (_volume.Value > 50)
                        g.DrawArc(caneta, 15, 6, 9, 14, -55, 110);
                }
            }
        }

        private void MostrarAvisoVisual(string usuario, string computador)
        {
            if (_avisoVisual is null || _avisoVisual.IsDisposed)
                _avisoVisual = new FormAvisoVisual();

            _avisoVisual.ExibirAlerta(usuario, computador);
        }

        private void PiscarNaBarraDeTarefas()
        {
            if (!IsHandleCreated) return;

            FLASHWINFO info = new FLASHWINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO)),
                hwnd = Handle,
                dwFlags = 3, // FLASHW_ALL
                uCount = 5,
                dwTimeout = 0
            };
            FlashWindowEx(ref info);
        }

        [DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FLASHWINFO pwfi);

        [StructLayout(LayoutKind.Sequential)]
        private struct FLASHWINFO
        {
            public uint cbSize;
            public IntPtr hwnd;
            public uint dwFlags;
            public uint uCount;
            public uint dwTimeout;
        }

        private void TestarVolume()
        {
            if (_volume.Value == _volumeTestado) return;

            _volumeTestado = _volume.Value;
            _som.Testar();
        }

        private void AoAbrirHistorico(object sender, EventArgs e)
        {
            using (FormHistorico historico = new FormHistorico(_log))
                historico.ShowDialog(this);
        }

        private void AoAbrirConfiguracoes(object sender, EventArgs e)
        {
            using (FormConfiguracoes configuracoes = new FormConfiguracoes())
            {
                if (configuracoes.ShowDialog(this) != DialogResult.OK) return;

                ConfiguracaoApp config = Preferencias.Obter();
                _som.Repeticoes = config.RepeticoesSom;

                try
                {
                    _rede.Reiniciar(config.PortaUdp);
                    MostrarStatus("Configurações aplicadas.");
                }
                catch (SocketException)
                {
                    MostrarErro($"Porta {config.PortaUdp} indisponível: este PC não receberá alertas.");
                }
            }
        }

        private async void AoVerificarAtualizacao(object sender, EventArgs e)
        {
            if (_verificandoAtualizacao) return;

            _verificandoAtualizacao = true;
            try
            {
                InfoAtualizacao nova = await Atualizador.BuscarAtualizacaoAsync();
                if (IsDisposed) return;

                if (nova is null)
                {
                    MessageBox.Show(this, "Você já está usando a versão mais recente.",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DialogResult resposta = MessageBox.Show(this,
                    $"Nova versão {nova.VersaoTag} disponível.\nDeseja atualizar e reiniciar agora?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (resposta != DialogResult.Yes) return;

                MostrarStatus($"Baixando atualização {nova.VersaoTag}...");
                await Atualizador.BaixarESubstituirAsync(nova.UrlDownload);
                if (!IsDisposed) Sair();
            }
            catch (Exception ex) when (
                ex is HttpRequestException || ex is TaskCanceledException ||
                ex is IOException || ex is InvalidOperationException)
            {
                if (!IsDisposed)
                {
                    MessageBox.Show(this, "Não foi possível atualizar:\n" + ex.Message,
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _verificandoAtualizacao = false;
            }
        }

        private bool Registrar(string tipo, string usuario, string computador, string ipOrigem)
        {
            try
            {
                _log.Registrar(tipo, usuario, computador, ipOrigem);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MostrarErro("O alerta tocou, mas não foi gravado no log: " + ex.Message);
                return false;
            }
        }

        private void MostrarStatus(string texto)
        {
            _status.ForeColor = TextoSuave;
            _status.Text = texto;
        }

        private void MostrarErro(string texto)
        {
            _status.ForeColor = Vermelho;
            _status.Text = texto;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dicas.Dispose();
                _avisoVisual?.Dispose();
                _sobreposto?.Dispose();
                _esperaParaAbrir?.Unregister(null);
                _bandeja.Visible = false; // senão o ícone fica "fantasma" na bandeja
                _bandeja.ContextMenuStrip.Dispose();
                _bandeja.Dispose();
                _rede.Dispose();
                _som.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

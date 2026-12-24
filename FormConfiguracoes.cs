using System;
using System.Drawing;
using System.Windows.Forms;

namespace BotaoAlerta
{
    /// <summary>
    /// Tela de ajustes de segurança, rede, inicialização, modo inicial e sirene.
    /// </summary>
    internal sealed class FormConfiguracoes : Form
    {
        private readonly TextBox _canalSegredo;
        private readonly NumericUpDown _portaUdp;
        private readonly NumericUpDown _repeticoesSom;
        private readonly ComboBox _modoInicial;
        private readonly CheckBox _iniciarComWindows;

        public FormConfiguracoes()
        {
            ConfiguracaoApp config = Preferencias.Obter();

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Configurações";
            ClientSize = new Size(360, 316);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Segoe UI", 9.5F);
            Icon = Icones.Criar();

            Label rotuloCanal = new Label
            {
                Text = "Senha do canal / grupo (vazio = padrão):",
                Location = new Point(20, 18),
                Size = new Size(320, 20)
            };
            _canalSegredo = new TextBox
            {
                Location = new Point(20, 42),
                Size = new Size(320, 24),
                UseSystemPasswordChar = true,
                Text = Preferencias.LerCanalSegredo() ?? string.Empty
            };

            Label rotuloPorta = new Label
            {
                Text = "Porta UDP:",
                Location = new Point(20, 82),
                Size = new Size(160, 20)
            };
            _portaUdp = new NumericUpDown
            {
                Location = new Point(20, 106),
                Size = new Size(140, 24),
                Minimum = 1024,
                Maximum = 65535,
                Value = config.PortaUdp
            };

            Label rotuloRepeticoes = new Label
            {
                Text = "Repetições da sirene:",
                Location = new Point(190, 82),
                Size = new Size(150, 20)
            };
            _repeticoesSom = new NumericUpDown
            {
                Location = new Point(190, 106),
                Size = new Size(150, 24),
                Minimum = 1,
                Maximum = 10,
                Value = config.RepeticoesSom
            };

            Label rotuloModo = new Label
            {
                Text = "Ao abrir o aplicativo:",
                Location = new Point(20, 146),
                Size = new Size(320, 20)
            };
            _modoInicial = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(20, 170),
                Size = new Size(320, 24)
            };
            _modoInicial.Items.AddRange(new object[]
            {
                "Abrir janela normal",
                "Iniciar no modo flutuante",
                "Iniciar minimizado na bandeja"
            });
            _modoInicial.SelectedIndex = Math.Max(0, Math.Min(2, config.ModoInicial));

            _iniciarComWindows = new CheckBox
            {
                Text = "Iniciar junto com o Windows",
                Location = new Point(20, 212),
                Size = new Size(320, 24),
                Checked = Preferencias.EstaNoInicioDoWindows()
            };

            Button cancelar = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Location = new Point(164, 264),
                Size = new Size(84, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };

            Button salvar = new Button
            {
                Text = "Salvar",
                Location = new Point(256, 264),
                Size = new Size(84, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(200, 30, 30),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            salvar.FlatAppearance.BorderSize = 0;
            salvar.Click += AoSalvar;

            Controls.AddRange(new Control[]
            {
                rotuloCanal, _canalSegredo,
                rotuloPorta, _portaUdp,
                rotuloRepeticoes, _repeticoesSom,
                rotuloModo, _modoInicial,
                _iniciarComWindows,
                cancelar, salvar
            });

            AcceptButton = salvar;
            CancelButton = cancelar;
            ResumeLayout(false);
        }

        private void AoSalvar(object sender, EventArgs e)
        {
            ConfiguracaoApp config = Preferencias.Obter();
            config.PortaUdp = (int)_portaUdp.Value;
            config.RepeticoesSom = (int)_repeticoesSom.Value;
            config.ModoInicial = _modoInicial.SelectedIndex;
            Preferencias.Salvar(config);
            Preferencias.SalvarCanalSegredo(_canalSegredo.Text);

            if (!Preferencias.DefinirInicioComWindows(_iniciarComWindows.Checked))
            {
                MessageBox.Show(this,
                    "As configurações foram salvas, mas não foi possível alterar a inicialização no Windows.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

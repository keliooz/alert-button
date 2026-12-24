using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    [Collection("Preferencias")]
    public sealed class InterfaceTests
    {
        [Fact]
        public void Icones_Criar_DeveRetornarIcone32x32Valido()
        {
            // Act
            using (Icon icone = Icones.Criar())
            {
                // Assert
                using (new AssertionScope())
                {
                    icone.Should().NotBeNull();
                    icone.Width.Should().Be(32);
                    icone.Height.Should().Be(32);
                }
            }
        }

        [Fact]
        public void BotaoRedondo_AoRedimensionar_DeveDefinirRegiaoCircular()
        {
            // Arrange
            using (BotaoRedondo botao = new BotaoRedondo())
            {
                // Act
                botao.Size = new Size(100, 100);

                // Assert
                using (new AssertionScope())
                {
                    botao.Region.Should().NotBeNull();
                    botao.Region.IsVisible(new Point(50, 50)).Should().BeTrue();
                    botao.Region.IsVisible(new Point(2, 2)).Should().BeFalse();
                }
            }
        }

        [Fact]
        public void FormSobreposto_AoInstanciar_DeveAplicarTopMostSemBordas()
        {
            // Act
            using (FormSobreposto form = new FormSobreposto(() => { }, () => { }, () => { }))
            {
                // Assert
                using (new AssertionScope())
                {
                    form.TopMost.Should().BeTrue();
                    form.FormBorderStyle.Should().Be(FormBorderStyle.None);
                    form.ShowInTaskbar.Should().BeFalse();
                }
            }
        }

        [Fact]
        public void FormHistorico_AoInstanciar_DeveCarregarRegistrosNaTabela()
        {
            // Arrange
            string pasta = Path.Combine(Path.GetTempPath(), "BotaoAlertaHistTests_" + Guid.NewGuid().ToString("N"));
            RegistroLog log = new RegistroLog(pasta);
            log.Registrar("Enviado", "maria", "RECEPCAO", "Local");
            log.Registrar("Recebido", "joao", "ESTOQUE", "192.168.1.15");

            try
            {
                // Act
                using (FormHistorico form = new FormHistorico(log))
                {
                    DataGridView tabela = form.Controls.OfType<DataGridView>().Single();

                    // Assert
                    using (new AssertionScope())
                    {
                        tabela.Rows.Count.Should().Be(2);
                        tabela.Columns.Count.Should().Be(5);
                    }
                }
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
            }
        }

        [Fact]
        public void FormConfiguracoes_AoInstanciar_DeveExibirValoresSalvos()
        {
            // Arrange
            string pasta = Path.Combine(Path.GetTempPath(), "BotaoAlertaCfgTests_" + Guid.NewGuid().ToString("N"));
            Preferencias.DefinirPastaTeste(pasta);
            Preferencias.Salvar(new ConfiguracaoApp { PortaUdp = 46123, RepeticoesSom = 7 });

            try
            {
                // Act
                using (FormConfiguracoes form = new FormConfiguracoes())
                {
                    NumericUpDown[] numericos = form.Controls.OfType<NumericUpDown>().ToArray();

                    // Assert
                    using (new AssertionScope())
                    {
                        numericos.Should().HaveCount(2);
                        numericos[0].Value.Should().Be(46123);
                        numericos[1].Value.Should().Be(7);
                    }
                }
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
            }
        }

        [Fact]
        public void BotaoRedondo_EFormSobreposto_PiscarAlerta_NaoDeveLancarExcecao()
        {
            // Arrange
            using (BotaoRedondo botao = new BotaoRedondo())
            using (FormSobreposto form = new FormSobreposto(() => { }, () => { }, () => { }))
            {
                // Act
                Action acaoBotao = () => botao.PiscarAlerta();
                Action acaoForm = () => form.PiscarAlerta();

                // Assert
                using (new AssertionScope())
                {
                    acaoBotao.Should().NotThrow();
                    acaoForm.Should().NotThrow();
                }
            }
        }

        [Fact]
        public void FormAvisoVisual_AoInstanciar_DeveSerTopMostSemBordasEForaDaBarra()
        {
            // Act
            using (FormAvisoVisual aviso = new FormAvisoVisual())
            {
                // Assert
                using (new AssertionScope())
                {
                    aviso.TopMost.Should().BeTrue();
                    aviso.FormBorderStyle.Should().Be(FormBorderStyle.None);
                    aviso.ShowInTaskbar.Should().BeFalse();
                }
            }
        }

        [Fact]
        public void FormAvisoVisual_ExibirAlerta_DevePreencherRemetenteEPosicionarNaTela()
        {
            // Arrange
            using (FormAvisoVisual aviso = new FormAvisoVisual())
            {
                // Act
                aviso.ExibirAlerta("maria", "RECEPCAO");
                Label detalhe = aviso.Controls.OfType<Label>().ElementAt(1);
                Rectangle area = Screen.PrimaryScreen.WorkingArea;

                // Assert
                using (new AssertionScope())
                {
                    detalhe.Text.Should().StartWith("maria (RECEPCAO)");
                    aviso.Right.Should().BeLessThanOrEqualTo(area.Right);
                    aviso.Bottom.Should().BeLessThanOrEqualTo(area.Bottom);
                }
            }
        }

        [Fact]
        public void FormPrincipal_AlternarMudo_DeveZerarERestaurarVolumeAnterior()
        {
            // Arrange
            string pasta = Path.Combine(Path.GetTempPath(), "BotaoAlertaMudoTests_" + Guid.NewGuid().ToString("N"));
            Preferencias.DefinirPastaTeste(pasta);
            Preferencias.SalvarVolume(75);

            try
            {
                using (EventWaitHandle evento = new EventWaitHandle(false, EventResetMode.AutoReset))
                using (FormPrincipal form = new FormPrincipal(evento))
                {
                    // Act
                    int inicial = form.VolumeAtual;
                    form.AlternarMudo(testarSom: false);
                    int mutado = form.VolumeAtual;
                    form.AlternarMudo(testarSom: false);
                    int restaurado = form.VolumeAtual;

                    // Assert
                    using (new AssertionScope())
                    {
                        inicial.Should().Be(75);
                        mutado.Should().Be(0);
                        restaurado.Should().Be(75);
                    }
                }
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
            }
        }

        [Fact]
        public void FormPrincipal_AlternarMudoIniciandoZerado_DeveRestaurarParaCem()
        {
            // Arrange
            string pasta = Path.Combine(Path.GetTempPath(), "BotaoAlertaMudoZeroTests_" + Guid.NewGuid().ToString("N"));
            Preferencias.DefinirPastaTeste(pasta);
            Preferencias.SalvarVolume(0);

            try
            {
                using (EventWaitHandle evento = new EventWaitHandle(false, EventResetMode.AutoReset))
                using (FormPrincipal form = new FormPrincipal(evento))
                {
                    // Act
                    form.AlternarMudo(testarSom: false);

                    // Assert
                    form.VolumeAtual.Should().Be(100);
                }
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
            }
        }
    }
}

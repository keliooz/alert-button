using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    [CollectionDefinition("Preferencias", DisableParallelization = true)]
    public sealed class PreferenciasCollection
    {
    }

    [Collection("Preferencias")]
    public sealed class PreferenciasTests : IDisposable
    {
        private readonly string _pastaTemporaria;

        public PreferenciasTests()
        {
            _pastaTemporaria = Path.Combine(Path.GetTempPath(), "BotaoAlertaPrefTests_" + Guid.NewGuid().ToString("N"));
            Preferencias.DefinirPastaTeste(_pastaTemporaria);
        }

        [Fact]
        public void ObterESalvar_ConfiguracaoUnificada_DevePersistirEmConfigJson()
        {
            // Arrange
            ConfiguracaoApp config = new ConfiguracaoApp
            {
                Volume = 75,
                PortaUdp = 46000,
                RepeticoesSom = 3,
                ModoInicial = (int)ModoInicialAplicativo.ModoFlutuante
            };

            // Act
            Preferencias.Salvar(config);
            Preferencias.DefinirPastaTeste(_pastaTemporaria);
            ConfiguracaoApp lida = Preferencias.Obter();

            // Assert
            using (new AssertionScope())
            {
                File.Exists(Path.Combine(_pastaTemporaria, "config.json")).Should().BeTrue();
                lida.Volume.Should().Be(75);
                lida.PortaUdp.Should().Be(46000);
                lida.RepeticoesSom.Should().Be(3);
                lida.ModoInicial.Should().Be((int)ModoInicialAplicativo.ModoFlutuante);
            }
        }

        [Theory]
        [InlineData(-15, 0)]
        [InlineData(0, 0)]
        [InlineData(42, 42)]
        [InlineData(180, 100)]
        public void SalvarVolume_ForaDosLimites_DeveLimitarEntreZeroECem(int entrada, int esperado)
        {
            // Act
            Preferencias.SalvarVolume(entrada);
            int lido = Preferencias.LerVolume();

            // Assert
            lido.Should().Be(esperado);
        }

        [Fact]
        public void SalvarEConsultarCanalSegredo_ComDpapi_DeveCifrarEmDiscoEDescifrarEmMemoria()
        {
            // Act
            Preferencias.SalvarCanalSegredo("frequencia-secreta-99");
            string jsonEmDisco = File.ReadAllText(Path.Combine(_pastaTemporaria, "config.json"));
            string segredoLido = Preferencias.LerCanalSegredo();

            // Assert
            using (new AssertionScope())
            {
                jsonEmDisco.Should().NotContain("frequencia-secreta-99");
                segredoLido.Should().Be("frequencia-secreta-99");
            }
        }

        [Fact]
        public void Obter_ComArquivosLegados_DeveMigrarParaConfigJson()
        {
            // Arrange
            Directory.CreateDirectory(_pastaTemporaria);
            File.WriteAllText(Path.Combine(_pastaTemporaria, "volume.txt"), "64");
            File.WriteAllText(Path.Combine(_pastaTemporaria, "sobreposto.txt"), "120;240;140");
            Preferencias.DefinirPastaTeste(_pastaTemporaria);

            // Act
            ConfiguracaoApp migrada = Preferencias.Obter();
            (Point? posicao, int tamanho) = Preferencias.LerSobreposto(116, 72, 260);

            // Assert
            using (new AssertionScope())
            {
                migrada.Volume.Should().Be(64);
                posicao.Should().Be(new Point(120, 240));
                tamanho.Should().Be(140);
            }
        }

        [Fact]
        public void Salvar_ValoresInvalidos_DeveNormalizarParaLimitesSeguros()
        {
            // Arrange
            ConfiguracaoApp invalida = new ConfiguracaoApp
            {
                Volume = 999,
                PortaUdp = 80,
                RepeticoesSom = 50,
                ModoInicial = 99
            };

            // Act
            Preferencias.Salvar(invalida);
            ConfiguracaoApp lida = Preferencias.Obter();

            // Assert
            using (new AssertionScope())
            {
                lida.Volume.Should().Be(100);
                lida.PortaUdp.Should().Be(45800);
                lida.RepeticoesSom.Should().Be(10);
                lida.ModoInicial.Should().Be((int)ModoInicialAplicativo.JanelaNormal);
            }
        }

        [Fact]
        public void SalvarSobreposto_ELerSobreposto_DevePersistirPosicaoETamanho()
        {
            // Act
            Preferencias.SalvarSobreposto(new Point(320, 480), 180);
            Preferencias.DefinirPastaTeste(_pastaTemporaria);
            (Point? posicao, int tamanho) = Preferencias.LerSobreposto(116, 72, 260);

            // Assert
            using (new AssertionScope())
            {
                posicao.Should().Be(new Point(320, 480));
                tamanho.Should().Be(180);
            }
        }

        [Fact]
        public void SalvarCanalSegredo_Vazio_DeveLimparCanalSalvo()
        {
            // Arrange
            Preferencias.SalvarCanalSegredo("canal-temporario");

            // Act
            Preferencias.SalvarCanalSegredo(string.Empty);
            string segredo = Preferencias.LerCanalSegredo();

            // Assert
            segredo.Should().BeNull();
        }

        [Fact]
        public void Obter_ComCanalDatLegado_DeveMigrarParaConfigJson()
        {
            // Arrange
            Directory.CreateDirectory(_pastaTemporaria);
            byte[] entropia = Encoding.UTF8.GetBytes("BotaoAlerta.Canal.v1");
            byte[] protegido = ProtectedData.Protect(
                Encoding.UTF8.GetBytes("canal-legado-dpapi"), entropia, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(Path.Combine(_pastaTemporaria, "canal.dat"), protegido);
            Preferencias.DefinirPastaTeste(_pastaTemporaria);

            // Act
            string segredo = Preferencias.LerCanalSegredo();

            // Assert
            segredo.Should().Be("canal-legado-dpapi");
        }

        public void Dispose()
        {
            if (Directory.Exists(_pastaTemporaria))
                Directory.Delete(_pastaTemporaria, recursive: true);
        }
    }
}

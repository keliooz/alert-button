using System;
using System.IO;
using System.Text;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    [Collection("Preferencias")]
    public sealed class SegurancaRedeTests
    {
        [Fact]
        public void Empacotar_ETentarDesempacotar_MesmoCanal_DeveRetornarDadosOriginais()
        {
            // Arrange
            SegurancaRede emissor = new SegurancaRede("canal-empresa-123");
            SegurancaRede receptor = new SegurancaRede("canal-empresa-123");
            byte[] pacote = emissor.Empacotar("id-01", "maria", "RECEPCAO");

            // Act
            bool valido = receptor.TentarDesempacotar(
                pacote, out string id, out string usuario, out string computador);

            // Assert
            using (new AssertionScope())
            {
                valido.Should().BeTrue();
                id.Should().Be("id-01");
                usuario.Should().Be("maria");
                computador.Should().Be("RECEPCAO");
            }
        }

        [Fact]
        public void TentarDesempacotar_CanalDiferente_DeveRejeitarPacote()
        {
            // Arrange
            SegurancaRede emissor = new SegurancaRede("canal-a");
            SegurancaRede receptor = new SegurancaRede("canal-b");
            byte[] pacote = emissor.Empacotar("id-02", "joao", "ESTOQUE");

            // Act
            bool valido = receptor.TentarDesempacotar(pacote, out _, out _, out _);

            // Assert
            valido.Should().BeFalse();
        }

        [Fact]
        public void TentarDesempacotar_PacoteAdulterado_DeveRejeitarPacote()
        {
            // Arrange
            SegurancaRede seguranca = new SegurancaRede("canal-seguro");
            byte[] pacote = seguranca.Empacotar("id-03", "ana", "FINANCEIRO");
            string texto = Encoding.UTF8.GetString(pacote);
            string[] partes = texto.Split('|');
            char alterado = partes[1][0] == 'A' ? 'B' : 'A';
            byte[] pacoteAdulterado = Encoding.UTF8.GetBytes(
                $"{partes[0]}|{alterado}{partes[1].Substring(1)}|{partes[2]}");

            // Act
            bool valido = seguranca.TentarDesempacotar(pacoteAdulterado, out _, out _, out _);

            // Assert
            valido.Should().BeFalse();
        }

        [Theory]
        [InlineData("BotaoAlerta/1\nid\nmaria\nPC")]
        [InlineData("BotaoAlerta/2|invalido")]
        [InlineData("BotaoAlerta/2|@@@|@@@")]
        [InlineData("")]
        public void TentarDesempacotar_FormatoInvalidoOuProtocoloAntigo_DeveRetornarFalso(string conteudo)
        {
            // Arrange
            SegurancaRede seguranca = new SegurancaRede("canal-seguro");
            byte[] pacote = Encoding.UTF8.GetBytes(conteudo);

            // Act
            bool valido = seguranca.TentarDesempacotar(pacote, out _, out _, out _);

            // Assert
            valido.Should().BeFalse();
        }

        [Fact]
        public void TentarDesempacotar_TimestampExpirado_DeveRejeitarReplay()
        {
            // Arrange
            SegurancaRede seguranca = new SegurancaRede("canal-seguro");
            long timestampAntigo = DateTimeOffset.UtcNow.AddSeconds(-45).ToUnixTimeSeconds();
            byte[] pacoteAntigo = seguranca.EmpacotarComTimestamp("id-04", "carlos", "PORTARIA", timestampAntigo);

            // Act
            bool valido = seguranca.TentarDesempacotar(pacoteAntigo, out _, out _, out _);

            // Assert
            valido.Should().BeFalse();
        }

        [Fact]
        public void Construtor_ComArquivoCanalKey_DeveLerESalvarComDpapi()
        {
            // Arrange
            string pastaTemp = Path.Combine(
                Path.GetTempPath(), "BotaoAlertaCanalTests_" + Guid.NewGuid().ToString("N"));
            string arquivoKey = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "canal.key");
            Preferencias.DefinirPastaTeste(pastaTemp);
            File.WriteAllText(arquivoKey, "frequencia-canal-key-2026", Encoding.UTF8);

            try
            {
                // Act
                SegurancaRede emissor = new SegurancaRede();
                SegurancaRede receptor = new SegurancaRede("frequencia-canal-key-2026");
                byte[] pacote = emissor.Empacotar("id-key", "maria", "RECEPCAO");
                bool valido = receptor.TentarDesempacotar(pacote, out string id, out _, out _);

                // Assert
                using (new AssertionScope())
                {
                    valido.Should().BeTrue();
                    id.Should().Be("id-key");
                    Preferencias.LerCanalSegredo().Should().Be("frequencia-canal-key-2026");
                }
            }
            finally
            {
                if (File.Exists(arquivoKey)) File.Delete(arquivoKey);
                if (Directory.Exists(pastaTemp)) Directory.Delete(pastaTemp, recursive: true);
            }
        }
    }
}

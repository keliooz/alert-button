using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    public sealed class RegistroLogTests : IDisposable
    {
        private readonly string _pastaTemporaria;
        private readonly RegistroLog _log;

        public RegistroLogTests()
        {
            _pastaTemporaria = Path.Combine(Path.GetTempPath(), "BotaoAlertaLogTests_" + Guid.NewGuid().ToString("N"));
            _log = new RegistroLog(_pastaTemporaria);
        }

        [Fact]
        public void Registrar_EListar_DeveGravarEmArquivoMensalEFiltrarPorTipo()
        {
            // Arrange
            _log.Registrar("Enviado", "maria", "RECEPCAO", "Local");
            _log.Registrar("Recebido", "joao", "ESTOQUE", "192.168.1.50");

            // Act
            List<ItemLog> todos = _log.Listar(DateTime.Today, DateTime.Today, "Todos");
            List<ItemLog> apenasRecebidos = _log.Listar(DateTime.Today, DateTime.Today, "Recebido");
            string arquivoMensal = Path.Combine(_pastaTemporaria, "logs", $"log-{DateTime.Now:yyyy-MM}.csv");

            // Assert
            using (new AssertionScope())
            {
                File.Exists(arquivoMensal).Should().BeTrue();
                todos.Should().HaveCount(2);
                apenasRecebidos.Should().ContainSingle();
                apenasRecebidos[0].Usuario.Should().Be("joao");
                apenasRecebidos[0].IpOrigem.Should().Be("192.168.1.50");
            }
        }

        [Fact]
        public void Listar_ArquivoLegadoQuatroColunas_DeveLerSemPerderDados()
        {
            // Arrange
            Directory.CreateDirectory(_pastaTemporaria);
            string arquivoLegado = Path.Combine(_pastaTemporaria, "log.csv");
            string conteudo = "DataHora;Tipo;Usuario;Computador" + Environment.NewLine
                + "2026-01-15 14:32:10;Enviado;maria;RECEPCAO" + Environment.NewLine;
            File.WriteAllText(arquivoLegado, conteudo, new UTF8Encoding(true));

            // Act
            List<ItemLog> itens = _log.Listar(new DateTime(2026, 1, 1), new DateTime(2026, 1, 31), "Todos");

            // Assert
            using (new AssertionScope())
            {
                itens.Should().ContainSingle();
                itens[0].Usuario.Should().Be("maria");
                itens[0].Computador.Should().Be("RECEPCAO");
                itens[0].IpOrigem.Should().BeEmpty();
            }
        }

        [Fact]
        public void ExportarPara_ComFiltroETextoFormula_DeveProtegerContraCsvInjection()
        {
            // Arrange
            _log.Registrar("Enviado", "=CMD()", "PC;\"01\"", "Local");
            _log.Registrar("Recebido", "joao", "ESTOQUE", "10.0.0.5");
            string destino = Path.Combine(_pastaTemporaria, "exportado.csv");

            // Act
            _log.ExportarPara(destino, DateTime.Today, DateTime.Today, "Enviado");
            string[] linhas = File.ReadAllLines(destino, Encoding.UTF8);

            // Assert
            using (new AssertionScope())
            {
                linhas.Should().HaveCount(2);
                linhas[0].Should().Be("DataHora;Tipo;Usuario;Computador;IpOrigem");
                linhas[1].Should().Contain("'=CMD()");
                linhas[1].Should().Contain("\"PC;\"\"01\"\"\"");
            }
        }

        [Fact]
        public void Listar_ComIntervaloDeDatas_DeveRetornarApenasRegistrosDoPeriodo()
        {
            // Arrange
            string pastaLogs = Path.Combine(_pastaTemporaria, "logs");
            Directory.CreateDirectory(pastaLogs);
            string conteudoNov = "DataHora;Tipo;Usuario;Computador;IpOrigem" + Environment.NewLine
                + "2026-11-10 09:00:00;Enviado;ana;PC1;Local" + Environment.NewLine;
            string conteudoDez = "DataHora;Tipo;Usuario;Computador;IpOrigem" + Environment.NewLine
                + "2026-12-05 10:00:00;Recebido;bruno;PC2;10.0.0.2" + Environment.NewLine
                + "2026-12-20 11:00:00;Enviado;carla;PC3;Local" + Environment.NewLine
                + "2026-12-30 12:00:00;Recebido;diego;PC4;10.0.0.4" + Environment.NewLine;

            File.WriteAllText(Path.Combine(pastaLogs, "log-2026-11.csv"), conteudoNov, new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(pastaLogs, "log-2026-12.csv"), conteudoDez, new UTF8Encoding(true));

            // Act
            List<ItemLog> filtrados = _log.Listar(new DateTime(2026, 12, 1), new DateTime(2026, 12, 25), "Todos");

            // Assert
            using (new AssertionScope())
            {
                filtrados.Should().HaveCount(2);
                filtrados[0].Usuario.Should().Be("carla");
                filtrados[1].Usuario.Should().Be("bruno");
            }
        }

        [Theory]
        [InlineData("=1+1")]
        [InlineData("+soma")]
        [InlineData("-menos")]
        [InlineData("@arroba")]
        public void Registrar_EListar_ComPrefixosDeFormula_DevePreservarTextoOriginal(string valorOriginal)
        {
            // Arrange & Act
            _log.Registrar("Enviado", valorOriginal, "PC", "Local");
            List<ItemLog> itens = _log.Listar(DateTime.Today, DateTime.Today, "Todos");

            // Assert
            itens.Should().ContainSingle(i => i.Usuario == valorOriginal);
        }

        public void Dispose()
        {
            if (Directory.Exists(_pastaTemporaria))
                Directory.Delete(_pastaTemporaria, recursive: true);
        }
    }
}

using System;
using System.IO;
using FluentAssertions;
using Xunit;

namespace BotaoAlerta.Tests
{
    public sealed class AtualizadorTests
    {
        [Theory]
        [InlineData("v1.2.0", "1.1.0.0", true)]
        [InlineData("1.1.1", "1.1.0.0", true)]
        [InlineData("v1.1.0", "1.1.0.0", false)]
        [InlineData("v1.0.0", "1.1.0.0", false)]
        [InlineData("invalida", "1.1.0.0", false)]
        [InlineData("", "1.1.0.0", false)]
        public void EhMaisNova_ComparandoTags_DeveRetornarResultadoEsperado(
            string tagRemota,
            string versaoAtualTexto,
            bool esperado)
        {
            // Arrange
            Version versaoAtual = Version.Parse(versaoAtualTexto);

            // Act
            bool resultado = Atualizador.EhMaisNova(tagRemota, versaoAtual);

            // Assert
            resultado.Should().Be(esperado);
        }

        [Theory]
        [InlineData("https://github.com/keliooz/alert-button/releases/download/v1.2.0/BotaoAlerta.exe", true)]
        [InlineData("https://objects.githubusercontent.com/github-production-release-asset/BotaoAlerta.exe", true)]
        [InlineData("http://github.com/keliooz/alert-button/BotaoAlerta.exe", false)]
        [InlineData("https://evil.example.com/BotaoAlerta.exe", false)]
        [InlineData("", false)]
        public void EhUrlPermitida_ValidandoOrigem_DeveAceitarApenasHttpsDoGitHub(string url, bool esperado)
        {
            // Act
            bool permitida = Atualizador.EhUrlPermitida(url);

            // Assert
            permitida.Should().Be(esperado);
        }

        [Fact]
        public void EhExecutavelValido_ComAssinaturaMzETamanhoMinimo_DeveRetornarVerdadeiro()
        {
            // Arrange
            string arquivo = Path.Combine(Path.GetTempPath(), "BotaoAlertaExeTest_" + Guid.NewGuid().ToString("N"));
            byte[] conteudo = new byte[2048];
            conteudo[0] = 0x4D;
            conteudo[1] = 0x5A;
            File.WriteAllBytes(arquivo, conteudo);

            try
            {
                // Act
                bool valido = Atualizador.EhExecutavelValido(arquivo);

                // Assert
                valido.Should().BeTrue();
            }
            finally
            {
                if (File.Exists(arquivo)) File.Delete(arquivo);
            }
        }

        [Fact]
        public void EhExecutavelValido_SemAssinaturaMz_DeveRetornarFalso()
        {
            // Arrange
            string arquivo = Path.Combine(Path.GetTempPath(), "BotaoAlertaInvalido_" + Guid.NewGuid().ToString("N"));
            File.WriteAllBytes(arquivo, new byte[2048]);

            try
            {
                // Act
                bool valido = Atualizador.EhExecutavelValido(arquivo);

                // Assert
                valido.Should().BeFalse();
            }
            finally
            {
                if (File.Exists(arquivo)) File.Delete(arquivo);
            }
        }
    }
}

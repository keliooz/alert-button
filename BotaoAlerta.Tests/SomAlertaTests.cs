using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    public sealed class SomAlertaTests
    {
        [Fact]
        public void GerarWav_VolumePositivo_DeveGerarCabecalhoRiffWaveETamanhoCorreto()
        {
            // Arrange
            const int repeticoes = 2;
            const int tamanhoEsperado = 44 + (44100 / 4) * 2 * repeticoes * sizeof(short);

            // Act
            using (MemoryStream wav = SomAlerta.GerarWav(80, repeticoes))
            {
                byte[] bytes = wav.ToArray();

                // Assert
                using (new AssertionScope())
                {
                    bytes.Length.Should().Be(tamanhoEsperado);
                    Encoding.ASCII.GetString(bytes, 0, 4).Should().Be("RIFF");
                    Encoding.ASCII.GetString(bytes, 8, 8).Should().Be("WAVEfmt ");
                    Encoding.ASCII.GetString(bytes, 36, 4).Should().Be("data");
                }
            }
        }

        [Fact]
        public void GerarWav_VolumeZero_DeveGerarAmostrasSilenciosas()
        {
            // Act
            using (MemoryStream wav = SomAlerta.GerarWav(0, 1))
            {
                byte[] bytes = wav.ToArray();

                // Assert
                bytes.Skip(44).Should().OnlyContain(b => b == 0);
            }
        }

        [Theory]
        [InlineData(-20, 0)]
        [InlineData(200, 100)]
        public void GerarWav_VolumeForaDosLimites_DeveProduzirMesmoAudioDoLimite(int volumeEntrada, int volumeLimite)
        {
            // Act
            using (MemoryStream entrada = SomAlerta.GerarWav(volumeEntrada, 1))
            using (MemoryStream esperado = SomAlerta.GerarWav(volumeLimite, 1))
            {
                // Assert
                entrada.ToArray().Should().Equal(esperado.ToArray());
            }
        }
    }
}

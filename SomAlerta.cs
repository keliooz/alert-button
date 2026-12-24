using System;
using System.IO;
using System.Media;
using System.Text;

namespace BotaoAlerta
{
    /// <summary>
    /// Sirene de dois tons gerada em memória, sem depender de arquivo de áudio.
    /// </summary>
    internal sealed class SomAlerta : IDisposable
    {
        private const int TaxaAmostragem = 44100;
        private const double DuracaoTom = 0.25;
        private static readonly double[] Tons = { 960, 720 }; // Hz

        private SoundPlayer _player;

        /// <summary>De 0 (mudo) a 100. Vale só para este aplicativo.</summary>
        public int Volume { get; set; } = 100;

        /// <summary>Quantidade de repetições da sirene (1 a 10).</summary>
        public int Repeticoes { get; set; } = 5;

        /// <summary>Toca sem travar a tela. Se já estiver tocando, recomeça.</summary>
        public void Tocar() => Reproduzir(Math.Max(1, Math.Min(10, Repeticoes)));

        /// <summary>Amostra curta, para ouvir o volume escolhido.</summary>
        public void Testar() => Reproduzir(1);

        public void Dispose() => Parar();

        private void Reproduzir(int repeticoes)
        {
            Parar();
            if (Volume <= 0) return;

            _player = new SoundPlayer(GerarWav(Volume, repeticoes));
            _player.Play();
        }

        private void Parar()
        {
            _player?.Stop();
            _player?.Dispose();
            _player = null;
        }

        internal static MemoryStream GerarWav(int volume, int repeticoes)
        {
            var amostrasPorTom = (int)(TaxaAmostragem * DuracaoTom);
            var bytesDados = amostrasPorTom * Tons.Length * repeticoes * sizeof(short);

            // Curva quadrática: o ouvido não é linear, assim o controle parece uniforme.
            var fracao = Math.Max(0, Math.Min(100, volume)) / 100.0;
            var ganho = 1.3 * fracao * fracao;

            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);

            // Cabeçalho WAV: PCM, mono, 16 bits.
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytesDados);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(TaxaAmostragem);
            w.Write(TaxaAmostragem * sizeof(short));
            w.Write((short)sizeof(short));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytesDados);

            const int rampa = TaxaAmostragem / 200; // 5 ms, evita estalos entre os tons
            for (var r = 0; r < repeticoes; r++)
            {
                foreach (var tom in Tons)
                {
                    for (var i = 0; i < amostrasPorTom; i++)
                    {
                        var fase = 2 * Math.PI * tom * i / TaxaAmostragem;
                        // O terceiro harmônico deixa o som mais áspero e fácil de notar.
                        var onda = 0.75 * Math.Sin(fase) + 0.25 * Math.Sin(3 * fase);
                        // Pico da onda é 0,71; com o ganho máximo de 1,3 fica alto sem distorcer.
                        var envelope = Math.Min(1.0, Math.Min(i, amostrasPorTom - 1 - i) / (double)rampa);
                        w.Write((short)(onda * envelope * ganho * short.MaxValue));
                    }
                }
            }

            w.Flush();
            stream.Position = 0;
            return stream;
        }
    }
}

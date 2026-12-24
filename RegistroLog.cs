using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace BotaoAlerta
{
    internal sealed class ItemLog
    {
        public ItemLog(DateTime dataHora, string tipo, string usuario, string computador, string ipOrigem)
        {
            DataHora = dataHora;
            Tipo = tipo;
            Usuario = usuario;
            Computador = computador;
            IpOrigem = ipOrigem;
        }

        public DateTime DataHora { get; }
        public string Tipo { get; }
        public string Usuario { get; }
        public string Computador { get; }
        public string IpOrigem { get; }
    }

    /// <summary>
    /// Grava os alertas em CSV mensal (separado por ";") e permite consultar e exportar com filtros.
    /// </summary>
    internal sealed class RegistroLog
    {
        private const string Cabecalho = "DataHora;Tipo;Usuario;Computador;IpOrigem";

        // Com BOM, para o Excel reconhecer os acentos.
        private static readonly Encoding Codificacao = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

        private readonly object _trava = new object();

        private readonly string _pastaBase;
        private readonly string _pastaLogs;
        private readonly string _arquivoLegado;

        public RegistroLog()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BotaoAlerta"))
        {
        }

        internal RegistroLog(string pastaBase)
        {
            _pastaBase = pastaBase;
            _pastaLogs = Path.Combine(_pastaBase, "logs");
            _arquivoLegado = Path.Combine(_pastaBase, "log.csv");
        }

        public void Registrar(string tipo, string usuario, string computador, string ipOrigem)
        {
            DateTime agora = DateTime.Now;
            string linha = string.Join(";",
                agora.ToString("yyyy-MM-dd HH:mm:ss"),
                Campo(tipo), Campo(usuario), Campo(computador), Campo(ipOrigem ?? string.Empty));

            string caminho = CaminhoMensal(agora);
            lock (_trava)
            {
                CriarSeNaoExistir(caminho);
                File.AppendAllText(caminho, linha + Environment.NewLine, Codificacao);
            }
        }

        public List<ItemLog> Listar(DateTime? inicio, DateTime? fim, string tipoFiltro)
        {
            List<ItemLog> itens = new List<ItemLog>();
            lock (_trava)
            {
                foreach (string arquivo in ArquivosDisponiveis())
                    LerArquivo(arquivo, itens);
            }

            IEnumerable<ItemLog> consulta = itens;
            if (inicio is DateTime dataInicio)
                consulta = consulta.Where(i => i.DataHora >= dataInicio.Date);

            if (fim is DateTime dataFim)
                consulta = consulta.Where(i => i.DataHora <= dataFim.Date.AddDays(1).AddTicks(-1));

            if (!string.IsNullOrWhiteSpace(tipoFiltro) && tipoFiltro != "Todos")
                consulta = consulta.Where(i => string.Equals(i.Tipo, tipoFiltro, StringComparison.OrdinalIgnoreCase));

            return consulta.OrderByDescending(i => i.DataHora).ToList();
        }

        public void ExportarPara(string destino, DateTime? inicio, DateTime? fim, string tipoFiltro)
        {
            List<ItemLog> filtrados = Listar(inicio, fim, tipoFiltro);
            filtrados.Reverse();

            List<string> linhas = new List<string>(filtrados.Count + 1) { Cabecalho };
            foreach (ItemLog item in filtrados)
            {
                linhas.Add(string.Join(";",
                    item.DataHora.ToString("yyyy-MM-dd HH:mm:ss"),
                    Campo(item.Tipo),
                    Campo(item.Usuario),
                    Campo(item.Computador),
                    Campo(item.IpOrigem)));
            }

            File.WriteAllLines(destino, linhas, Codificacao);
        }

        private string CaminhoMensal(DateTime data)
        {
            return Path.Combine(_pastaLogs, $"log-{data:yyyy-MM}.csv");
        }

        private IEnumerable<string> ArquivosDisponiveis()
        {
            if (File.Exists(_arquivoLegado)) yield return _arquivoLegado;

            if (!Directory.Exists(_pastaLogs)) yield break;

            foreach (string arquivo in Directory.EnumerateFiles(_pastaLogs, "log-*.csv"))
                yield return arquivo;
        }

        private static void LerArquivo(string caminho, List<ItemLog> destino)
        {
            string[] linhas = File.ReadAllLines(caminho, Codificacao);
            for (int i = 1; i < linhas.Length; i++)
            {
                string linha = linhas[i];
                if (string.IsNullOrWhiteSpace(linha)) continue;

                List<string> colunas = DividirCsv(linha);
                if (colunas.Count < 4) continue;

                if (!DateTime.TryParseExact(
                        colunas[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime dataHora))
                {
                    continue;
                }

                string ip = colunas.Count >= 5 ? colunas[4] : string.Empty;
                destino.Add(new ItemLog(dataHora, LimparPrefixo(colunas[1]), LimparPrefixo(colunas[2]),
                    LimparPrefixo(colunas[3]), LimparPrefixo(ip)));
            }
        }

        private static void CriarSeNaoExistir(string caminho)
        {
            if (File.Exists(caminho)) return;

            Directory.CreateDirectory(Path.GetDirectoryName(caminho));
            File.WriteAllText(caminho, Cabecalho + Environment.NewLine, Codificacao);
        }

        private static string Campo(string valor)
        {
            if (valor.Length > 0 && "=+-@".IndexOf(valor[0]) >= 0)
                valor = "'" + valor;

            return valor.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0
                ? "\"" + valor.Replace("\"", "\"\"") + "\""
                : valor;
        }

        private static string LimparPrefixo(string valor)
        {
            if (valor.Length > 1 && valor[0] == '\'' && "=+-@".IndexOf(valor[1]) >= 0)
                return valor.Substring(1);

            return valor;
        }

        private static List<string> DividirCsv(string linha)
        {
            List<string> colunas = new List<string>();
            StringBuilder atual = new StringBuilder();
            bool entreAspas = false;

            for (int i = 0; i < linha.Length; i++)
            {
                char c = linha[i];
                if (entreAspas)
                {
                    if (c == '"' && i + 1 < linha.Length && linha[i + 1] == '"')
                    {
                        atual.Append('"');
                        i++;
                    }
                    else if (c == '"')
                    {
                        entreAspas = false;
                    }
                    else
                    {
                        atual.Append(c);
                    }
                }
                else if (c == '"')
                {
                    entreAspas = true;
                }
                else if (c == ';')
                {
                    colunas.Add(atual.ToString());
                    atual.Clear();
                }
                else
                {
                    atual.Append(c);
                }
            }

            colunas.Add(atual.ToString());
            return colunas;
        }
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BotaoAlerta
{
    /// <summary>
    /// Gerencia configurações unificadas em config.json, DPAPI para o canal e inicialização no Windows.
    /// </summary>
    internal static class Preferencias
    {
        private const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string NomeValorRun = "BotaoAlerta";

        private static readonly byte[] EntropiaDpapi = Encoding.UTF8.GetBytes("BotaoAlerta.Canal.v1");
        private static readonly object Trava = new object();

        private static string _pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotaoAlerta");

        private static string ArquivoConfig => Path.Combine(_pasta, "config.json");
        private static string ArquivoVolumeLegado => Path.Combine(_pasta, "volume.txt");
        private static string ArquivoSobrepostoLegado => Path.Combine(_pasta, "sobreposto.txt");
        private static string ArquivoCanalLegado => Path.Combine(_pasta, "canal.dat");

        private static ConfiguracaoApp _cache;

        internal static void DefinirPastaTeste(string pasta)
        {
            lock (Trava)
            {
                _pasta = pasta;
                _cache = null;
            }
        }

        public static ConfiguracaoApp Obter()
        {
            lock (Trava)
            {
                if (_cache is not null) return Clonar(_cache);

                ConfiguracaoApp config = LerDoDisco();
                if (config is null)
                {
                    config = new ConfiguracaoApp();
                    MigrarArquivosLegados(config);
                    GravarNoDisco(config);
                }

                Normalizar(config);
                _cache = config;
                return Clonar(config);
            }
        }

        public static void Salvar(ConfiguracaoApp config)
        {
            lock (Trava)
            {
                Normalizar(config);
                _cache = Clonar(config);
                GravarNoDisco(_cache);
            }
        }

        public static int LerVolume() => Obter().Volume;

        public static void SalvarVolume(int volume)
        {
            ConfiguracaoApp config = Obter();
            config.Volume = Math.Max(0, Math.Min(100, volume));
            Salvar(config);
        }

        public static (Point? Posicao, int Tamanho) LerSobreposto(int tamanhoPadrao, int minimo, int maximo)
        {
            ConfiguracaoApp config = Obter();
            int tamanho = config.SobrepostoTamanho > 0 ? config.SobrepostoTamanho : tamanhoPadrao;
            tamanho = Math.Max(minimo, Math.Min(maximo, tamanho));

            Point? posicao = config.SobrepostoX.HasValue && config.SobrepostoY.HasValue
                ? new Point(config.SobrepostoX.Value, config.SobrepostoY.Value)
                : (Point?)null;

            return (posicao, tamanho);
        }

        public static void SalvarSobreposto(Point posicao, int tamanho)
        {
            ConfiguracaoApp config = Obter();
            config.SobrepostoX = posicao.X;
            config.SobrepostoY = posicao.Y;
            config.SobrepostoTamanho = tamanho;
            Salvar(config);
        }

        public static string LerCanalSegredo()
        {
            string base64 = Obter().CanalProtegidoBase64;
            if (string.IsNullOrWhiteSpace(base64)) return null;

            try
            {
                byte[] protegido = Convert.FromBase64String(base64);
                byte[] plano = ProtectedData.Unprotect(protegido, EntropiaDpapi, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plano).Trim();
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException)
            {
                return null;
            }
        }

        public static void SalvarCanalSegredo(string segredo)
        {
            ConfiguracaoApp config = Obter();
            if (string.IsNullOrWhiteSpace(segredo))
            {
                config.CanalProtegidoBase64 = string.Empty;
                Salvar(config);
                return;
            }

            try
            {
                byte[] plano = Encoding.UTF8.GetBytes(segredo.Trim());
                byte[] protegido = ProtectedData.Protect(plano, EntropiaDpapi, DataProtectionScope.CurrentUser);
                config.CanalProtegidoBase64 = Convert.ToBase64String(protegido);
                Salvar(config);
            }
            catch (CryptographicException)
            {
                // Ignora falha de proteção local.
            }
        }

        public static bool EstaNoInicioDoWindows()
        {
            try
            {
                using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(ChaveRun, writable: false))
                    return chave?.GetValue(NomeValorRun) is string valor && !string.IsNullOrWhiteSpace(valor);
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static bool DefinirInicioComWindows(bool ativar)
        {
            try
            {
                using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(ChaveRun, writable: true))
                {
                    if (chave is null) return false;

                    if (ativar)
                        chave.SetValue(NomeValorRun, "\"" + Application.ExecutablePath + "\"");
                    else
                        chave.DeleteValue(NomeValorRun, throwOnMissingValue: false);

                    return true;
                }
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static ConfiguracaoApp LerDoDisco()
        {
            try
            {
                if (!File.Exists(ArquivoConfig)) return null;

                DataContractJsonSerializer serializador = new DataContractJsonSerializer(typeof(ConfiguracaoApp));
                using (FileStream fluxo = File.OpenRead(ArquivoConfig))
                    return serializador.ReadObject(fluxo) as ConfiguracaoApp;
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.Serialization.SerializationException)
            {
                return null;
            }
        }

        private static void GravarNoDisco(ConfiguracaoApp config)
        {
            try
            {
                Directory.CreateDirectory(_pasta);
                DataContractJsonSerializer serializador = new DataContractJsonSerializer(typeof(ConfiguracaoApp));
                using (MemoryStream memoria = new MemoryStream())
                {
                    serializador.WriteObject(memoria, config);
                    File.WriteAllBytes(ArquivoConfig, memoria.ToArray());
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Mantém em memória durante a execução atual.
            }
        }

        private static void MigrarArquivosLegados(ConfiguracaoApp config)
        {
            try
            {
                if (File.Exists(ArquivoVolumeLegado)
                    && int.TryParse(File.ReadAllText(ArquivoVolumeLegado), out int volume))
                {
                    config.Volume = volume;
                }

                if (File.Exists(ArquivoSobrepostoLegado))
                {
                    string[] partes = File.ReadAllText(ArquivoSobrepostoLegado).Split(';');
                    if (partes.Length == 3
                        && int.TryParse(partes[0], out int x)
                        && int.TryParse(partes[1], out int y)
                        && int.TryParse(partes[2], out int tamanho))
                    {
                        config.SobrepostoX = x;
                        config.SobrepostoY = y;
                        config.SobrepostoTamanho = tamanho;
                    }
                }

                if (File.Exists(ArquivoCanalLegado))
                {
                    byte[] protegido = File.ReadAllBytes(ArquivoCanalLegado);
                    config.CanalProtegidoBase64 = Convert.ToBase64String(protegido);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Ignora erro na migração de arquivos legados.
            }
        }

        private static void Normalizar(ConfiguracaoApp config)
        {
            config.Volume = Math.Max(0, Math.Min(100, config.Volume));
            config.PortaUdp = config.PortaUdp < 1024 || config.PortaUdp > 65535 ? 45800 : config.PortaUdp;
            config.RepeticoesSom = Math.Max(1, Math.Min(10, config.RepeticoesSom));
            if (config.SobrepostoTamanho <= 0) config.SobrepostoTamanho = 116;
            if (!Enum.IsDefined(typeof(ModoInicialAplicativo), config.ModoInicial))
                config.ModoInicial = (int)ModoInicialAplicativo.JanelaNormal;
            if (config.CanalProtegidoBase64 is null) config.CanalProtegidoBase64 = string.Empty;
        }

        private static ConfiguracaoApp Clonar(ConfiguracaoApp origem)
        {
            return new ConfiguracaoApp
            {
                Volume = origem.Volume,
                SobrepostoX = origem.SobrepostoX,
                SobrepostoY = origem.SobrepostoY,
                SobrepostoTamanho = origem.SobrepostoTamanho,
                PortaUdp = origem.PortaUdp,
                CanalProtegidoBase64 = origem.CanalProtegidoBase64,
                RepeticoesSom = origem.RepeticoesSom,
                ModoInicial = origem.ModoInicial
            };
        }
    }
}

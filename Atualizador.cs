using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BotaoAlerta
{
    internal sealed class InfoAtualizacao
    {
        public InfoAtualizacao(string versaoTag, string urlDownload)
        {
            VersaoTag = versaoTag;
            UrlDownload = urlDownload;
        }

        public string VersaoTag { get; }
        public string UrlDownload { get; }
    }

    /// <summary>
    /// Consulta a última release no GitHub e substitui o executável atual com segurança.
    /// </summary>
    internal static class Atualizador
    {
        private const string UrlUltimaRelease = "https://api.github.com/repos/keliooz/alert-button/releases/latest";
        private const string NomeExecutavelAsset = "BotaoAlerta.exe";

        private static readonly HttpClient ClienteHttp = CriarClienteHttp();

        public static void LimparResiduos()
        {
            string exeAtual = Application.ExecutablePath;
            ApagarSeExistir(exeAtual + ".old");
            ApagarSeExistir(exeAtual + ".new");
        }

        public static async Task<InfoAtualizacao> BuscarAtualizacaoAsync()
        {
            using (HttpRequestMessage requisicao = new HttpRequestMessage(HttpMethod.Get, UrlUltimaRelease))
            using (HttpResponseMessage resposta = await ClienteHttp.SendAsync(requisicao).ConfigureAwait(false))
            {
                resposta.EnsureSuccessStatusCode();
                using (Stream fluxo = await resposta.Content.ReadAsStreamAsync().ConfigureAwait(false))
                {
                    DataContractJsonSerializer serializador = new DataContractJsonSerializer(typeof(ReleaseGitHub));
                    ReleaseGitHub release = serializador.ReadObject(fluxo) as ReleaseGitHub;
                    if (release is null || string.IsNullOrWhiteSpace(release.TagName)) return null;

                    Version versaoAtual = typeof(Atualizador).Assembly.GetName().Version;
                    if (!EhMaisNova(release.TagName, versaoAtual)) return null;

                    AtivoRelease asset = release.Assets?.Find(a =>
                        string.Equals(a.Name, NomeExecutavelAsset, StringComparison.OrdinalIgnoreCase));
                    if (asset is null || !EhUrlPermitida(asset.BrowserDownloadUrl)) return null;

                    return new InfoAtualizacao(release.TagName, asset.BrowserDownloadUrl);
                }
            }
        }

        public static async Task BaixarESubstituirAsync(string urlDownload)
        {
            if (!EhUrlPermitida(urlDownload))
                throw new InvalidOperationException("URL de download não permitida.");

            string exeAtual = Application.ExecutablePath;
            string caminhoNovo = exeAtual + ".new";
            string caminhoAntigo = exeAtual + ".old";

            ApagarSeExistir(caminhoNovo);
            using (HttpResponseMessage resposta = await ClienteHttp.GetAsync(
                urlDownload, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
            {
                resposta.EnsureSuccessStatusCode();
                using (Stream origem = await resposta.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (FileStream destino = File.Create(caminhoNovo))
                    await origem.CopyToAsync(destino).ConfigureAwait(false);
            }

            if (!EhExecutavelValido(caminhoNovo))
            {
                ApagarSeExistir(caminhoNovo);
                throw new InvalidOperationException("O arquivo baixado não é um executável válido.");
            }

            ApagarSeExistir(caminhoAntigo);
            File.Move(exeAtual, caminhoAntigo);
            try
            {
                File.Move(caminhoNovo, exeAtual);
            }
            catch (Exception)
            {
                if (!File.Exists(exeAtual) && File.Exists(caminhoAntigo))
                    File.Move(caminhoAntigo, exeAtual);
                throw;
            }

            ProcessStartInfo inicio = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c ping 127.0.0.1 -n 2 > nul & start \"\" \"{exeAtual}\"",
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true
            };
            Process.Start(inicio);
        }

        internal static bool EhMaisNova(string tagRemota, Version versaoAtual)
        {
            if (string.IsNullOrWhiteSpace(tagRemota) || versaoAtual is null) return false;

            string limpa = tagRemota.Trim().TrimStart('v', 'V');
            if (!Version.TryParse(limpa, out Version remota)) return false;

            Version normalizadaRemota = NormalizarVersao(remota);
            Version normalizadaAtual = NormalizarVersao(versaoAtual);
            return normalizadaRemota > normalizadaAtual;
        }

        internal static bool EhUrlPermitida(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;

            return url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)
                || url.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool EhExecutavelValido(string caminho)
        {
            if (!File.Exists(caminho)) return false;

            FileInfo info = new FileInfo(caminho);
            if (info.Length < 1024) return false;

            byte[] cabecalho = new byte[2];
            using (FileStream fluxo = File.OpenRead(caminho))
            {
                if (fluxo.Read(cabecalho, 0, 2) != 2) return false;
            }

            return cabecalho[0] == 0x4D && cabecalho[1] == 0x5A; // MZ
        }

        private static Version NormalizarVersao(Version v)
        {
            int build = v.Build < 0 ? 0 : v.Build;
            int revision = v.Revision < 0 ? 0 : v.Revision;
            return new Version(v.Major, v.Minor, build, revision);
        }

        private static HttpClient CriarClienteHttp()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpClient cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            cliente.DefaultRequestHeaders.UserAgent.ParseAdd("BotaoAlerta/1.1");
            return cliente;
        }

        private static void ApagarSeExistir(string caminho)
        {
            try
            {
                if (File.Exists(caminho)) File.Delete(caminho);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Ignora se o arquivo ainda estiver em uso.
            }
        }

        [DataContract]
        private sealed class ReleaseGitHub
        {
            [DataMember(Name = "tag_name")]
            public string TagName { get; set; }

            [DataMember(Name = "assets")]
            public List<AtivoRelease> Assets { get; set; }
        }

        [DataContract]
        private sealed class AtivoRelease
        {
            [DataMember(Name = "name")]
            public string Name { get; set; }

            [DataMember(Name = "browser_download_url")]
            public string BrowserDownloadUrl { get; set; }
        }
    }
}

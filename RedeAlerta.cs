using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BotaoAlerta
{
    /// <summary>
    /// Envia e recebe alertas entre os PCs da mesma rede local (broadcast UDP), sem servidor.
    /// </summary>
    internal sealed class RedeAlerta : IDisposable
    {
        public const int PortaPadrao = 45800;

        private const int Tentativas = 3; // UDP pode perder pacotes; repetidos são ignorados pelo id
        private const int CooldownSegundos = 5;

        private readonly object _trava = new object();
        private readonly Queue<string> _idsVistos = new Queue<string>();
        private readonly Dictionary<string, DateTime> _ultimosAlertasPorOrigem = new Dictionary<string, DateTime>();
        private SegurancaRede _seguranca = new SegurancaRede();
        private Socket _receptor;
        private volatile bool _encerrado;

        public int Porta { get; private set; } = PortaPadrao;

        /// <summary>Usuário, computador e IP de quem alertou. Chamado fora da thread da tela.</summary>
        public event Action<string, string, string> AlertaRecebido;

        /// <summary>Começa a escutar. Lança SocketException se a porta não puder ser aberta.</summary>
        public void Iniciar(int porta = PortaPadrao)
        {
            _encerrado = false;
            Porta = porta;
            _seguranca = new SegurancaRede();

            Socket receptor = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            receptor.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            receptor.Bind(new IPEndPoint(IPAddress.Any, Porta));
            _receptor = receptor;

            new Thread(() => Escutar(receptor)) { IsBackground = true, Name = "Receptor de alertas" }.Start();
        }

        public void Reiniciar(int novaPorta)
        {
            _encerrado = true;
            _receptor?.Close();
            _receptor = null;
            Iniciar(novaPorta);
        }

        /// <summary>Envia o alerta. Retorna false se não houver rede disponível.</summary>
        public async Task<bool> EnviarAsync(string usuario, string computador)
        {
            string id = Guid.NewGuid().ToString("N");
            JaVisto(id); // marca como visto para ignorar o próprio alerta quando ele voltar

            byte[] dados = _seguranca.Empacotar(id, usuario, computador);
            bool enviado = false;

            for (var i = 0; i < Tentativas; i++)
            {
                if (i > 0) await Task.Delay(100).ConfigureAwait(false);

                foreach (var destino in EnderecosBroadcast())
                    enviado |= Transmitir(dados, destino);
            }

            return enviado;
        }

        private bool Transmitir(byte[] dados, IPAddress destino)
        {
            try
            {
                using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    s.EnableBroadcast = true;
                    s.SendTo(dados, new IPEndPoint(destino, Porta));
                    return true;
                }
            }
            catch (SocketException)
            {
                return false; // esta placa falhou; as outras ainda podem funcionar
            }
        }

        private void Escutar(Socket receptor)
        {
            byte[] buffer = new byte[4096];
            while (!_encerrado && ReferenceEquals(_receptor, receptor))
            {
                try
                {
                    EndPoint origem = new IPEndPoint(IPAddress.Any, 0);
                    int tamanho = receptor.ReceiveFrom(buffer, ref origem);
                    byte[] pacote = new byte[tamanho];
                    Buffer.BlockCopy(buffer, 0, pacote, 0, tamanho);
                    string ipOrigem = (origem as IPEndPoint)?.Address.ToString() ?? string.Empty;
                    Processar(pacote, ipOrigem);
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    if (_encerrado || !ReferenceEquals(_receptor, receptor)) return;
                    Thread.Sleep(200);
                }
            }
        }

        internal void Processar(byte[] pacote, string ipOrigem)
        {
            if (!_seguranca.TentarDesempacotar(pacote, out string id, out string usuario, out string computador))
                return;

            if (JaVisto(id) || EmCooldown(ipOrigem, computador)) return;

            AlertaRecebido?.Invoke(usuario, computador, ipOrigem);
        }

        private bool EmCooldown(string ipOrigem, string computador)
        {
            string chave = ipOrigem + "|" + computador;
            DateTime agora = DateTime.UtcNow;

            lock (_trava)
            {
                if (_ultimosAlertasPorOrigem.TryGetValue(chave, out DateTime ultimo)
                    && (agora - ultimo).TotalSeconds < CooldownSegundos)
                {
                    return true;
                }

                _ultimosAlertasPorOrigem[chave] = agora;
                if (_ultimosAlertasPorOrigem.Count > 100)
                {
                    List<string> expirados = _ultimosAlertasPorOrigem
                        .Where(kv => (agora - kv.Value).TotalSeconds >= CooldownSegundos)
                        .Select(kv => kv.Key)
                        .ToList();
                    foreach (string item in expirados) _ultimosAlertasPorOrigem.Remove(item);
                }

                return false;
            }
        }

        private bool JaVisto(string id)
        {
            lock (_trava)
            {
                if (_idsVistos.Contains(id)) return true;

                _idsVistos.Enqueue(id);
                if (_idsVistos.Count > 200) _idsVistos.Dequeue();
                return false;
            }
        }

        /// <summary>Endereço de broadcast de cada placa ativa (cabo, Wi-Fi, VPN...).</summary>
        private static List<IPAddress> EnderecosBroadcast()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up
                         && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && a.IPv4Mask != null)
                .Select(a => Broadcast(a.Address, a.IPv4Mask))
                .Distinct()
                .ToList();
        }

        internal static IPAddress Broadcast(IPAddress ip, IPAddress mascara)
        {
            var m = mascara.GetAddressBytes();
            return new IPAddress(ip.GetAddressBytes().Select((b, i) => (byte)(b | ~m[i])).ToArray());
        }

        public void Dispose()
        {
            _encerrado = true;
            _receptor?.Close();
        }
    }
}

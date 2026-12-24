using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace BotaoAlerta.Tests
{
    [Collection("Preferencias")]
    public sealed class RedeAlertaTests
    {
        [Theory]
        [InlineData("192.168.1.42", "255.255.255.0", "192.168.1.255")]
        [InlineData("10.20.30.40", "255.255.0.0", "10.20.255.255")]
        [InlineData("172.16.5.130", "255.255.255.128", "172.16.5.255")]
        public void Broadcast_CalculoIpv4_DeveRetornarEnderecoDeBroadcastCorreto(
            string ipTexto,
            string mascaraTexto,
            string esperadoTexto)
        {
            // Arrange
            IPAddress ip = IPAddress.Parse(ipTexto);
            IPAddress mascara = IPAddress.Parse(mascaraTexto);

            // Act
            IPAddress broadcast = RedeAlerta.Broadcast(ip, mascara);

            // Assert
            broadcast.ToString().Should().Be(esperadoTexto);
        }

        [Fact]
        public void Processar_PacoteValido_DeveDispararEventoEIgnorarDuplicadoECooldown()
        {
            // Arrange
            Preferencias.DefinirPastaTeste(System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "BotaoAlertaRedeTests_" + System.Guid.NewGuid().ToString("N")));
            using (RedeAlerta rede = new RedeAlerta())
            {
                SegurancaRede seguranca = new SegurancaRede();
                List<(string Usuario, string Computador, string Ip)> recebidos =
                    new List<(string Usuario, string Computador, string Ip)>();
                rede.AlertaRecebido += (u, c, ip) => recebidos.Add((u, c, ip));

                byte[] pacote1 = seguranca.Empacotar("id-1", "maria", "RECEPCAO");
                byte[] pacote2MesmoRemetente = seguranca.Empacotar("id-2", "maria", "RECEPCAO");
                byte[] pacote3OutroRemetente = seguranca.Empacotar("id-3", "joao", "ESTOQUE");

                // Act
                rede.Processar(pacote1, "192.168.0.10");
                rede.Processar(pacote1, "192.168.0.10");
                rede.Processar(pacote2MesmoRemetente, "192.168.0.10");
                rede.Processar(pacote3OutroRemetente, "192.168.0.11");

                // Assert
                using (new AssertionScope())
                {
                    recebidos.Should().HaveCount(2);
                    recebidos[0].Should().Be(("maria", "RECEPCAO", "192.168.0.10"));
                    recebidos[1].Should().Be(("joao", "ESTOQUE", "192.168.0.11"));
                }
            }
        }

        [Fact]
        public void IniciarEReiniciar_EmPortasLivres_DeveAtualizarPortaSemErro()
        {
            // Arrange
            int porta1 = ObterPortaUdpLivre();
            int porta2 = ObterPortaUdpLivre();
            using (RedeAlerta rede = new RedeAlerta())
            {
                // Act
                rede.Iniciar(porta1);
                int portaInicial = rede.Porta;
                rede.Reiniciar(porta2);

                // Assert
                using (new AssertionScope())
                {
                    portaInicial.Should().Be(porta1);
                    rede.Porta.Should().Be(porta2);
                }
            }
        }

        private static int ObterPortaUdpLivre()
        {
            using (UdpClient cliente = new UdpClient(0))
                return ((IPEndPoint)cliente.Client.LocalEndPoint).Port;
        }
    }
}

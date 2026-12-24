using System.Runtime.Serialization;

namespace BotaoAlerta
{
    internal enum ModoInicialAplicativo
    {
        JanelaNormal = 0,
        ModoFlutuante = 1,
        Bandeja = 2
    }

    [DataContract]
    internal sealed class ConfiguracaoApp
    {
        [DataMember]
        public int Volume { get; set; } = 100;

        [DataMember]
        public int? SobrepostoX { get; set; }

        [DataMember]
        public int? SobrepostoY { get; set; }

        [DataMember]
        public int SobrepostoTamanho { get; set; } = 116;

        [DataMember]
        public int PortaUdp { get; set; } = 45800;

        [DataMember]
        public string CanalProtegidoBase64 { get; set; } = string.Empty;

        [DataMember]
        public int RepeticoesSom { get; set; } = 5;

        [DataMember]
        public int ModoInicial { get; set; } = (int)ModoInicialAplicativo.JanelaNormal;
    }
}

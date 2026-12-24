# Botão de Alerta

Aplicativo desktop para Windows com um único botão. Ao clicar em **ALERTA**, uma sirene toca em todos os computadores da mesma rede local que estiverem com o aplicativo aberto, inclusive no de quem clicou.

Cada alerta fica registrado em histórico local com rotação mensal, visualização em tabela e exportação em CSV.

## Como usar

1. [Baixe o `BotaoAlerta.exe` da última versão](https://github.com/keliooz/alert-button/releases/latest/download/BotaoAlerta.exe) e abra em cada computador. Não precisa instalar. As notas de cada versão ficam na página de [Releases](https://github.com/keliooz/alert-button/releases).
2. Na primeira vez, o Windows pergunta sobre o firewall. **Permita o acesso em redes privadas**, senão o computador não recebe os alertas.
3. Deixe o aplicativo rodando. Fechar ou minimizar a janela só a esconde: ele continua em segundo plano, com um ícone perto do relógio (ou dentro da setinha `^` da barra de tarefas). **Clicar no ícone toca o alerta na hora**, sem abrir a janela.
4. Clicando com o botão direito no ícone da bandeja aparecem: **Tocar alerta**, **Abrir**, **Modo flutuante**, **Histórico**, **Configurações**, **Verificar atualização** e **Sair**.

Para deixar o ícone sempre visível ao lado do ícone da internet, clique na setinha `^` e arraste o ícone vermelho para a barra de tarefas.

### Modo flutuante (sobreposto)

- Clique em **Flutuante** (na janela principal ou na bandeja) para exibir apenas o botão circular sempre no topo da tela.
- Clique e arraste para mover pela tela sem disparar o alerta; dê um clique parado para tocar.
- Passe o mouse sobre o botão para exibir a alça de redimensionamento (`72 px` a `260 px`) e o botão para voltar à janela normal.

### Volume, modo mudo e aviso visual

- O controle de **Volume** ajusta só a sirene deste computador e fica salvo em `config.json`.
- Clique no ícone de **alto-falante** ao lado do slider para alternar entre **Mudo (`0%`)** e o volume anterior.
- Quando estiver no **modo mudo**, ao receber um alerta o botão pisca na tela e, se o aplicativo estiver escondido na bandeja, um aviso visual vermelho próprio (`TopMost`) aparece no canto inferior direito mesmo com as notificações do Windows desativadas.

### Configurações e atualização

- Clique em **Config.** para ajustar:
  - **Senha do canal / grupo:** Isola alertas por equipe usando criptografia e assinatura na rede (vazio usa o canal padrão).
  - **Porta UDP:** Padrão `45800`.
  - **Repetições da sirene:** De `1` a `10`.
  - **Ao abrir o aplicativo:** Abrir janela normal, iniciar no modo flutuante ou minimizado na bandeja.
  - **Iniciar junto com o Windows:** Grava ou remove a inicialização automática no Registro do usuário (`HKCU\...\Run`).
- Pelo menu da bandeja, clique em **Verificar atualização** para baixar e aplicar automaticamente novas versões publicadas em **Releases**.

### Atualizando da versão 1.1.0 ou anterior

- **Atualize todos os computadores juntos.** A 1.2.0 mudou o protocolo de rede: versões antigas não recebem os alertas das novas, e vice-versa.
- **A primeira troca é manual.** As versões antigas não têm **Verificar atualização**: saia do aplicativo pelo ícone da bandeja, substitua o `BotaoAlerta.exe` e abra de novo.

**Requisitos:** Windows 10 (versão 1903 ou mais nova) ou Windows 11, que já trazem o .NET Framework 4.8.

## Histórico e Log

Clique em **Histórico** para visualizar os alertas diretamente no aplicativo, filtrar por período ou tipo (`Todos`, `Enviado`, `Recebido`) e clicar em **Exportar CSV** para salvar uma cópia compatível com o Excel.

| DataHora | Tipo | Usuario | Computador | IpOrigem |
| --- | --- | --- | --- | --- |
| 2026-01-15 14:32:10 | Enviado | maria | RECEPCAO | Local |
| 2026-01-15 15:05:47 | Recebido | joao | ESTOQUE | 192.168.1.50 |

- Os logs são gravados mensalmente em `%LocalAppData%\BotaoAlerta\logs\log-yyyy-MM.csv` (mantendo leitura de logs legados em `log.csv`).
- Todas as configurações ficam em `%LocalAppData%\BotaoAlerta\config.json`.

## Como funciona e Segurança

Não há servidor. O alerta é enviado por broadcast UDP (protocolo `BotaoAlerta/2`) na porta configurada (`45800` por padrão):

- Os pacotes são criptografados com **AES-256-CBC** e autenticados com **HMAC-SHA256** + timestamp (`30s` anti-replay), com proteção anti-spam (`5s` por origem).
- A senha do canal pode ser configurada na tela de **Configurações**, por arquivo `canal.key` ao lado do executável (salva localmente com **DPAPI**) ou injetada na compilação via `CANAL_SEGREDO`.
- Sem uma senha própria, vale o canal padrão, que é público (está neste repositório): quem estiver na mesma rede pode forjar um alerta. Para evitar isso, use a mesma senha própria em todos os computadores.
- Só alcança computadores na mesma sub-rede local e não há confirmação de entrega, não substituindo um sistema de emergência.

## Compilar e Testar

Abra o `BotaoAlerta.csproj` no Visual Studio 2022 ou mais novo, ou use o SDK do .NET:

```
dotnet build -c Release
dotnet test BotaoAlerta.Tests\BotaoAlerta.Tests.csproj -c Release
```

O executável fica em `bin/Release/net48/BotaoAlerta.exe`.

A cada push no `master` e em pull requests, o GitHub Actions compila o projeto. Para publicar uma versão com o `.exe` em Releases:

1. Atualize `<Version>` no `BotaoAlerta.csproj` (ex.: `1.3.0`) e faça o commit. O atualizador compara esse número com o da release.
2. Crie e envie a tag com o mesmo número:

```
git tag v1.3.0
git push origin master v1.3.0
```

## Estrutura

| Arquivo | Função |
| --- | --- |
| `FormPrincipal.cs` | Tela principal, bandeja, volume/mudo e coordenação geral |
| `FormSobreposto.cs` | Botão flutuante arrastável e redimensionável |
| `FormAvisoVisual.cs` | Aviso visual próprio em primeiro plano para o modo mudo |
| `FormHistorico.cs` | Visualizador e exportação filtrada do histórico |
| `FormConfiguracoes.cs` | Tela de configurações de canal, porta, sirene e inicialização |
| `BotaoRedondo.cs` | Desenho do botão circular e destaque visual |
| `Icones.cs` | Ícone da janela e da bandeja |
| `ConfiguracaoApp.cs` | Modelo serializável das configurações |
| `Preferencias.cs` | Persistência em `config.json`, DPAPI e inicialização no Windows |
| `SegurancaRede.cs` | Criptografia AES-256, HMAC-SHA256 e proteção anti-replay |
| `RedeAlerta.cs` | Envio, recebimento UDP e cooldown anti-spam |
| `SomAlerta.cs` | Geração e reprodução da sirene em memória |
| `RegistroLog.cs` | Gravação mensal, consulta filtrada e exportação CSV |
| `Atualizador.cs` | Verificação e atualização automática via GitHub Releases |
| `Program.cs` | Inicialização e controle de instância única |
| `BotaoAlerta.Tests/` | Suíte de testes unitários com xUnit e FluentAssertions |

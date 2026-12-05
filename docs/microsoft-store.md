# Microsoft Store

Guia do mantenedor para publicar o Glucose Taskbar na Microsoft Store como app Win32 (instalador EXE). A Store não reempacota o programa: ela baixa o instalador da URL informada e roda em modo silencioso. Quem instala pela Store não vê o aviso do SmartScreen.

## Pré-requisitos

- **Instalador assinado** com certificado confiável (a Store recusa EXE sem assinatura). Isso vem da SignPath; veja [release-and-signing.md](release-and-signing.md).
- **Release publicada** no GitHub com o instalador anexado. A URL precisa ser HTTPS e **versionada** (o arquivo não pode mudar depois de enviado):
  `https://github.com/RafaelBomfim128/GlucoseTaskbar/releases/download/v1.2.0/GlucoseTaskbarInstaller-1.2.0.exe`
- **Política de privacidade** pública: [privacy.md](privacy.md), pela URL
  `https://github.com/RafaelBomfim128/GlucoseTaskbar/blob/main/docs/privacy.md`

## Passo a passo

1. Crie a conta de desenvolvedor **individual** no [Partner Center](https://partner.microsoft.com/dashboard) (gratuita para pessoa física).
2. *Apps and games > New product > MSI or EXE app*. Reserve o nome **Glucose Taskbar**.
3. **Packages**: adicione o instalador.
   - Package URL: a URL versionada da release.
   - Architecture: x64. Language: Portuguese (Brazil) e English (United States). O mesmo instalador serve para os dois idiomas.
   - Installer parameters (silencioso): `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-`
   - Códigos de retorno: os padrões do Inno Setup (0 = sucesso) já atendem.
4. **Properties**: categoria *Health & fitness*. Informe a URL da política de privacidade e do site (o repositório). Em suporte, use a página de issues ou o e-mail de contato do README.
5. **Age ratings**: responda o questionário IARC. O app não tem conteúdo gerado por usuários, compras, chat nem compartilhamento de localização; o resultado esperado é classificação livre.
6. **Pricing and availability**: gratuito, todos os mercados (ou só Brasil e EUA, se preferir começar menor).
7. **Store listings**: preencha pt-BR e en-US com os textos abaixo e as capturas de tela.
8. Envie para certificação. Cada atualização depois disso é só trocar a URL do pacote pela nova versão e reenviar.

### Capturas de tela

Use as imagens de [images/](images/) (todas geradas com dados fictícios):

| pt-BR | en-US |
|---|---|
| `settings-display-pt.png` | `settings-display-en.png` |
| `settings-notifications-pt.png` | `settings-notifications-en.png` |
| `latest-readings-pt.png` | `latest-readings-en.png` |
| `alert-pt.png` | `alert-en.png` |

A Store pede no mínimo 1366×768 ou maior para capturas de desktop. Se recusar o tamanho, centralize a imagem sobre um fundo escuro com essa dimensão.

## Textos da listagem: português (Brasil)

**Nome:** Glucose Taskbar

**Descrição curta:**
Sua glicemia do Nightscout sempre visível ao lado da barra de tarefas do Windows.

**Descrição:**

O Glucose Taskbar mostra a sua glicemia em tempo real num pequeno widget ao lado da barra de tarefas, com seta de tendência, variação, tempo desde a última leitura, IOB, COB e bateria do celular ou do transmissor. Os dados vêm do seu próprio Nightscout, alimentado por xDrip+, AndroidAPS e outros apps compatíveis.

Dê dois cliques no widget para abrir as últimas leituras, com gráfico e lista. Ative alertas de glicemia alta, baixa e baixa urgente, de dados atrasados, de bateria fraca e o lembrete de troca de sensor. Os alertas aparecem sem tirar o foco do que você está fazendo.

O programa é gratuito e de código aberto (GPL-3.0). Ele se conecta somente ao endereço do Nightscout que você informar; nada é enviado para outros servidores.

Aviso: o Glucose Taskbar não é um dispositivo médico e não substitui o seu medidor, sensor ou as orientações da sua equipe de saúde. Não tome decisões de tratamento com base apenas nele.

**Recursos (um por linha):**
- Glicemia, tendência e variação ao lado da barra de tarefas
- IOB e COB do AndroidAPS ou do Careportal
- Bateria do celular ou do transmissor, com escolha do celular principal
- Janela de últimas leituras com gráfico de 3 a 24 horas
- Alertas de alta, baixa, baixa urgente, dados atrasados e bateria fraca
- Lembrete de troca de sensor
- Tema escuro, transparência e tamanho ajustáveis
- Português e inglês

**Palavras-chave:** glicemia, diabetes, Nightscout, xDrip, AndroidAPS, CGM, Libre

**Novidades desta versão (1.2.0):**
Novas configurações com tema escuro, janela de últimas leituras com gráfico, alertas de glicemia, dados atrasados, bateria e troca de sensor, suporte melhor ao AndroidAPS e instalador que já inclui o .NET.

## Store listing text: English (United States)

**Name:** Glucose Taskbar

**Short description:**
Your Nightscout glucose, always visible next to the Windows taskbar.

**Description:**

Glucose Taskbar shows your glucose in real time in a small widget next to the taskbar, with the trend arrow, delta, time since the last reading, IOB, COB and phone or transmitter battery. Data comes from your own Nightscout, fed by xDrip+, AndroidAPS and other compatible apps.

Double-click the widget to open your latest readings, with a chart and a list. Turn on alerts for high, low and urgent low glucose, stale data, low battery and a sensor change reminder. Alerts appear without taking focus from what you are doing.

The app is free and open source (GPL-3.0). It only connects to the Nightscout address you enter; nothing is sent to any other server.

Disclaimer: Glucose Taskbar is not a medical device and does not replace your meter, sensor or the advice of your healthcare team. Do not make treatment decisions based on it alone.

**Features (one per line):**
- Glucose, trend and delta next to the taskbar
- IOB and COB from AndroidAPS or Careportal
- Phone or transmitter battery, with a choice of main phone
- Latest readings window with a 3 to 24 hour chart
- High, low, urgent low, stale data and low battery alerts
- Sensor change reminder
- Dark theme, adjustable transparency and size
- English and Portuguese

**Keywords:** glucose, diabetes, Nightscout, xDrip, AndroidAPS, CGM, Libre

**What's new in this version (1.2.0):**
Redesigned dark settings, latest readings window with a chart, alerts for glucose, stale data, battery and sensor change, better AndroidAPS support, and an installer that already includes .NET.

## Depois (opcional)

- **winget**: com o instalador assinado numa URL estável, dá para enviar um manifesto ao repositório `microsoft/winget-pkgs` (ferramenta `wingetcreate`), e a instalação vira `winget install GlucoseTaskbar`.

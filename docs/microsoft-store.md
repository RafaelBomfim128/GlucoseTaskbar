# Microsoft Store

Guia do mantenedor para publicar o Glucose Taskbar na Microsoft Store como pacote **MSIX**. A própria Store assina o pacote, então não é preciso certificado de assinatura. Quem instala pela Store não vê o aviso do SmartScreen e recebe as atualizações automaticamente.

O instalador do GitHub (Inno Setup) continua existindo. Os dois são gerados a partir do mesmo código.

## Diferenças da versão da Store

- **Inicialização com o Windows:** usa a tarefa de inicialização do pacote, e não a chave `Run` do registro. Vem ligada, como no instalador, e passa a valer depois que a pessoa abre o programa pela primeira vez. Se a pessoa desativar o app em *Configurações > Aplicativos > Inicialização*, o programa não consegue reativá-lo sozinho; ele avisa e oferece abrir essa tela.
- **Configurações:** na primeira abertura, o programa copia as configurações da versão instalada pelo instalador (mesmo mecanismo da atualização da 1.1.0). 
- **Uma versão de cada vez:** a versão da Store oferece desinstalar a do instalador (pede administrador; se a pessoa recusar, não pergunta de novo). O instalador faz o contrário: se achar a versão da Store, pergunta e a remove, copiando antes as configurações. Por isso o executável da Store se chama `GlucoseTaskbarStore.exe`: o desinstalador das versões já publicadas fecha todo `GlucoseTaskbar.exe`.
- **Build:** `-p:MsixBuild=true` compila com as APIs do Windows usadas pela tarefa de inicialização (constante `MSIX`). O build normal fica sem elas, para o instalador não carregar DLLs a mais.

## Pré-requisitos

- **Conta individual** de desenvolvedor, gratuita. Cadastre-se por https://storedeveloper.microsoft.com com uma conta Microsoft pessoal; entrar direto pelo Partner Center leva ao fluxo antigo. Depois, tudo é feito no [Partner Center](https://partner.microsoft.com/dashboard).
- **Política de privacidade** pública: [privacy.md](privacy.md), pela URL
  `https://github.com/RafaelBomfim128/GlucoseTaskbar/blob/main/docs/privacy.md`

## Configurar (uma vez)

1. No Partner Center: *Apps and games > New product > **MSIX or PWA app***. Reserve o nome **Glucose Taskbar**.
2. Em *Product management > Product identity*, copie três valores:
   - `Package/Identity/Name` (ex.: `12345RafaelAssis.GlucoseTaskbar`)
   - `Package/Identity/Publisher` (ex.: `CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX`)
   - `Package/Properties/PublisherDisplayName`
3. No GitHub, em *Settings > Secrets and variables > Actions*, aba **Variables** (não *Secrets*, que o workflow não lê), crie:
   - `MSIX_IDENTITY_NAME`
   - `MSIX_PUBLISHER`
   - `MSIX_PUBLISHER_DISPLAY_NAME`

   Não são segredos: esses valores ficam visíveis no pacote de qualquer forma.

## Gerar o pacote

- **Pelo GitHub (recomendado):** com as variáveis criadas, o workflow "Release" de cada tag `v*` também gera o pacote. Ao terminar, abra a execução na aba *Actions* e baixe o artefato **msix** (um .zip com o `GlucoseTaskbar-<versão>-x64.msix`). O pacote não vai para a release pública, porque fora da Store ele não instala sem assinatura.
- **Localmente:**
  ```powershell
  ./installer/build.ps1 -Step Msix -IdentityName "<Name>" -Publisher "<Publisher>" -PublisherDisplayName "<PublisherDisplayName>"
  ```
  O pacote sai em `installer/Output/`. Na primeira vez, o script baixa as ferramentas `makeappx`/`makepri` do pacote oficial da Microsoft no NuGet (`Microsoft.Windows.SDK.BuildTools`) para `installer/.tools/`.

A versão do pacote vem do `<Version>` do `.csproj`, com um `.0` no fim (1.2.1 vira 1.2.1.0), como a Store exige.

### Testar o pacote no seu PC

O pacote só instala depois de assinado, mas dá para registrar a pasta gerada sem assinatura:

1. Ative o **Modo de desenvolvedor** em *Configurações > Sistema > Para desenvolvedores*.
2. Gere o pacote com `./installer/build.ps1 -Step Msix` (sem os valores da Store) e registre:
   ```powershell
   Add-AppxPackage -Register bin\msix-layout\AppxManifest.xml
   ```
3. Abra "Glucose Taskbar" pelo menu Iniciar. Para remover:
   ```powershell
   Get-AppxPackage GlucoseTaskbar.Local | Remove-AppxPackage
   ```

## Primeira submissão

1. **Pricing and availability:** gratuito; todos os mercados, ou só Brasil e EUA para começar.
2. **Properties:** categoria *Health & fitness*. Informe a URL da política de privacidade e do site (o repositório). Em suporte, use a página de issues.
3. **Age ratings:** responda o questionário IARC. O app não tem conteúdo gerado por usuários, compras, chat nem compartilhamento de localização; o resultado esperado é classificação livre.
4. **Packages:** envie o `.msix`. Família de dispositivos: *Windows 10/11 Desktop*.
5. **Store listings:** preencha pt-BR e en-US com os textos abaixo e as capturas de tela.
6. **Submission options:** o pacote usa a capacidade restrita `runFullTrust`, que pede uma justificativa. Sugestão:
   > Glucose Taskbar is a Windows Forms desktop app packaged as MSIX. It needs full trust to show a small always-on-top widget next to the taskbar and to read the user's own Nightscout server over HTTPS.
7. Envie para certificação. Costuma levar de alguns dias a uma semana.

## Atualizações

Gere uma versão nova (tag `v*`), baixe o artefato **msix** e crie uma nova submissão no Partner Center trocando só o pacote. A versão precisa ser maior que a anterior.

### Capturas de tela

Use as imagens de [images/store/](images/store/), nesta ordem. Têm 1366×768, o mínimo da Store para desktop, e só dados fictícios.

| pt-BR | en-US |
|---|---|
| `store-1-widget-pt.png` | `store-1-widget-en.png` |
| `store-2-latest-readings-pt.png` | `store-2-latest-readings-en.png` |
| `store-3-alert-pt.png` | `store-3-alert-en.png` |
| `store-4-notifications-pt.png` | `store-4-notifications-en.png` |
| `store-5-display-pt.png` | `store-5-display-en.png` |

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

**Novidades desta versão** (deixe em branco na primeira submissão)**:**
Novas configurações com tema escuro, janela de últimas leituras com gráfico, alertas de glicemia, dados atrasados, bateria e troca de sensor, e suporte melhor ao AndroidAPS.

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

**What's new in this version** (leave blank in the first submission)**:**
Redesigned dark settings, latest readings window with a chart, alerts for glucose, stale data, battery and sensor change, and better AndroidAPS support.

## Depois (opcional)

- **winget**: dá para enviar um manifesto do instalador do GitHub ao repositório `microsoft/winget-pkgs` (ferramenta `wingetcreate`), e a instalação vira `winget install GlucoseTaskbar`. O winget aceita instaladores sem assinatura.

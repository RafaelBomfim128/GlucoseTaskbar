# Microsoft Store

Guia do mantenedor para publicar o Glucose Taskbar na Microsoft Store como pacote **MSIX**. A própria Store assina o pacote, então não é preciso certificado de assinatura. Quem instala pela Store não vê o aviso do SmartScreen e recebe as atualizações automaticamente.

**Página do app:** https://apps.microsoft.com/detail/9PLXLMTH2788 (publicado em dezembro de 2026, a partir da versão 1.2.2).

O instalador do GitHub (Inno Setup) continua existindo. Os dois são gerados a partir do mesmo código.

## Diferenças da versão da Store

- **Inicialização com o Windows:** usa a tarefa de inicialização do pacote, e não a chave `Run` do registro. Vem ligada, como no instalador, e passa a valer depois que a pessoa abre o programa pela primeira vez. Se a pessoa desativar o app em *Configurações > Aplicativos > Inicialização*, o programa não consegue reativá-lo sozinho; ele avisa e oferece abrir essa tela.
- **Configurações:** na primeira abertura, o programa copia as configurações da versão instalada pelo instalador (mesmo mecanismo da atualização da 1.1.0). 
- **Uma versão de cada vez:** a versão da Store oferece desinstalar a do instalador (pede administrador; se a pessoa recusar, não pergunta de novo). O instalador faz o contrário: se achar a versão da Store, pergunta e a remove, copiando antes as configurações. Por isso o executável da Store se chama `GlucoseTaskbarStore.exe`: o desinstalador das versões já publicadas fecha todo `GlucoseTaskbar.exe`.
- **Atualização:** a partir da 1.2.4, o próprio programa instala a atualização da Store e reabre (veja [Atualizações](#atualizações)).
- **Build:** `-p:MsixBuild=true` compila com as APIs do Windows usadas pela tarefa de inicialização e pela atualização (constante `MSIX`). O build normal fica sem elas, para o instalador não carregar DLLs a mais.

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

Já foi feita; fica como referência do que está preenchido no Partner Center.

1. **Pacotes:** o `.msix`, só para *Windows 10/11 Desktop*. O aviso sobre `runFullTrust` é esperado.
2. **Preço e disponibilidade:** todos os mercados, preço base gratuito, sem avaliação.
3. **Propriedades:** categoria *Saúde e fitness*. Acessa informações pessoais: **sim** (glicemia), com a URL da política de privacidade. Site: o repositório. Suporte: a página de issues. Nas declarações, só "instalar em unidades alternativas" marcada; o backup no OneDrive fica desmarcado, porque as configurações guardam o token.
4. **Classificações etárias:** questionário IARC com todas as respostas "não". Resultado: livre.
5. **Listagens da Store:** pt-BR e en-US, com os textos, capturas e logotipos abaixo.
6. **Opções de envio:** publicar assim que passar na certificação, com a justificativa abaixo. As observações para certificação ficam em outra página, *Informações Adicionais de Teste*.

### Justificativa do `runFullTrust`

O campo aceita até 500 caracteres e corta o que passar disso.

```text
Classic Windows desktop app (Windows Forms, .NET 10) packaged as MSIX. Its entry point is Windows.FullTrustApplication, so it cannot run without runFullTrust. Used to: show a small always-on-top widget next to the taskbar with Win32 window APIs; store settings in the user's local profile; detect a copy from our own older installer and, only if the user agrees, run its uninstaller (Windows shows its admin prompt). The app runs with standard user rights and installs no drivers or services.
```

### Observações para certificação

```text
Glucose Taskbar is a viewer for people who already run their own Nightscout server (open source glucose monitoring, https://nightscout.github.io). There is no account or sign-in for the app itself.

On first launch the Settings window opens, because no Nightscout address is configured. Without a server, the widget shows no readings; this is expected.

What can be tested without a server: all Settings pages, the language selector, and Settings > Notifications > "Test alert", which shows a sample alert. Right-click the widget to open its menu; "Exit (close program)" closes the app.

If a GitHub installer version of the app is present, the app offers to uninstall it.

The app is read-only, is not a medical device, and connects only to the address entered by the user. It also asks the Microsoft Store for its own updates and installs them with the Windows.Services.Store API.
```

## Atualizações

1. Gere uma versão nova (tag `v*`) e baixe o artefato **msix** da execução do workflow "Release". A versão precisa ser maior que a anterior.
2. No Partner Center, na página do app, inicie uma atualização. A nova submissão já vem preenchida com os dados da anterior.
3. Em *Pacotes*, envie o novo `.msix`. O pacote anterior fica redundante e pode ser removido.
4. Em *Listagens da Store*, atualize as "Novidades desta versão" em pt-BR e en-US.
5. Envie para certificação. Segundo a Microsoft, leva até três dias úteis.

### Como a atualização chega às pessoas

A Store baixa a atualização sozinha, mas não a instala com o programa aberto (erro `0x80073D02` no log *AppXDeploymentServer*). Como o widget abre com o Windows e fica sempre aberto, reiniciar o PC também não resolve.

- **A partir da 1.2.4:** o programa procura atualizações 5 minutos depois de abrir e a cada 6 horas (a Store aceita até 10 consultas por dia). Ele baixa, espera não haver tela cheia, janela do programa nem alerta aberto, e instala. O Windows fecha o programa e o reabre na versão nova. Há no máximo uma tentativa de instalação por dia, para uma falha não ficar fechando o widget. Nada disso acontece se a pessoa desligou as atualizações automáticas na Store ou usa uma rede limitada.
- **Até a 1.2.3:** a pessoa precisa fechar o programa e procurar atualizações na Store.

O código está em `StoreUpdater.cs` e só roda no pacote assinado pela Store. Por isso, a atualização completa só pode ser testada com duas versões publicadas.

Quem instalou pelo GitHub precisa baixar o novo instalador; o programa não avisa sobre versões novas.

## Imagens e dados da listagem

### Capturas de tela

Use as imagens de [images/store/](images/store/), nesta ordem. Têm 1366×768, o mínimo da Store para desktop, e só dados fictícios.

| pt-BR | en-US |
|---|---|
| `store-1-widget-pt.png` | `store-1-widget-en.png` |
| `store-2-latest-readings-pt.png` | `store-2-latest-readings-en.png` |
| `store-3-alert-pt.png` | `store-3-alert-en.png` |
| `store-4-notifications-pt.png` | `store-4-notifications-en.png` |
| `store-5-display-pt.png` | `store-5-display-en.png` |

### Logotipos

Os mesmos nos dois idiomas, também em [images/store/](images/store/):

| Quadro no Partner Center | Arquivo |
|---|---|
| Arte de pôster 9:16 | `store-poster-1440x2160.png` |
| Arte de caixa 1:1 | `store-box-2160x2160.png` |
| Ícone do bloco 1:1 (300 × 300) | `store-logo-300.png` |

### Informações adicionais

Iguais nos dois idiomas. Copyright: `© 2027 Rafael Assis`. Desenvolvido por: `Rafael Assis`. Termos adicionais de licença:

```text
Glucose Taskbar is free software licensed under the GNU General Public License v3.0 or later (GPL-3.0-or-later). License: https://github.com/RafaelBomfim128/GlucoseTaskbar/blob/main/LICENSE
Source code: https://github.com/RafaelBomfim128/GlucoseTaskbar
```

## Textos da listagem: português (Brasil)

**Nome:** Glucose Taskbar

**Descrição curta:**
Sua glicemia do Nightscout sempre visível ao lado da barra de tarefas do Windows.

**Descrição:**

O Glucose Taskbar mostra a sua glicemia em tempo real num pequeno widget ao lado da barra de tarefas, com seta de tendência, variação, tempo desde a última leitura, IOB, COB e bateria do celular ou do transmissor. Os dados vêm do seu próprio Nightscout, alimentado por xDrip+, AndroidAPS e outros apps compatíveis.

É necessário ter um Nightscout configurado para usar o programa.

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

**Palavras-chave:** glicemia, diabetes, Nightscout, xDrip, AndroidAPS, CGM, GlucoseTaskbar

**Novidades desta versão** (em branco na primeira submissão; atualize a cada versão)**:**
O programa agora instala sozinho as próximas atualizações: ele fecha e reabre em alguns segundos, e espera se houver um jogo ou vídeo em tela cheia.

## Store listing text: English (United States)

**Name:** Glucose Taskbar

**Short description:**
Your Nightscout glucose, always visible next to the Windows taskbar.

**Description:**

Glucose Taskbar shows your glucose in real time in a small widget next to the taskbar, with the trend arrow, delta, time since the last reading, IOB, COB and phone or transmitter battery. Data comes from your own Nightscout, fed by xDrip+, AndroidAPS and other compatible apps.

You need a working Nightscout site to use this app.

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

**Keywords:** glucose, diabetes, Nightscout, xDrip, AndroidAPS, CGM, GlucoseTaskbar

**What's new in this version** (blank in the first submission; update it for each version)**:**
The app now installs future updates by itself: it closes and reopens within seconds, and waits while a full-screen game or video is open.

## Depois (opcional)

- **winget**: dá para enviar um manifesto do instalador do GitHub ao repositório `microsoft/winget-pkgs` (ferramenta `wingetcreate`), e a instalação vira `winget install GlucoseTaskbar`. O winget aceita instaladores sem assinatura.

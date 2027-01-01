# Glucose Taskbar

Widget WinForms (`net10.0-windows`, C#) que mostra a glicemia do Nightscout ao lado da barra de tarefas do Windows. Licença GPL-3.0. O repositório é **público**.

## Regras

- **Nightscout é só leitura.** O programa e qualquer teste fazem apenas `GET`. Nunca envie `POST`, `PUT` ou `DELETE`: um Nightscout pode estar ligado a uma bomba de insulina.
- **Nenhum dado real no repositório.** URLs, tokens, leituras e nomes de aparelhos nunca entram em código, testes, imagens ou documentação. Use dados fictícios; fixtures são anonimizadas.
- **Textos sempre nos dois idiomas:** `Resources.pt-BR.resx` e `Resources.en-US.resx`. O mesmo vale para `README.md` e `README.us.md`.
- **Comentários no código:** só quando necessários, e em inglês.
- **Sem novas dependências de interface.** O tema e os controles ficam em `UI/`.
- **Alertas começam desligados**; a pessoa ativa os que quiser.
- O widget **não pode tirar o foco** de outros programas (jogos, principalmente).
- A bateria padrão é a do celular; poucas pessoas usam transmissor.

## Mapa do código

| Arquivo | Papel |
|---|---|
| `GlucoseTaskbar.cs` | Widget, menu e tooltips |
| `NightscoutClient.cs`, `NightscoutParser.cs`, `NightscoutData.cs` | Consulta, leitura do JSON e estado usado pela tela |
| `SettingsForm.cs` | Configurações |
| `LatestReadsForm.cs` | Janela "Últimas leituras" |
| `AlertManager.cs`, `AlertForm.cs` | Regras dos alertas e o cartão exibido |
| `TopmostKeeper.cs` | "Forçar sempre na frente" |
| `FullScreenApp.cs` | Detecta jogo ou app em tela cheia; nele os cliques atravessam o widget |
| `StartupManager.cs` | Abrir com o Windows: chave `Run` no instalador, `StartupTask` na Store |
| `ClassicInstall.cs` | Versão da Store oferece remover a do instalador |
| `StoreUpdater.cs` | Versão da Store instala a própria atualização e reabre |
| `SettingsMigration.cs` | Copia as configurações de outra instalação |
| `installer/` | Inno Setup, MSIX e `build.ps1` |

## Compilar e testar

```powershell
dotnet test tests/GlucoseTaskbar.Tests -c Release
```

- Se o programa estiver aberto a partir de `bin/`, os arquivos ficam travados. Compile com `-p:OutDir=<outra pasta>\`.
- `./installer/build.ps1` gera o instalador; `./installer/build.ps1 -Step Msix` gera o pacote da Store.
- `-p:MsixBuild=true` liga a constante `MSIX`, que só existe no build da Store. O CI compila as duas variantes.

## Versão e distribuição

- A versão fica só em `<Version>` no `GlucoseTaskbar.csproj`. A tag `v*` com o mesmo número dispara o workflow "Release".
- GitHub (instalador, sem assinatura): [docs/release-and-signing.md](docs/release-and-signing.md).
- Microsoft Store (MSIX, assinado pela Store): [docs/microsoft-store.md](docs/microsoft-store.md).
- O executável da Store se chama `GlucoseTaskbarStore.exe` de propósito: os desinstaladores já publicados fecham todo `GlucoseTaskbar.exe`.

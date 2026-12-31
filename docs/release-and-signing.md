# Release e assinatura de código

Guia do mantenedor: como gerar uma versão, assinar com a SignPath Foundation e publicar.

> **Situação (dezembro de 2026):** a SignPath Foundation recusou o projeto por falta de visibilidade pública (estrelas, referências independentes). Por isso o instalador sai **sem assinatura**, e a opção sem o aviso do SmartScreen é a [Microsoft Store](microsoft-store.md). As partes sobre a SignPath ficam aqui para um novo pedido no futuro.

## Como funciona

- A versão fica em um lugar só: `<Version>` no [GlucoseTaskbar.csproj](../GlucoseTaskbar.csproj). A tela "Sobre", o instalador e a tag da release usam esse valor.
- O programa é publicado **self-contained** (já inclui o .NET 10), então quem instala não precisa baixar o .NET. O instalador fica com cerca de 36 MB.
- [installer/build.ps1](../installer/build.ps1) faz o publish e compila o instalador (Inno Setup 6). É usado tanto localmente quanto no GitHub Actions.
- [.github/workflows/release.yml](../.github/workflows/release.yml) roda quando uma tag `v*` é enviada. Ele testa, publica, assina (se a SignPath estiver configurada), gera o instalador e cria uma **release em rascunho** com o instalador anexado.
- [.github/workflows/ci.yml](../.github/workflows/ci.yml) compila e roda os testes em todo push e pull request.

## Gerar uma versão

1. Altere `<Version>` no `GlucoseTaskbar.csproj` (por exemplo, `1.2.0`) e faça o commit.
2. Crie e envie a tag com o mesmo número:
   ```powershell
   git tag v1.2.0
   git push origin v1.2.0
   ```
3. Acompanhe o workflow "Release" na aba Actions. Se a tag não bater com o `<Version>`, ele para com erro.
4. Com a SignPath ativa: aprove as **duas** solicitações de assinatura no site da SignPath (arquivos do programa e instalador). O workflow espera até 1 hora por cada aprovação.
5. Confira a release em rascunho na aba Releases, ajuste as notas e publique.

Sem a SignPath configurada, o mesmo processo funciona e gera o instalador sem assinatura.

## Gerar localmente

Requer o SDK do .NET 10 (ou mais novo) e o Inno Setup 6.

```powershell
./installer/build.ps1
```

O instalador sai em `installer/Output/`. Opções: `-Step Publish`, `-Step Installer`, `-Version 1.2.0`, `-OutputDir <pasta>`, `-Iscc <caminho do ISCC.exe>`.

## Configurar a SignPath Foundation (uma vez)

A SignPath Foundation assina projetos open source de graça. O certificado é emitido para "SignPath Foundation", que aparece como editor no Windows. Com a assinatura, o SmartScreen passa a acumular reputação pelo certificado, e não mais por arquivo, então não é preciso enviar cada versão para a Microsoft.

### Pré-requisitos do projeto (já atendidos ou feitos neste repositório)

- Licença aprovada pela OSI (GPL-3.0) e nenhum código proprietário.
- Versão já publicada no formato que será assinado (o instalador).
- Seção **"Code signing policy"** na página inicial do projeto (README), com a frase exigida, as funções da equipe e a declaração de privacidade. Foi retirada dos READMEs após a recusa; recupere-a do commit `4327583` antes de pedir de novo.
- Builds feitos a partir do código-fonte, em runners hospedados pelo GitHub, com aprovação manual de cada release.
- O instalador permite desinstalar o programa.

### O que você precisa fazer

1. Ative a **autenticação em dois fatores** no GitHub (e depois na SignPath). É obrigatório para todos da equipe.
2. Solicite a entrada em https://signpath.org/apply com o link do repositório.
3. Depois da aprovação, no painel da SignPath:
   - Anote o **Organization ID** e o **slug do projeto**.
   - Confirme o slug da **signing policy** de release (ex.: `release-signing`).
   - Conecte o projeto ao repositório do GitHub como *trusted build system*, se for pedido.
   - Crie duas **artifact configurations**, com os slugs `app` e `installer`, usando os modelos abaixo.
   - Crie um usuário de CI (ou use o seu) com permissão de *submitter* e gere um **API token**.
4. No GitHub, em *Settings > Secrets and variables > Actions*:
   - Secret `SIGNPATH_API_TOKEN`: o token da SignPath.
   - Variables `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG` e `SIGNPATH_SIGNING_POLICY_SLUG`.

A partir daí, a próxima tag já sai assinada.

### Artifact configuration `app`

O workflow envia só os binários do projeto (os arquivos do .NET já vêm assinados pela Microsoft):
`GlucoseTaskbar.exe`, `GlucoseTaskbar.dll` e `pt-BR/` e `en-US/GlucoseTaskbar.resources.dll`.

Confira a sintaxe no editor de configuração da SignPath antes de salvar:

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file-set>
      <include path="GlucoseTaskbar.exe" />
      <include path="GlucoseTaskbar.dll" />
      <include path="*/GlucoseTaskbar.resources.dll" min-matches="1" max-matches="unbounded" />
      <for-each>
        <authenticode-sign />
      </for-each>
    </pe-file-set>
  </zip-file>
</artifact-configuration>
```

### Artifact configuration `installer`

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file-set>
      <include path="GlucoseTaskbarInstaller-*.exe" />
      <for-each>
        <authenticode-sign />
      </for-each>
    </pe-file-set>
  </zip-file>
</artifact-configuration>
```

A SignPath Foundation pode exigir que os metadados (nome e versão do produto) sejam iguais em todos os arquivos. O projeto já gera `ProductName = Glucose Taskbar` e `ProductVersion` igual ao `<Version>`, sem o hash do commit.

### Limitação conhecida

O desinstalador (`unins000.exe`) é gerado pelo Inno Setup durante a instalação e não passa pela SignPath. Ele aparece como "editor desconhecido" só ao desinstalar. Os arquivos do programa e o instalador ficam assinados.

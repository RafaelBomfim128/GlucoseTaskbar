# Glucose Taskbar ![Ícone do programa](docs/images/GlucoseTaskbarEmoji.png)

For an English version of this README, click on the following icon: [![it](https://img.shields.io/badge/lang-us-red.svg)](https://github.com/RafaelBomfim128/GlucoseTaskbar/blob/main/README.us.md)

![Captura de tela da Interface Principal](docs/images/interface-principal.png)

## O que é Glucose Taskbar?

**Glucose Taskbar** é um programa criado por Rafael Assis que tem o objetivo de fornecer um espelho da glicemia no Windows, próximo à barra de tarefas ou em cima dela, através da API do Nightscout. É um programa que teve como inspiração o [Floating Glucose](https://github.com/dabear/FloatingGlucose), mas como o Floating Glucose deixou de oferecer suporte (foi arquivado) e eu necessitava de funcionalidades adicionais mais específicas para meu uso (inclusive tradução para o meu idioma, português), resolvi criar o meu próprio e disponibilizar o código, o que me permitiu treinar habilidades de programação.

Atualmente, possui tradução para dois idiomas em todas as escritas: português (PT-BR) e inglês (EN-US).

O que ele oferece:
- [Interface principal](#interface-principal) com a glicemia atual, seta de tendência, delta, tempo da última leitura, insulina e carboidratos ativos (IOB/COB) e bateria do celular e/ou do transmissor.
- Janela de [últimas leituras](#últimas-leituras), com gráfico e lista.
- [Notificações](#notificações) de glicemia alta e baixa, dados atrasados, bateria fraca e troca de sensor.
- [Configurações](#configurações) com tema escuro e um ícone "i" em cada campo explicando para que ele serve.

Aceita tokens de autenticação do Nightscout. Já foi testado com:
- **Freestyle Libre 1 + MiaoMiao 2 + xDrip**;
- **xDrip com dois celulares** (um principal e um seguidor enviando ao mesmo Nightscout);
- **AndroidAPS com bomba de insulina** (IOB, COB, bateria e idade do sensor).

Outras combinações (Bubble, AiDEX, Dexcom, Loop etc.) devem funcionar se enviarem os dados ao Nightscout, mas não foram testadas. Veja [contribuições](#contribuições) se quiser ajudar.

> **Aviso:** o Glucose Taskbar não é um dispositivo médico e não substitui o seu medidor, sensor ou as orientações da sua equipe de saúde. Não tome decisões de tratamento com base apenas nele.

## Instalação

### Microsoft Store (recomendado)

<a href="https://apps.microsoft.com/detail/9PLXLMTH2788?hl=pt-br&gl=BR"><img src="https://get.microsoft.com/images/pt-br%20dark.svg" width="200" alt="Baixar na Microsoft Store"/></a>

Instala sem o aviso do SmartScreen e recebe as atualizações automaticamente. Depois de instalar, abra o programa uma vez pelo menu Iniciar.

Para se atualizar, o programa fecha e reabre sozinho. Ele espera se houver um jogo ou vídeo em tela cheia, uma janela do programa aberta ou um alerta na tela. Até a versão 1.2.3, a atualização não é instalada com o programa aberto: feche-o pelo menu do botão direito e, na Microsoft Store, abra *Downloads* e procure atualizações.

Se você já usa a versão do instalador, a versão da Store oferece desinstalá-la na primeira abertura, para não ficarem os dois abertos.

### Instalador do GitHub

Baixe o instalador da última versão em [Releases](https://github.com/RafaelBomfim128/GlucoseTaskbar/releases) e execute o arquivo .exe. O instalador já inclui o .NET, então não é preciso instalar mais nada.

#### Aviso do Windows SmartScreen

O instalador do GitHub ainda não tem assinatura digital, então o Windows pode exibir um aviso ao executá-lo. A versão da Microsoft Store não mostra esse aviso.

**Apenas se o aviso aparecer**, faça os seguintes passos:

1. Clique em **"Mais Informações"** no aviso.
2. Clique em **"Executar assim mesmo"**.

O código-fonte está disponível publicamente no GitHub, e os instaladores são gerados a partir dele pelo GitHub Actions.

## Como usar

A usabilidade do Glucose Taskbar é bem simples, basta inserir a **URL do seu Nightscout**, um token **com permissão de leitura** (se necessário, criado lá na parte "Ferramentas de administração" do Nightscout) e salvar. Opcionalmente, há configurações extras que podem ser feitas, como: faixa alvo, transparência, tamanho do programa, notificações etc.

Ao clicar com o botão **direito do mouse** em cima do programa, mais opções serão mostradas, como **Últimas leituras**, **Configurações**, mover para uma posição da tela e sair do programa. Um **duplo clique** no programa abre as últimas leituras, e essa janela também tem um botão **Configurações**.

### Como obter um token no Nightscout?

Se o seu Nightscout estiver seguro contra bisbilhoteiros, ele provavelmente não permitirá acessar os valores da glicemia sem um token. Para obter um token com permissão de leitura, siga os passos abaixo:

Clicar em **"Ferramentas Admin"**.
![Captura de tela da obter-token-1](docs/images/obter-token-1.png)

Clicar em **"Adicionar novo Assunto"**.
![Captura de tela da obter-token-2](docs/images/obter-token-2.png)

Em "Nome", digitar qualquer nome que represente este token. Em "Funções", digitar o valor **"readable"** (sem aspas) e clicar em **"Guardar"**.
![Captura de tela da obter-token-3](docs/images/obter-token-3.png)

Copiar o valor gerado no campo **"Token de Acesso"**. Este será seu token para que possa inserir no aplicativo. Por favor, **NÃO COMPARTILHE COM TERCEIROS**.
![Captura de tela da obter-token-4](docs/images/obter-token-4.png)

## Interface principal

A interface é composta de: valor da glicemia, seta de tendência, delta, horário da última atualização, insulina e carboidratos ativos (opcionais) e bateria do celular e/ou do transmissor (personalizável nas configurações). A cor da glicemia segue a faixa alvo: verde dentro do alvo e amarelo fora dele.

Por padrão, fica sobreposto à maioria dos programas. Há ainda uma opção nas configurações que permite a entrada na barra de tarefas e força o programa a permanecer sempre na frente da tela, o que faz com que a maioria dos jogos continue exibindo a glicemia, mesmo em tela cheia.

Enquanto você usa um jogo, vídeo ou outro programa em **tela cheia** no mesmo monitor, o programa não responde ao mouse: os cliques passam por ele e chegam ao jogo. Para mover o programa ou abrir o menu, saia da tela cheia ou mude para outra janela (Alt+Tab).

## Últimas leituras

Abre pelo menu do botão direito ou com um duplo clique no programa. Mostra um gráfico das últimas 3, 6, 12 ou 24 horas, com a faixa alvo destacada, e a lista das leituras com horário, valor, seta e delta. Passe o mouse sobre o gráfico para ver cada leitura. O botão **Configurações** abre as configurações do programa. Embaixo, um resumo com o tempo no alvo, abaixo e acima, a média, a mínima e a máxima do período.

![Captura de tela das Últimas leituras](docs/images/latest-readings-pt.png)

*(Imagens com dados fictícios.)*

## Notificações

Os alertas aparecem num cartão ao lado do programa, **sem tirar o foco** do que você está fazendo (inclusive jogos e vídeos), e podem ser adiados ou dispensados. Todos vêm **desligados**: ative nas configurações os que quiser.

- **Baixa urgente**, **baixa** e **alta**, com o limite de cada uma. A baixa urgente só pode ser adiada por até 15 minutos.
- **Sem novas leituras** há um certo tempo.
- **Bateria do celular** e **bateria do transmissor** abaixo de um percentual.
- **Troca de sensor**: avisa antes do fim do sensor (por padrão, 24 h e 2 h antes). O início do sensor vem do Nightscout; se ele não tiver esse registro, ou se a data estiver errada, informe o início manualmente.
- **Som** opcional nos alertas e um botão para ver como um alerta aparece.

![Captura de tela de um alerta](docs/images/alert-pt.png)

## Configurações

As configurações são divididas em páginas: **Conexão**, **Exibição**, **Notificações**, **Avançado**, **Logs** e **Sobre**. Cada campo tem um ícone **"i"**: passe o mouse para ver um resumo ou clique para ver a explicação completa. O idioma pode ser trocado no canto inferior do menu lateral.

![Captura de tela das Configurações](docs/images/settings-display-pt.png)

### Conexão
<table>
  <tr>
    <th>Campo</th>
    <th>Explicação</th>
  </tr>
  <tr>
    <td>URL do Nightscout</td>
    <td>URL (site) utilizada para acessar o Nightscout.</td>
  </tr>
  <tr>
    <td>Token ou API Secret</td>
    <td>Token com permissão de leitura, utilizado para autenticação em Nightscouts protegidos. Deixe em branco se o seu Nightscout for aberto para leitura.</td>
  </tr>
</table>
<br>

### Exibição
<table>
  <tr>
    <th>Campo</th>
    <th>Explicação</th>
  </tr>
  <tr>
    <td>Faixa alvo</td>
    <td>Valor mínimo e máximo da glicemia alvo. Define a cor da glicemia (verde dentro do alvo e amarelo fora dele) e a faixa destacada no gráfico.</td>
  </tr>
  <tr>
    <td>Mostrar insulina e carboidratos ativos (IOB/COB)</td>
    <td>Exibe a insulina e os carboidratos ativos calculados pelo Nightscout (AndroidAPS, Loop ou tratamentos do Careportal). Valores antigos aparecem riscados.</td>
  </tr>
  <tr>
    <td>Bateria exibida</td>
    <td>Transmissor, Celular (padrão), Ambos ou Nenhum. "Transmissor" é para quem usa um transmissor externo, como MiaoMiao ou Bubble.</td>
  </tr>
  <tr>
    <td>Celular exibido</td>
    <td>Quando mais de um celular envia dados ao mesmo Nightscout (por exemplo, um principal e um seguidor), escolha qual bateria mostrar. "Automático" identifica o celular principal.</td>
  </tr>
  <tr>
    <td>Opacidade</td>
    <td>Transparência do programa, permitindo ver o que há atrás dele.</td>
  </tr>
  <tr>
    <td>Tamanho do programa</td>
    <td>Escala da interface principal, podendo ser aumentada ou diminuída.</td>
  </tr>
</table>
<br>

### Notificações

Veja a seção [Notificações](#notificações).

![Captura de tela das configurações de notificações](docs/images/settings-notifications-pt.png)

### Avançado
<table>
  <tr>
    <th>Campo</th>
    <th>Explicação</th>
  </tr>
  <tr>
    <td>Intervalo de atualização</td>
    <td>Intervalo de tempo (em segundos) entre as buscas de dados no Nightscout. Observação: isso NÃO indica que sua glicemia será lida nesse intervalo pelo sensor (essa responsabilidade é do sensor e do transmissor).</td>
  </tr>
  <tr>
    <td>Acelerar a busca quando a glicemia muda rápido</td>
    <td>Busca os dados a cada 10 segundos enquanto a glicemia sobe ou cai rapidamente, em vez do intervalo de atualização.</td>
  </tr>
  <tr>
    <td>Forçar sempre na frente, inclusive sobre a barra de tarefas</td>
    <td>Mantém o programa na frente da maioria dos demais, incluindo a barra de tarefas e jogos em tela cheia sem borda. O programa volta para a frente assim que outra janela é ativada, sem roubar o foco.</td>
  </tr>
  <tr>
    <td>Abrir ao iniciar o Windows</td>
    <td>Inicia o programa junto com o Windows.</td>
  </tr>
</table>
<br>

### Logs

Permite observar os logs que o programa emite e salvar para anexar em uma Issue (ver [problemas](#problemas)).

### Sobre

Versão do programa, licença e link para a documentação.

## Próximos passos

- Assinatura digital do instalador do GitHub, para acabar com o aviso do SmartScreen.
- Suporte testado a mais sensores e transmissores, com a ajuda de quem usa (ver [contribuições](#contribuições)).

## Contribuições

Há 2 formas principais de contribuir:
- Desenvolvedores podem solicitar Pull Requests de melhorias e, se eu considerar adequado, posso incluir no repositório.
- Se você não for um desenvolvedor, não se preocupe, sua contribuição será muito bem vinda também! Se você utiliza uma combinação de sensor, transmissor e aplicativo diferente das [já testadas](#o-que-é-glucose-taskbar), pode me ajudar fornecendo dados para que eu possa adequar o meu programa para essas plataformas. Em resumo, vou precisar do link do Nightscout e um token com permissão de leitura apenas, token este que pode (e deve) ser removido nas configurações do Nightscout assim que os testes forem concluídos.

## Problemas

Em caso de falhas técnicas, abrir uma Issue descrevendo o problema, exportar o conteúdo dos logs no botão "Salvar logs" e anexar na Issue aberta. Não esquecer também de inserir prints (screenshots) e o máximo de informações que conseguir. Se você precisar incluir informações confidenciais (como tokens ou a URL do seu Nightscout), por favor, **NÃO as insira aqui**. Em vez disso, entre em contato diretamente em rafael.developer150@gmail.com.

## Privacidade e Segurança de Dados

Este programa foi desenvolvido com a privacidade dos usuários como prioridade. Ele se conecta somente ao Nightscout informado nas configurações e apenas para leitura. Nenhuma informação pessoal, dados de uso ou configurações são enviados ou compartilhados com servidores do projeto, serviços de terceiros ou outros dispositivos. Todos os dados do usuário são mantidos localmente, exclusivamente no ambiente onde o programa é executado.

Veja a [política de privacidade](docs/privacy.md) completa.

## Assinatura digital

A versão da Microsoft Store é assinada pela Microsoft. O instalador do GitHub não é assinado.

Mantenedores: veja [docs/release-and-signing.md](docs/release-and-signing.md) para gerar uma versão e [docs/microsoft-store.md](docs/microsoft-store.md) para publicar na Store.

## Licença

Distribuído sob a licença [GPL-3.0](./LICENSE), garantindo que este projeto permanecerá gratuito e de código aberto.

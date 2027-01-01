# Política de privacidade / Privacy policy

*Última atualização / Last updated: 2027-01-01*

## Português

O Glucose Taskbar não coleta, vende nem compartilha dados pessoais.

- **Conexões:** o programa se conecta somente ao endereço do Nightscout que você informa nas configurações, para ler glicemia, tendência, IOB, COB, bateria e idade do sensor. Ele só faz consultas (leitura); nunca envia dados ao seu Nightscout. Não há servidores do projeto, telemetria, anúncios nem análise de uso.
- **Atualizações:** a versão da Microsoft Store pede ao Windows que procure e instale atualizações do próprio programa na Store. Nenhum dado do Nightscout ou das configurações é enviado nessa consulta.
- **Dados guardados no computador:** as configurações, incluindo o endereço e o token do Nightscout, ficam no arquivo de configuração do usuário do Windows (`user.config`, dentro de `%LOCALAPPDATA%`). Nada disso sai do seu computador, exceto o token, que é enviado (como hash SHA-1) apenas ao seu próprio Nightscout para autenticação.
- **Logs:** os registros de funcionamento ficam só na memória enquanto o programa está aberto. Eles só são gravados em disco se você usar a opção de salvar os logs.
- **Desinstalação:** o desinstalador remove o programa. As configurações ficam em `%LOCALAPPDATA%\GlucoseTaskbar` e podem ser apagadas manualmente.

Dúvidas: abra uma issue em https://github.com/RafaelBomfim128/GlucoseTaskbar/issues ou escreva para rafael.developer150@gmail.com.

## English

Glucose Taskbar does not collect, sell or share personal data.

- **Connections:** the app only connects to the Nightscout address you enter in the settings, to read glucose, trend, IOB, COB, battery and sensor age. It only reads; it never sends data to your Nightscout. There are no project servers, telemetry, ads or usage analytics.
- **Updates:** the Microsoft Store version asks Windows to check the Store for updates to the app itself and install them. No Nightscout data or settings are sent in that request.
- **Data stored on your computer:** settings, including the Nightscout address and token, are stored in the Windows user configuration file (`user.config`, under `%LOCALAPPDATA%`). None of it leaves your computer, except the token, which is sent (as a SHA-1 hash) only to your own Nightscout for authentication.
- **Logs:** activity logs are kept in memory only while the app is running. They are written to disk only if you use the option to save them.
- **Uninstalling:** the uninstaller removes the app. Settings stay in `%LOCALAPPDATA%\GlucoseTaskbar` and can be deleted by hand.

Questions: open an issue at https://github.com/RafaelBomfim128/GlucoseTaskbar/issues or write to rafael.developer150@gmail.com.

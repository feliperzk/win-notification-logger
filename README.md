# WinNotificationLogger

Aplicativo Windows em C#/.NET 8 + WPF para exibir as ultimas 15 notificações Toast do sistema em uma janela simples.

As notificações ficam apenas em memória. O app não grava conteúdo de notificações em arquivo, banco de dados ou logs.

## Importante

A leitura de notificações de outros aplicativos usa a API `UserNotificationListener`. Essa API não funciona em um `.exe` solto.

Para funcionar, o aplicativo precisa ser instalado como MSIX/AppX com:

- identidade de pacote;
- `Package.appxmanifest`;
- capability `userNotificationListener`;
- pacote assinado.

Por isso, para uso real, abra o app instalado pelo Menu Iniciar. Não execute o `.exe` diretamente de `bin\Release`.

## Como instalar

Use o instalador gerado em:

```text
artifacts\installer\WinNotificationLogger-Setup.zip
```

Passos:

1. Extraia o ZIP.
2. Execute `Install.cmd`.
3. Aceite o prompt de administrador do Windows.
4. Abra o app pelo Menu Iniciar como **Win Notification Logger**.

O instalador registra o certificado local, instala o pacote MSIX e cria a entrada do app no Menu Iniciar.

## Como usar

1. Abra **Win Notification Logger** pelo Menu Iniciar.
2. Na primeira execução, clique em **Permitir e atualizar** se o prompt de permissão não aparecer automaticamente.
3. Quando o Windows perguntar, permita que o app leia notificacoes.
4. Deixe o app aberto enquanto quiser acompanhar as notificacoes.

A janela mostra:

- título da notificação;
- aplicativo de origem;
- horário;
- conteúdo textual;
- notificações capturadas localmente pelo app.

Depois que uma notificação entra no app, ela permanece no histórico local mesmo se desaparecer da Central de Notificações do Windows ou se o app for fechado. O arquivo fica em `%LOCALAPPDATA%\WinNotificationLogger\notifications.json`.

Use a opcao **Sempre visivel** para manter a janela acima das outras.

## Se não aparecerem notificações

Verifique:

- O app foi aberto pelo Menu Iniciar, nao pelo `.exe` em `bin\Release`.
- A permissão foi concedida no prompt do Windows.
- As notificações do Windows estão habilitadas em **Configurações > Sistema > Notificações**.
- Existem notificações ativas ou novas notificações chegando depois que o app abriu.

Se aparecer a mensagem “sem identidade de pacote”, o app foi executado como `.exe` solto. Instale pelo MSIX/instalador e abra pelo Menu Iniciar.

## Gerar instalador de release

Requisitos de desenvolvimento:

- Windows 10/11;
- .NET SDK 8;
- Windows SDK com `makeappx.exe` e `signtool.exe`.

Gere o instalador com:

```powershell
.\scripts\build-installer.ps1
```

Saída:

```text
artifacts\installer\WinNotificationLogger-Setup\
artifacts\installer\WinNotificationLogger-Setup.zip
```

Distribua o ZIP. O usuário final deve executar `Install.cmd`.

Veja também [docs/RELEASING.md](docs/RELEASING.md).

## Instalar MSIX local diretamente

Para desenvolvimento, também é possível gerar e instalar apenas o MSIX:

```powershell
.\scripts\package-msix.ps1 -Install
```

Na primeira instalação, rode em PowerShell como Administrador para confiar o certificado local.

## Segurança e privacidade

Notificações podem conter dados sensíveis. Este app mantém os dados apenas em memória e limita a lista a 15 itens.

Leia [SECURITY.md](SECURITY.md) antes de distribuir versões públicas.

## Autor

Desenvolvido por [Felipe Araujo](https://github.com/feliperzk/).

## Estrutura

- `MainWindow.xaml` e `MainWindow.xaml.cs`: interface e fluxo principal.
- `Services/NotificationListenerService.cs`: acesso ao `UserNotificationListener`.
- `Packaging/Package.appxmanifest`: manifesto MSIX com `userNotificationListener`.
- `scripts/package-msix.ps1`: gera e assina o MSIX.
- `scripts/build-installer.ps1`: gera a pasta/ZIP do instalador.
- `installer/`: arquivos usados no instalador distribuível.

## Licença

MIT. Veja [LICENSE](LICENSE).

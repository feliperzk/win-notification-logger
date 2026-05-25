# Empacotamento MSIX

O listener de notificações do Windows exige um pacote MSIX/AppX com identidade e a capability `userNotificationListener`.

## Caminho automático

Execute na raiz do repositorio:

```powershell
.\scripts\package-msix.ps1 -Install
```

Execute esse comando em um PowerShell aberto como Administrador na primeira instalação. O script publica o app, monta o MSIX, cria um certificado local, confia no certificado no repositório da máquina, assina o pacote e instala.

Depois abra o app pelo Menu Iniciar como **Win Notification Logger**.

## Caminho pelo Visual Studio

Use o arquivo `Package.appxmanifest` desta pasta como base em um projeto do tipo **Windows Application Packaging Project** no Visual Studio.

Passos:

1. Instale no Visual Studio a carga de trabalho **Universal Windows Platform development**.
2. Adicione um projeto **Windows Application Packaging Project** a solucao.
3. Referencie o projeto WPF `WinNotificationLogger`.
4. Substitua o manifesto gerado pelo conteúdo de `Packaging/Package.appxmanifest`.
5. Adicione os assets de logo esperados pelo manifesto em `Assets\StoreLogo.png`, `Assets\Square150x150Logo.png` e `Assets\Square44x44Logo.png`.
6. Gere e instale o pacote MSIX.

Depois de instalado como pacote, o botão **Permitir e atualizar** deve abrir o prompt de permissão do Windows.

# MySpace.exe

<p align="center">
  <strong>A playful, offline-first personal organizer for Windows.</strong><br>
  <strong>Um organizador pessoal divertido, personalizável e offline para Windows.</strong>
</p>

<p align="center">
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-7aa2f7?style=for-the-badge&logo=windows11&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-8b5cf6?style=for-the-badge&logo=dotnet&logoColor=white">
  <img alt="Offline first" src="https://img.shields.io/badge/offline--first-SQLite-ff8fbd?style=for-the-badge&logo=sqlite&logoColor=white">
</p>

<p align="center">
  <a href="#português">Português</a> · <a href="#english">English</a>
</p>

---

<a id="português"></a>

## 🇧🇷 Português

O **MySpace.exe** é um planner desktop inspirado na internet dos anos 2000: colorido, pessoal e feito para transformar tarefas comuns em um espaço que realmente parece seu.

Ele reúne calendário, tarefas do dia, recorrências, lembretes do Windows e temas personalizados em um único aplicativo. Tudo funciona localmente — não é necessário criar conta, manter um servidor ou instalar o RabbitMQ para usar a versão disponível para download.

### ⬇️ Baixar para Windows

### [Baixar MySpace v1.0.0 — Windows x64](downloads/MySpace-v1.0.0-win-x64.zip?raw=1)

O pacote tem aproximadamente **86 MB**, já inclui o runtime necessário e foi preparado para **Windows 10 versão 2004 ou mais recente e Windows 11, 64 bits**.

> [!IMPORTANT]
> Extraia o ZIP inteiro antes de abrir o aplicativo. O arquivo `myspace.screen.exe` depende das DLLs e da pasta `Assets` que estão ao lado dele.

#### Primeira execução

1. Baixe `MySpace-v1.0.0-win-x64.zip`.
2. Clique com o botão direito no ZIP e selecione **Extrair tudo**.
3. Abra a pasta `MySpace-win-x64` extraída.
4. Execute `myspace.screen.exe`.
5. Se o Windows SmartScreen aparecer, escolha **Mais informações** e depois **Executar assim mesmo**. Esta primeira versão ainda não possui assinatura digital.

Não é necessário instalar o .NET, banco de dados, RabbitMQ ou qualquer outro serviço.

### ✨ O que você pode fazer

- Criar tarefas com nome, descrição, tipo, assunto, notas, início, fim e deadline.
- Visualizar as tarefas de hoje, pendentes, da semana ou de períodos futuros.
- Navegar pelo calendário mensal e encontrar os dias que possuem tarefas.
- Criar tarefas recorrentes escolhendo os dias da semana e o horário.
- Marcar tarefas como concluídas diretamente no painel.
- Reagendar ou excluir tarefas pelo menu do botão direito.
- Receber notificações nativas do Windows para tarefas agendadas.
- Cancelar automaticamente notificações quando uma tarefa é excluída.
- Criar e salvar vários temas visuais.
- Usar imagens incluídas no app ou enviar suas próprias imagens.
- Ajustar o modo de exibição e a opacidade de cada área do layout.
- Alternar as superfícies entre os modos claro e noturno.

### 📖 Guia de uso

#### Criar uma tarefa

Clique em **New task**, preencha o nome e escolha os campos que fizerem sentido. Datas, horários, descrição e notas são opcionais. Se nenhum horário opcional for definido, o campo permanece vazio.

Para criar uma recorrência, ative os dias desejados em **Repeat**, escolha o horário e salve. O serviço local do MySpace cria as ocorrências automaticamente em segundo plano.

#### Encontrar suas tarefas

- **Today:** tarefas agendadas para hoje.
- **Pending:** tarefas de hoje que ainda não foram concluídas.
- **Weekly view:** escolha uma semana e clique em **View week**.
- **Upcoming:** escolha o período futuro e clique em **View upcoming**.
- **Calendar:** navegue entre os meses; os indicadores mostram os dias com tarefas.

#### Concluir, reagendar ou excluir

- Use a caixa ao lado da tarefa para marcá-la como concluída.
- Clique com o botão direito em uma tarefa e escolha **Reschedule** para selecionar uma nova data e horário.
- Clique com o botão direito e escolha **Delete** para excluir. Em uma sequência recorrente, o MySpace identifica a tarefa principal, remove a família relacionada e cancela suas notificações.

#### Personalizar o layout

Abra **Settings → Layout**:

1. Crie um tema ou selecione um tema salvo.
2. Escolha a área do layout que deseja editar.
3. Selecione uma imagem incluída ou clique em **Upload new image…**.
4. Ajuste o modo de exibição e a opacidade.
5. Confira a prévia ao vivo.
6. Clique em **Save & apply theme**.

Em **Settings → Admin tasks**, você também pode revisar, editar e excluir tarefas pelo painel administrativo.

#### Iniciar com o Windows

1. Pressione `Win + R`.
2. Digite `shell:startup` e pressione Enter.
3. Crie um atalho para `myspace.screen.exe` dentro da pasta aberta.

Mantenha a pasta extraída no mesmo lugar depois de criar o atalho.

### 🔒 Dados e privacidade

O MySpace não exige login e não envia suas tarefas para a nuvem. Os dados ficam no seu computador:

```text
%LOCALAPPDATA%\MySpace\myspace.db
%LOCALAPPDATA%\MySpace\layout-themes.json
%LOCALAPPDATA%\MySpace\ThemeAssets\
```

Para fazer backup, feche o aplicativo e copie a pasta `%LOCALAPPDATA%\MySpace`. Para remover todos os dados locais, feche o app e exclua essa pasta.

### ⚙️ Como o projeto funciona

```mermaid
flowchart LR
    UI[WPF desktop UI] --> APP[Application services]
    APP --> DB[(SQLite + EF Core)]
    APP --> OUTBOX[(Local outbox)]
    OUTBOX --> BG[Background services]
    BG --> REC[Recurring task generation]
    BG --> DEL[Task family deletion]
    APP --> NOTIF[Windows notifications]
```

A V2 distribuída neste repositório usa **background services locais** para processar recorrências e exclusões. A implementação com **RabbitMQ** continua no código como opção de arquitetura para uma futura execução distribuída, mas o usuário do aplicativo não precisa instalar nem iniciar o RabbitMQ.

O banco SQLite é criado e atualizado automaticamente na primeira execução.

### 🧑‍💻 Executar a partir do código

Requisitos:

- Windows 10/11;
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0);
- Visual Studio 2022 ou outro editor compatível com projetos WPF, opcional.

```powershell
git clone https://github.com/amandaluizay/myspace.git
cd myspace
dotnet restore .\myspace.screen\myspace.screen.csproj
dotnet run --project .\myspace.screen\myspace.screen.csproj --runtime win-x64
```

O processo manual usado para gerar o pacote está documentado em [scripts/PASSO-A-PASSO-EXE.md](scripts/PASSO-A-PASSO-EXE.md).

### 🧱 Estrutura da solução

| Projeto | Responsabilidade |
| --- | --- |
| `myspace.screen` | Interface WPF, notificações, temas e serviços locais em segundo plano |
| `myspace.application` | Casos de uso e regras de aplicação |
| `myspace.domain` | Modelos e enums de domínio |
| `myspace.database` | SQLite, Entity Framework Core, repositórios e migrations |
| `myspace.shared` | Contratos, mensagens e infraestrutura compartilhada |
| `worker` | Consumidores RabbitMQ opcionais para o modo distribuído |

---

<a id="english"></a>

## 🇺🇸 English

**MySpace.exe** is a desktop planner inspired by the colorful, personal feeling of the early-2000s web. It turns an ordinary task list into a space that can actually look and feel like yours.

It brings together a calendar, daily tasks, recurring schedules, Windows reminders, and custom themes in one application. Everything runs locally — the downloadable version does not require an account, a server, or RabbitMQ.

### ⬇️ Download for Windows

### [Download MySpace v1.0.0 — Windows x64](downloads/MySpace-v1.0.0-win-x64.zip?raw=1)

The package is approximately **86 MB**, includes the required runtime, and supports **64-bit Windows 10 version 2004 or later and Windows 11**.

> [!IMPORTANT]
> Extract the complete ZIP before launching the app. `myspace.screen.exe` needs the DLLs and the `Assets` directory placed next to it.

#### First launch

1. Download `MySpace-v1.0.0-win-x64.zip`.
2. Right-click the ZIP and select **Extract all**.
3. Open the extracted `MySpace-win-x64` directory.
4. Run `myspace.screen.exe`.
5. If Windows SmartScreen appears, select **More info** and then **Run anyway**. This first release is not digitally signed yet.

You do not need to install .NET, a database, RabbitMQ, or any other service.

### ✨ Features

- Create tasks with a name, description, type, topic, notes, start, end, and deadline.
- Browse today's tasks, pending tasks, weekly views, and upcoming periods.
- Navigate a monthly calendar and spot days that contain tasks.
- Create recurring tasks by selecting weekdays and a time.
- Complete tasks directly from the dashboard.
- Reschedule or delete tasks from the right-click menu.
- Receive native Windows notifications for scheduled tasks.
- Automatically cancel notifications when tasks are deleted.
- Create and save multiple visual themes.
- Use bundled artwork or upload your own images.
- Control the display mode and opacity of each layout area.
- Switch the application surfaces between light and night modes.

### 📖 User guide

#### Create a task

Select **New task**, enter a name, and fill only the fields you need. Dates, times, descriptions, and notes are optional. Optional time fields remain empty when you do not set them.

For a recurring task, select the desired weekdays under **Repeat**, choose its time, and save it. MySpace's local background service generates occurrences automatically.

#### Find your tasks

- **Today:** tasks scheduled for today.
- **Pending:** today's unfinished tasks.
- **Weekly view:** choose a week and select **View week**.
- **Upcoming:** choose a future range and select **View upcoming**.
- **Calendar:** move between months; markers identify dates that contain tasks.

#### Complete, reschedule, or delete

- Use the checkbox next to a task to mark it as completed.
- Right-click a task and select **Reschedule** to choose a new date and time.
- Right-click and select **Delete** to remove it. For recurring sequences, MySpace resolves the parent task, removes the related family, and cancels its notifications.

#### Customize the layout

Open **Settings → Layout**:

1. Create a theme or select a saved theme.
2. Choose the layout area you want to edit.
3. Select bundled artwork or choose **Upload new image…**.
4. Adjust the display mode and opacity.
5. Check the live preview.
6. Select **Save & apply theme**.

Under **Settings → Admin tasks**, you can also review, edit, and delete tasks from the administration grid.

#### Start with Windows

1. Press `Win + R`.
2. Enter `shell:startup` and press Enter.
3. Create a shortcut to `myspace.screen.exe` inside the directory that opens.

Keep the extracted MySpace directory in the same location after creating the shortcut.

### 🔒 Data and privacy

MySpace requires no login and does not send your tasks to the cloud. Its data stays on your computer:

```text
%LOCALAPPDATA%\MySpace\myspace.db
%LOCALAPPDATA%\MySpace\layout-themes.json
%LOCALAPPDATA%\MySpace\ThemeAssets\
```

To create a backup, close the app and copy the `%LOCALAPPDATA%\MySpace` directory. To remove all local data, close the app and delete that directory.

### ⚙️ How it works

```mermaid
flowchart LR
    UI[WPF desktop UI] --> APP[Application services]
    APP --> DB[(SQLite + EF Core)]
    APP --> OUTBOX[(Local outbox)]
    OUTBOX --> BG[Background services]
    BG --> REC[Recurring task generation]
    BG --> DEL[Task family deletion]
    APP --> NOTIF[Windows notifications]
```

The V2 package distributed in this repository uses **local background services** to process recurring tasks and deletions. The **RabbitMQ** implementation remains in the source code as an optional architecture for a future distributed mode, but desktop users do not need to install or run RabbitMQ.

The SQLite database is created and migrated automatically on first launch.

### 🧑‍💻 Run from source

Requirements:

- Windows 10/11;
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0);
- Visual Studio 2022 or another WPF-compatible editor, optional.

```powershell
git clone https://github.com/amandaluizay/myspace.git
cd myspace
dotnet restore .\myspace.screen\myspace.screen.csproj
dotnet run --project .\myspace.screen\myspace.screen.csproj --runtime win-x64
```

The manual publishing workflow is documented in [scripts/PASSO-A-PASSO-EXE.md](scripts/PASSO-A-PASSO-EXE.md).

### 🧱 Solution structure

| Project | Responsibility |
| --- | --- |
| `myspace.screen` | WPF interface, notifications, themes, and local background services |
| `myspace.application` | Application use cases and business workflows |
| `myspace.domain` | Domain models and enums |
| `myspace.database` | SQLite, Entity Framework Core, repositories, and migrations |
| `myspace.shared` | Shared contracts, messages, and infrastructure |
| `worker` | Optional RabbitMQ consumers for distributed mode |

---

<p align="center">
  Made for people who want their productivity tools to have a little more personality.<br>
  Feito para quem quer um pouco mais de personalidade nas ferramentas de produtividade.
</p>

# Gerar a primeira versão do MySpace manualmente

Este roteiro não executa nada sozinho. Rode **um bloco por vez** no PowerShell, confira o resultado e somente depois avance.

O resultado será uma pasta completa para Windows x64. O app será self-contained, portanto quem baixar não precisará instalar o .NET. O RabbitMQ continuará no código-fonte, mas o pacote desktop usará o background service local e não incluirá o worker.

## 1. Abrir o PowerShell na pasta do projeto

No PowerShell, rode:

```powershell
Set-Location "C:\Users\amanda\source\repos\myspace"
```

Confirme onde você está:

```powershell
Get-Location
```

O resultado deve ser:

```text
C:\Users\amanda\source\repos\myspace
```

## 2. Conferir a instalação do .NET

Rode:

```powershell
dotnet --version
```

Deve aparecer uma versão do .NET 8, por exemplo `8.0.204`. Se o comando não existir, pare aqui e instale o .NET 8 SDK.

## 3. Restaurar as dependências do desktop

Rode:

```powershell
dotnet restore .\myspace.screen\myspace.screen.csproj
```

Espere aparecer uma mensagem indicando que o restore terminou. Se aparecer `error`, não avance.

## 4. Conferir a pasta de saída

Não é necessário criar variável no PowerShell. A publicação será gravada diretamente neste caminho:

```text
C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64
```

A pasta ainda não precisa existir. O comando de publicação do passo 6 irá criá-la.

## 5. Remover somente uma publicação antiga

Rode exatamente este comando:

```powershell
if (Test-Path -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64") {
    Remove-Item -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64" -Recurse -Force
}
```

Esse comando não mexe no código. Ele remove somente uma pasta de publicação antiga com esse caminho exato.

## 6. Publicar o aplicativo desktop V2

Rode esta linha inteira como um único comando:

```powershell
dotnet publish "C:\Users\amanda\source\repos\myspace\myspace.screen\myspace.screen.csproj" --configuration Release --runtime win-x64 --self-contained true --output "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64" -p:WindowsAppSDKSelfContained=true -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false
```

O que essas opções fazem:

- `Release`: compila a versão para distribuição.
- `win-x64`: gera o app para Windows 64 bits.
- `self-contained true`: inclui o runtime do .NET.
- `WindowsAppSDKSelfContained=true`: inclui os componentes necessários do Windows App SDK.
- `PublishSingleFile=false`: mantém as DLLs e assets necessários ao lado do `.exe`.
- `DebugType=None` e `DebugSymbols=false`: não leva arquivos de depuração para a publicação.

Se aparecer `Build succeeded` ou a publicação terminar sem `error`, avance.

## 7. Conferir se o executável foi criado

Rode:

```powershell
Test-Path -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64\myspace.screen.exe"
```

O resultado precisa ser:

```text
True
```

Veja os arquivos publicados:

```powershell
Get-ChildItem -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64"
```

## 8. Conferir a configuração da V2

Rode:

```powershell
Get-Content -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64\appsettings.json"
```

O arquivo precisa conter:

```json
"RecurringTasks": {
  "UseLocalProcessor": true
}
```

Isso confirma que o desktop processará as filas localmente, sem precisar iniciar o RabbitMQ.

## 9. Confirmar que o worker não foi publicado

Rode:

```powershell
Test-Path -LiteralPath "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64\myspace.worker.exe"
```

O resultado precisa ser:

```text
False
```

O código do RabbitMQ e o projeto worker continuam no repositório. Eles apenas não fazem parte do pacote desktop V2.

## 10. Testar o executável publicado

Rode:

```powershell
& "C:\Users\amanda\source\repos\myspace\release\MySpace-win-x64\myspace.screen.exe"
```

No aplicativo publicado, teste pelo menos:

1. Abrir o app novamente depois de fechá-lo.
2. Criar uma task comum.
3. Criar uma task recorrente e aguardar as ocorrências.
4. Reagendar uma task.
5. Apagar uma ocorrência e confirmar que a família recorrente desaparece.
6. Confirmar que nenhuma notificação apagada volta a aparecer.

## 11. Criar o ZIP manualmente

Feche o aplicativo antes de compactar.

No Explorador de Arquivos, abra:

```text
C:\Users\amanda\source\repos\myspace\release
```

Clique com o botão direito na pasta `MySpace-win-x64` e escolha a opção para compactar em ZIP.

Compacte a **pasta inteira**, não somente `myspace.screen.exe`, porque o executável depende dos outros arquivos publicados.

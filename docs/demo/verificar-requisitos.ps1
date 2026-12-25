# Verificacao de requisitos da maquina para o Testar-API.
# Chamado por testar-api.ps1 (dot-source + Invoke-VerificacaoRequisitos).
# Uso direto:  powershell -ExecutionPolicy Bypass -File docs\demo\verificar-requisitos.ps1
# Saida: linhas [OK]/[WARN]/[FAIL]/[INFO]; retorno $true somente sem FAILs
# (execucao direta: exit 0/1 conforme o resultado).

function Invoke-VerificacaoRequisitos {
    [CmdletBinding()]
    param([Parameter(Mandatory = $true)][string]$RepoRoot)

    $ErrorActionPreference = 'Continue'
    $script:__falhas = 0
    $script:__avisos = 0

    function Report([string]$Status, [string]$Name, [string]$Detail) {
        $color = switch ($Status) {
            'OK'   { 'Green' }
            'WARN' { 'Yellow' }
            'FAIL' { 'Red' }
            default { 'Gray' }
        }
        if ($Status -eq 'FAIL') { $script:__falhas++ }
        if ($Status -eq 'WARN') { $script:__avisos++ }
        Write-Host ("[{0}] {1} - {2}" -f $Status, $Name, $Detail) -ForegroundColor $color
    }

    function Test-PortInUse([int]$Port) {
        try {
            return [bool](Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction Stop | Select-Object -First 1)
        } catch {
            return $false
        }
    }

    Write-Host "`n--- Verificacao de requisitos ---" -ForegroundColor Cyan

    # Sistema operacional / PowerShell
    if ([Environment]::OSVersion.Platform -eq 'Win32NT') {
        Report 'OK' 'Sistema operacional' 'Windows'
    } else {
        Report 'FAIL' 'Sistema operacional' 'Este launcher e Windows (.cmd/PowerShell). Rode em uma maquina Windows.'
    }

    $psVer = $PSVersionTable.PSVersion
    if ($psVer.Major -ge 5) {
        Report 'OK' 'Windows PowerShell' "$psVer (>= 5.1; compativel com PowerShell 7)"
    } else {
        Report 'FAIL' 'Windows PowerShell' "$psVer (necessario >= 5.1)"
    }

    # Docker CLI + Compose + daemon
    if (Get-Command docker -ErrorAction SilentlyContinue) {
        Report 'OK' 'Docker CLI' 'comando docker encontrado no PATH'
        docker compose version *> $null
        if ($LASTEXITCODE -eq 0) {
            Report 'OK' 'Docker Compose plugin' 'docker compose disponivel'
        } else {
            Report 'FAIL' 'Docker Compose plugin' 'docker compose nao responde; atualize o Docker Desktop'
        }

        docker info *> $null
        if ($LASTEXITCODE -eq 0) {
            Report 'OK' 'Docker daemon' 'em execucao'
        } else {
            $candidates = @(
                "$env:ProgramFiles\Docker\Docker\Docker Desktop.exe",
                "${env:ProgramFiles(x86)}\Docker\Docker\Docker Desktop.exe",
                "$env:LocalAppData\Docker\Docker Desktop.exe",
                "$env:LocalAppData\Programs\Docker\Docker\Docker Desktop.exe"
            )
            $dockerExe = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
            if ($dockerExe) {
                Write-Host "    Iniciando o Docker Desktop ($dockerExe) e aguardando ate 180s..." -ForegroundColor Yellow
                Start-Process $dockerExe | Out-Null
                $deadline = (Get-Date).AddSeconds(180)
                $daemonOk = $false
                while ((Get-Date) -lt $deadline) {
                    docker info *> $null
                    if ($LASTEXITCODE -eq 0) { $daemonOk = $true; break }
                    Start-Sleep -Seconds 5
                }
                if ($daemonOk) {
                    Report 'OK' 'Docker daemon' 'ficou pronto apos a tentativa de inicializacao'
                } else {
                    Report 'FAIL' 'Docker daemon' 'parado; inicie o Docker Desktop manualmente e rode novamente'
                }
            } else {
                Report 'FAIL' 'Docker daemon' 'parado e Docker Desktop nao encontrado nos caminhos padrao; inicie-o manualmente e rode novamente'
            }
        }
    } else {
        Report 'FAIL' 'Docker CLI' 'nao encontrado; instale o Docker Desktop'
    }

    # .NET SDK (o projeto usa net11.0)
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        $sdks = @(dotnet --list-sdks 2>$null)
        $maxMajor = 0
        foreach ($line in $sdks) {
            if ($line -match '^(\d+)\.') { $maxMajor = [Math]::Max($maxMajor, [int]$matches[1]) }
        }
        if ($maxMajor -ge 11) {
            Report 'OK' '.NET SDK' "SDK(s) instalado(s): $($sdks -join '; ')"
        } else {
            Report 'FAIL' '.NET SDK' "necessario SDK 11.x (projeto net11.0); encontrado maior = $maxMajor. Instale/atualize em https://dotnet.microsoft.com/download"
        }
    } else {
        Report 'FAIL' '.NET SDK' 'dotnet nao encontrado no PATH; instale o SDK 11'
    }

    # Arquivos do repositorio
    $requiredFiles = @(
        'docker-compose.yml',
        'src\FulanosTransportes.Api\FulanosTransportes.Api.csproj',
        'docs\demo\api-tester.html',
        'docs\demo\testar-api.ps1'
    )
    $missing = @($requiredFiles | Where-Object { -not (Test-Path (Join-Path $RepoRoot $_)) })
    if ($missing.Count -eq 0) {
        Report 'OK' 'Arquivos do repositorio' 'compose, projeto da API e demo presentes'
    } else {
        Report 'FAIL' 'Arquivos do repositorio' "ausentes: $($missing -join ', ')"
    }

    # .env (chaves necessarias)
    $envPath = Join-Path $RepoRoot '.env'
    if (Test-Path $envPath) {
        $keys = @{}
        Get-Content $envPath | ForEach-Object {
            if ($_ -match '^\s*([A-Za-z0-9_]+)\s*=\s*(.*)\s*$') { $keys[$matches[1]] = $matches[2].Trim() }
        }
        if ($keys.ContainsKey('MSSQL_SA_PASSWORD') -and $keys['MSSQL_SA_PASSWORD']) {
            Report 'OK' '.env MSSQL_SA_PASSWORD' 'presente'
        } else {
            Report 'FAIL' '.env MSSQL_SA_PASSWORD' 'ausente no .env (obrigatoria para o SQL Server via compose)'
        }
        if ($keys.ContainsKey('API_KEY') -and $keys['API_KEY']) {
            Report 'OK' '.env API_KEY' 'presente'
        } else {
            Report 'WARN' '.env API_KEY' 'ausente; o launcher usara a chave dev padrao (dev-local-api-key)'
        }
    } else {
        Report 'WARN' '.env' 'arquivo ausente; o launcher usara valores padrao de desenvolvimento'
    }

    # Portas
    $apiBusy = Test-PortInUse 5080
    if ($apiBusy) {
        $apiOk = $false
        try {
            $r = Invoke-WebRequest -UseBasicParsing -Uri 'http://localhost:5080/health' -TimeoutSec 3
            if ($r.StatusCode -eq 200) { $apiOk = $true }
        } catch { }
        if ($apiOk) {
            Report 'OK' 'Porta 5080 (API)' 'em uso por uma API saudavel (sera reutilizada)'
        } else {
            Report 'FAIL' 'Porta 5080 (API)' 'ocupada por outro processo (sem resposta em /health); encerre-o antes'
        }
    } else {
        Report 'OK' 'Porta 5080 (API)' 'livre'
    }
    foreach ($pair in @(@(8082, 'calculadora'), @(1433, 'SQL Server'), @(6379, 'Redis'))) {
        $port = [int]$pair[0]; $name = $pair[1]
        if (Test-PortInUse $port) {
            Report 'OK' "Porta $port ($name)" 'em uso (provavel compose anterior; sera reutilizada/validada)'
        } else {
            Report 'OK' "Porta $port ($name)" 'livre (o launcher subira o servico)'
        }
    }

    # Disco (build da calculadora precisa de espaco)
    try {
        $driveName = (Split-Path -Qualifier $RepoRoot).TrimEnd(':')
        $freeGb = [Math]::Round((Get-PSDrive -Name $driveName).Free / 1GB, 1)
        if ($freeGb -ge 2) {
            Report 'OK' 'Espaco em disco' "$freeGb GB livres em $driveName`:"
        } else {
            Report 'WARN' 'Espaco em disco' "apenas $freeGb GB livres em $driveName`: (build pode falhar)"
        }
    } catch {
        Report 'INFO' 'Espaco em disco' 'nao foi possivel medir'
    }

    # Rede (NuGet/Docker Hub na primeira execucao)
    try {
        $netOk = Test-NetConnection -ComputerName 'nuget.org' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
        if ($netOk) {
            Report 'OK' 'Rede (nuget.org:443)' 'alcancavel (restore/pull na primeira execucao)'
        } else {
            Report 'WARN' 'Rede (nuget.org:443)' 'inacessivel agora; restore/pull podem falhar se nao houver cache local'
        }
    } catch {
        Report 'INFO' 'Rede (nuget.org:443)' 'verificacao nao concluiu'
    }

    # Opcionais (informativos; o demo servido pela API nao depende deles)
    if (Get-Command node -ErrorAction SilentlyContinue) {
        Report 'INFO' 'Node.js (opcional)' "$(node --version) - necessario apenas para o proxy local alternativo (server.js)"
    } else {
        Report 'INFO' 'Node.js (opcional)' 'ausente - sem problema: o launcher usa o demo servido pela API (/demo)'
    }
    if (Get-Command git -ErrorAction SilentlyContinue) {
        Report 'INFO' 'Git (opcional)' 'presente (nao e necessario para rodar o demo)'
    } else {
        Report 'INFO' 'Git (opcional)' 'ausente (nao e necessario para rodar o demo)'
    }

    $summaryColor = if ($script:__falhas -gt 0) { 'Red' } else { 'Green' }
    Write-Host ("`nResumo: {0} FAIL, {1} WARN" -f $script:__falhas, $script:__avisos) -ForegroundColor $summaryColor
    return ($script:__falhas -eq 0)
}

# Execucao direta (sem dot-source): vira um verificador standalone com exit code.
if ($MyInvocation.InvocationName -ne '.') {
    $repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
    $ok = Invoke-VerificacaoRequisitos -RepoRoot $repoRoot
    if ($ok) { exit 0 } else { exit 1 }
}

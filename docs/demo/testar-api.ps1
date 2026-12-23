# Testar-API: sobe as dependencias (Docker), compila/inicia a API e abre o demo HTML no navegador.
# Uso manual:  powershell -ExecutionPolicy Bypass -File docs\demo\testar-api.ps1
# Ou clique duplo em Testar-API.cmd (raiz do repositorio).
# 'Continue' porque comandos nativos (docker/dotnet) escrevem em stderr em falhas
# esperadas; cada etapa critica confere $LASTEXITCODE explicitamente abaixo.
$ErrorActionPreference = 'Continue'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
Set-Location $root
$apiUrl = 'http://localhost:5080'

function Step([string]$Message) { Write-Host "`n==> $Message" -ForegroundColor Cyan }

function Fail([string]$Message) {
    Write-Host "`nERRO: $Message" -ForegroundColor Red
    Read-Host 'Pressione Enter para sair'
    exit 1
}

function Wait-Http([string]$Url, [int]$TimeoutSec, [string]$Name) {
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        try {
            $r = Invoke-WebRequest -UseBasicParsing -Uri $Url -TimeoutSec 3
            if ($r.StatusCode -eq 200) { Write-Host "$Name OK ($Url)"; return $true }
        } catch { }
        Start-Sleep -Seconds 3
    }
    return $false
}

function Get-Cfg([string[]]$Names, [string]$Default) {
    foreach ($n in $Names) {
        if ($cfg.ContainsKey($n) -and -not [string]::IsNullOrWhiteSpace($cfg[$n])) { return $cfg[$n] }
    }
    return $Default
}

# --- 1. Docker ---------------------------------------------------------------
Step 'Verificando o Docker...'
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Fail 'Comando docker nao encontrado. Instale o Docker Desktop e rode novamente.'
}

docker info *> $null
if ($LASTEXITCODE -ne 0) {
    $candidates = @(
        "$env:ProgramFiles\Docker\Docker\Docker Desktop.exe",
        "${env:ProgramFiles(x86)}\Docker\Docker\Docker Desktop.exe",
        "$env:LocalAppData\Docker\Docker Desktop.exe",
        "$env:LocalAppData\Programs\Docker\Docker\Docker Desktop.exe"
    )
    $dockerExe = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if ($dockerExe) {
        Step "Iniciando o Docker Desktop ($dockerExe)..."
        Start-Process $dockerExe | Out-Null
    } else {
        Write-Host 'Docker parado e Docker Desktop nao encontrado nos caminhos padrao.' -ForegroundColor Yellow
        Write-Host 'Inicie o Docker manualmente e rode este executavel novamente.'
    }

    $deadline = (Get-Date).AddSeconds(180)
    $dockerOk = $false
    while ((Get-Date) -lt $deadline) {
        docker info *> $null
        if ($LASTEXITCODE -eq 0) { $dockerOk = $true; break }
        Start-Sleep -Seconds 5
    }
    if (-not $dockerOk) { Fail 'O Docker nao ficou pronto em 180s. Inicie-o manualmente e rode novamente.' }
}
Write-Host 'Docker OK.'

# --- 2. Configuracao (.env) --------------------------------------------------
Step 'Carregando o .env...'
$cfg = @{}
if (Test-Path (Join-Path $root '.env')) {
    Get-Content (Join-Path $root '.env') | ForEach-Object {
        if ($_ -match '^\s*([A-Za-z0-9_]+)\s*=\s*(.*)\s*$') { $cfg[$matches[1]] = $matches[2].Trim() }
    }
} else {
    Write-Host 'Aviso: .env nao encontrado; usando valores padrao de desenvolvimento.' -ForegroundColor Yellow
}

$env:MSSQL_SA_PASSWORD = Get-Cfg @('MSSQL_SA_PASSWORD') 'TroqueEstaSenhaForte@2026!'
$env:Security__ApiKey = Get-Cfg @('API_KEY', 'Security__ApiKey') 'dev-local-api-key'
$env:Security__ApiKeyHeader = Get-Cfg @('API_KEY_HEADER', 'Security__ApiKeyHeader') 'X-Api-Key'
$env:Security__RateLimitPermitLimit = Get-Cfg @('API_RATE_LIMIT_PERMIT_LIMIT', 'Security__RateLimitPermitLimit') '60'
$env:Security__RateLimitWindowSeconds = Get-Cfg @('API_RATE_LIMIT_WINDOW_SECONDS', 'Security__RateLimitWindowSeconds') '30'
$env:CalculadoraFiscal__BaseUrl = Get-Cfg @('CALCULADORA_FISCAL_BASE_URL', 'CalculadoraFiscal__BaseUrl') 'http://localhost:8082'
$env:CalculadoraFiscal__TimeoutMs = Get-Cfg @('CALCULADORA_FISCAL_TIMEOUT_MS', 'CalculadoraFiscal__TimeoutMs') '10000'
$env:Redis__ConnectionString = Get-Cfg @('Redis__ConnectionString') 'localhost:6379'
$env:Demo__Enabled = 'true'
$env:OpenApi__Enabled = 'true'

$sqlConn = Get-Cfg @('ConnectionStrings__SqlServer') ''
if (-not $sqlConn) {
    $sqlHost = Get-Cfg @('SQLSERVER_HOST') 'localhost'
    $sqlPort = Get-Cfg @('SQLSERVER_PORT') '1433'
    $sqlDb = Get-Cfg @('SQLSERVER_DATABASE') 'FulanosTransportesDb'
    $sqlConn = "Server=$sqlHost,$sqlPort;Database=$sqlDb;User Id=sa;Password=$env:MSSQL_SA_PASSWORD;TrustServerCertificate=True;Encrypt=False;"
}
$env:ConnectionStrings__SqlServer = $sqlConn

# --- 3. Dependencias Docker ---------------------------------------------------
Step 'Subindo SQL Server, calculadora fiscal e Redis (a primeira vez compila a calculadora e demora)...'
docker compose up -d --build sqlserver calculadora-fiscal redis
if ($LASTEXITCODE -ne 0) { Fail 'docker compose up falhou. Veja a saida acima.' }

Step 'Aguardando o SQL Server...'
$sqlDeadline = (Get-Date).AddSeconds(180)
$sqlOk = $false
while ((Get-Date) -lt $sqlDeadline) {
    docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$env:MSSQL_SA_PASSWORD" -C -Q "SELECT 1" *> $null
    if ($LASTEXITCODE -eq 0) { $sqlOk = $true; break }
    Start-Sleep -Seconds 3
}
if (-not $sqlOk) { Write-Host 'Aviso: SQL Server nao respondeu no prazo; a API pode falhar ao iniciar.' -ForegroundColor Yellow }

if (-not (Wait-Http 'http://localhost:8082/api/versao' 300 'Calculadora fiscal')) {
    Write-Host 'Aviso: calculadora nao respondeu em 300s; o demo abre mesmo assim (testes fiscais retornarao erro controlado).' -ForegroundColor Yellow
}

# --- 4. API ja rodando? --------------------------------------------------------
$alreadyRunning = $false
try {
    $r = Invoke-WebRequest -UseBasicParsing -Uri "$apiUrl/health" -TimeoutSec 3
    if ($r.StatusCode -eq 200) { $alreadyRunning = $true }
} catch { }

if ($alreadyRunning) {
    Write-Host "`nA API ja esta rodando em $apiUrl - abrindo o demo nela." -ForegroundColor Green
    Write-Host 'Se a pagina /demo der 404, encerre a instancia antiga e rode este executavel de novo.'
    Start-Process "$apiUrl/demo"
    Read-Host "`nPressione Enter para sair (a API existente nao sera encerrada)"
    exit 0
}

# --- 5. Compila e inicia a API -------------------------------------------------
Step 'Compilando a API (Release)...'
dotnet build 'src/FulanosTransportes.Api/FulanosTransportes.Api.csproj' -c Release
if ($LASTEXITCODE -ne 0) { Fail 'A compilacao da API falhou. Veja a saida acima.' }

$tmp = Join-Path $env:TEMP 'fulanos-testar-api'
New-Item -ItemType Directory -Force $tmp | Out-Null
$outLog = Join-Path $tmp 'api.log'
$errLog = Join-Path $tmp 'api.err.log'

Step 'Iniciando a API em http://localhost:5080 ...'
$proc = Start-Process -FilePath 'dotnet' -ArgumentList @(
    'run', '--project', 'src/FulanosTransportes.Api/FulanosTransportes.Api.csproj',
    '-c', 'Release', '--no-build', '--no-launch-profile', '--urls', 'http://localhost:5080'
) -WorkingDirectory $root -PassThru -WindowStyle Hidden -RedirectStandardOutput $outLog -RedirectStandardError $errLog

if (-not (Wait-Http "$apiUrl/health" 120 'API')) {
    Write-Host "`nA API nao ficou pronta. Ultimas linhas do log de erro:" -ForegroundColor Red
    Get-Content $errLog -Tail 30 -ErrorAction SilentlyContinue
    Get-Content $outLog -Tail 30 -ErrorAction SilentlyContinue
    taskkill /PID $proc.Id /T /F *> $null
    Fail 'Verifique o .env/docker e rode novamente.'
}

# --- 6. Abre o demo e aguarda ---------------------------------------------------
Start-Process "$apiUrl/demo"
Write-Host "`nDemo aberto no navegador: $apiUrl/demo" -ForegroundColor Green
Write-Host "A chave padrao sai do .env (API_KEY) e ja vem preenchida na pagina para desenvolvimento local."
Write-Host "Logs da API: $outLog | $errLog"
Write-Host 'Para parar TUDO (servicos Docker tambem):  docker compose down'

Read-Host "`nPressione Enter para encerrar a API (os servicos Docker continuam no ar)"
taskkill /PID $proc.Id /T /F *> $null
Write-Host 'API encerrada.'

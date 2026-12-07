# Лаунчер локального запуска бэкапа arliupak.ru / похожих Bitrix-бэкапов
# Запуск: powershell -ExecutionPolicy Bypass -File launcher.ps1 -Action start

param(
    [ValidateSet('status','init','start','stop','import-db','patch-config','open','open-admin','reset-password','check','reset-import','clear-logs','diagnose')]
    [string]$Action = 'status',
    [string]$Login = 'admin',
    [string]$NewPasswordB64 = ''
)

$ErrorActionPreference = 'Continue'

# --- Пути по умолчанию ---
$LauncherDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $LauncherDir
$SiteDir     = Join-Path $ProjectRoot 'backup-33-snapshot-42.tar\backup-33-snapshot-42\site'
$DbDumpGz    = Join-Path $ProjectRoot 'backup-33-snapshot-42.tar\backup-33-snapshot-42\database.sql.gz'
$RuntimeDir  = Join-Path $LauncherDir 'runtime'
$PhpExe      = Join-Path $RuntimeDir 'php\php.exe'
$MysqlDir    = Join-Path $RuntimeDir 'mysql'
$MysqldExe   = Join-Path $MysqlDir 'bin\mysqld.exe'
$MysqlExe    = Join-Path $MysqlDir 'bin\mysql.exe'
$MysqlAdmin  = Join-Path $MysqlDir 'bin\mysqladmin.exe'
$MysqlData   = Join-Path $RuntimeDir 'mysql-data'
$PidDir      = Join-Path $LauncherDir 'run'
$PhpPidFile  = Join-Path $PidDir 'php.pid'
$MysqlPidFile= Join-Path $PidDir 'mysql.pid'
$LogDir      = Join-Path $LauncherDir 'logs'
$RouterPhp   = Join-Path $LauncherDir 'router.php'
$ImportMarker= Join-Path $LauncherDir '.db_imported'
$ConfigFile  = Join-Path $LauncherDir 'config.ini'

# --- Настройки по умолчанию ---
$LocalHost = '127.0.0.1'
$LocalPort = 8080
$DbHost    = '127.0.0.1'
$DbPort    = 3306
$DbName    = 'site_local'
$DbUser    = 'root'
$DbPass    = ''

# Загрузка config.ini (простые KEY=VALUE), если есть
if (Test-Path -LiteralPath $ConfigFile) {
    Get-Content -LiteralPath $ConfigFile -Encoding UTF8 | ForEach-Object {
        $line = $_.Trim()
        if ($line -eq '' -or $line.StartsWith('#') -or $line.StartsWith(';')) { return }
        $idx = $line.IndexOf('=')
        if ($idx -lt 1) { return }
        $k = $line.Substring(0, $idx).Trim()
        $v = $line.Substring($idx + 1).Trim()
        switch ($k) {
            'SiteDir'    { if ($v) { $SiteDir = $v } }
            'DbDump'     { if ($v) { $DbDumpGz = $v } }
            'PhpExe'     { if ($v) { $PhpExe = $v } }
            'MysqldExe'  { if ($v) { $MysqldExe = $v } }
            'MysqlExe'   { if ($v) { $MysqlExe = $v } }
            'MysqlAdmin' { if ($v) { $MysqlAdmin = $v } }
            'MysqlData'  { if ($v) { $MysqlData = $v } }
            'LocalHost'  { if ($v) { $LocalHost = $v } }
            'LocalPort'  { if ($v) { $LocalPort = [int]$v } }
            'DbHost'     { if ($v) { $DbHost = $v } }
            'DbPort'     { if ($v) { $DbPort = [int]$v } }
            'DbName'     { if ($v) { $DbName = $v } }
            'DbUser'     { if ($v) { $DbUser = $v } }
            'DbPass'     { $DbPass = $v }
        }
    }
}


$SiteUrl   = "http://$LocalHost`:$LocalPort/"

function Ensure-Dir([string]$p) { if (!(Test-Path -LiteralPath $p)) { New-Item -ItemType Directory -Force -Path $p | Out-Null } }
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
function Log([string]$msg) { $ts = Get-Date -Format 'HH:mm:ss'; [Console]::Out.WriteLine("[$ts] $msg") }
function Get-ShortPathSafe([string]$p) {
    try {
        if (!(Test-Path -LiteralPath $p)) { return $p }
        $fso = New-Object -ComObject Scripting.FileSystemObject
        if ((Get-Item -LiteralPath $p).PSIsContainer) { return $fso.GetFolder($p).ShortPath }
        return $fso.GetFile($p).ShortPath
    } catch { return $p }
}

Ensure-Dir $PidDir
Ensure-Dir $LogDir

function Save-Pid([string]$file, [int]$procIdVal) { try { Set-Content -LiteralPath $file -Value $procIdVal -Encoding ASCII } catch { } }
function Read-Pid([string]$file) {
    if (!(Test-Path -LiteralPath $file)) { return $null }
    try { $v = (Get-Content -LiteralPath $file -Raw -ErrorAction SilentlyContinue).Trim(); if ($v -match '^\d+$') { return [int]$v } } catch { }
    return $null
}
function Remove-Pid([string]$file) { try { if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue } } catch { } }
function Get-ProcByPid([int]$procIdVal) {
    if (-not $procIdVal -or $procIdVal -le 0) { return $null }
    try { return Get-Process -Id $procIdVal -ErrorAction SilentlyContinue } catch { return $null }
}
function Test-PortInUse([string]$hostName, [int]$port) {
    try {
        $client = New-Object System.Net.Sockets.TcpClient
        $iar = $client.BeginConnect($hostName, $port, $null, $null)
        $ok = $iar.AsyncWaitHandle.WaitOne(300)
        if ($ok -and $client.Connected) { $client.Close(); return $true }
        $client.Close()
    } catch { }
    return $false
}
function Find-FreePort([string]$hostName, [int]$startPort) {
    $p = $startPort
    for ($i = 0; $i -lt 20; $i++) {
        if (-not (Test-PortInUse $hostName $p)) { return $p }
        $p++
    }
    return $null
}
function Get-PortOwner([int]$port) {
    try {
        $conn = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($conn) {
            $procIdVal = $conn.OwningProcess
            $proc = Get-Process -Id $procIdVal -ErrorAction SilentlyContinue
            if ($proc) { return "$($proc.ProcessName) (PID $procIdVal)" }
            return "PID $procIdVal"
        }
    } catch { }
    return $null
}
function Test-HttpReady([string]$url, [int]$timeoutMs = 1500) {
    try {
        $req = [System.Net.WebRequest]::Create($url)
        $req.Timeout = $timeoutMs
        $req.Method = 'GET'
        $resp = $req.GetResponse()
        $resp.Close()
        return $true
    } catch {
        if ($_.Exception.Response) { return $true }
        return $false
    }
}
function Wait-HttpReady([string]$url, [int]$tries = 20, [int]$delayMs = 500) {
    for ($i = 0; $i -lt $tries; $i++) {
        if (Test-HttpReady $url) { return $true }
        Start-Sleep -Milliseconds $delayMs
    }
    return $false
}

function Test-Runtime {
    $missing = @()
    if (!(Test-Path -LiteralPath $PhpExe))    { $missing += "PHP: $PhpExe" }
    if (!(Test-Path -LiteralPath $MysqldExe)) { $missing += "MySQL/MariaDB: $MysqldExe" }
    if (!(Test-Path -LiteralPath $MysqlExe))  { $missing += "mysql client: $MysqlExe" }
    if ($missing.Count -gt 0) {
        Log "НЕ НАЙДЕН portable-стек. Укажите пути в Настройках или положите файлы в runtime\"
        foreach ($m in $missing) { Log "  отсутствует: $m" }
        return $false
    }
    if (!(Test-Path -LiteralPath $SiteDir)) { Log "НЕ НАЙДЕНА папка сайта: $SiteDir"; return $false }
    if (!(Test-Path -LiteralPath $DbDumpGz)) { Log "НЕ НАЙДЕН дамп БД: $DbDumpGz"; return $false }
    return $true
}

function Init-MySql {
    if (Test-Path -LiteralPath (Join-Path $MysqlData 'mysql')) { Log "Папка данных MySQL уже инициализирована: $MysqlData"; return }
    Ensure-Dir $MysqlData
    Log "Инициализация данных MySQL/MariaDB..."
    $mariadbInstall = Join-Path $MysqlDir 'bin\mariadb-install-db.exe'
    $initExe = Join-Path $MysqlDir 'bin\mysql_install_db.exe'
    if (Test-Path -LiteralPath $mariadbInstall) {
        & $mariadbInstall "--datadir=$(Get-ShortPathSafe $MysqlData)" 2>&1 | ForEach-Object { Log "$_" }
    } elseif (Test-Path -LiteralPath $initExe) {
        & $initExe "--datadir=$(Get-ShortPathSafe $MysqlData)" "--basedir=$(Get-ShortPathSafe $MysqlDir)" 2>&1 | ForEach-Object { Log "$_" }
    } else {
        & $MysqldExe "--initialize-insecure" "--datadir=$(Get-ShortPathSafe $MysqlData)" "--basedir=$(Get-ShortPathSafe $MysqlDir)" 2>&1 | ForEach-Object { Log "$_" }
    }
    Log "MySQL инициализирован."
}

function Start-MySql {
    $ownPid = Get-MySqlPid
    if ($ownPid) { Log "MySQL уже запущен лаунчером (PID $ownPid)."; return }
    $portBusy = Test-PortInUse $DbHost $DbPort
    if ($portBusy) {
        $owner = Get-PortOwner $DbPort
        $ownerText = if ($owner) { " Занят: $owner." } else { "" }
        $free = Find-FreePort $DbHost ($DbPort + 1)
        $hint = if ($free) { " Свободный порт рядом: $free." } else { "" }
        Log "Порт БД $DbHost`:$DbPort уже занят.$ownerText$hint"
        throw "Порт БД $DbPort занят.$ownerText$hint"
    }
    Init-MySql
    Log "Запуск MySQL..."
    $args = @("--datadir=$(Get-ShortPathSafe $MysqlData)","--basedir=$(Get-ShortPathSafe $MysqlDir)","--port=$DbPort","--bind-address=$DbHost","--character-set-server=utf8mb4","--collation-server=utf8mb4_unicode_ci","--console")
    $proc = Start-Process -FilePath $MysqldExe -ArgumentList $args -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $LogDir 'mysql.err.log')
    Save-Pid $MysqlPidFile $proc.Id
    $ready = $false
    for ($i = 0; $i -lt 20; $i++) {
        $p = Get-ProcByPid $proc.Id
        if (-not $p) { throw "MySQL не смог запуститься. Проверьте logs\mysql.err.log" }
        if (Test-PortInUse $DbHost $DbPort) { $ready = $true; break }
        Start-Sleep -Milliseconds 500
    }
    Log "MySQL запущен (PID $($proc.Id), порт $DbPort)."
}

function Get-MySqlPid {
    $procIdVal = Read-Pid $MysqlPidFile
    if ($procIdVal) { $p = Get-ProcByPid $procIdVal; if ($p -and $p.ProcessName -match 'mysqld|mariadb') { return $procIdVal } }
    return $null
}
function Get-PhpPid {
    $procIdVal = Read-Pid $PhpPidFile
    if ($procIdVal) { $p = Get-ProcByPid $procIdVal; if ($p -and $p.ProcessName -match '^php') { return $procIdVal } }
    return $null
}

function Stop-MySql {
    $pidVal = Get-MySqlPid
    if ($pidVal) {
        if (Test-Path -LiteralPath $MysqlAdmin) {
            try { & $MysqlAdmin "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "shutdown" 2>&1 | ForEach-Object { Log "$_" }; Start-Sleep -Seconds 2 } catch { }
        }
        $p = Get-ProcByPid $pidVal
        if ($p) { try { Stop-Process -Id $pidVal -Force -ErrorAction SilentlyContinue; Log "Остановлен MySQL PID $pidVal" } catch { } }
        Remove-Pid $MysqlPidFile
        return
    }
    # Fallback: только процесс из нашего runtime/data
    try {
        $procs = Get-CimInstance Win32_Process -Filter "Name='mysqld.exe'" -ErrorAction SilentlyContinue
        foreach ($proc in $procs) {
            $cmd = "" + $proc.CommandLine
            $exe = "" + $proc.ExecutablePath
            if ($cmd -like "*$MysqlData*" -or $exe -like "*$MysqlDir*") {
                Stop-Process -Id $proc.ProcessId -Force -ErrorAction SilentlyContinue
                Log "Остановлен MySQL PID $($proc.ProcessId) (наш runtime)."
            }
        }
    } catch { }
    Remove-Pid $MysqlPidFile
}

function Invoke-MySql([string]$sql) {
    & $MysqlExe "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "-e" $sql 2>&1 | ForEach-Object { Log "$_" }
    if ($LASTEXITCODE -ne 0) { throw "mysql вернул код $LASTEXITCODE" }
}

function Test-DbExists {
    try {
        $out = & $MysqlExe "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "-N" "-B" "-e" "SHOW DATABASES LIKE '$DbName';" 2>$null
        return ((($out | Out-String).Trim()) -eq $DbName)
    } catch { return $false }
}
function Test-DbHasTables {
    try {
        $out = & $MysqlExe "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "-N" "-B" "-e" "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$DbName';" 2>$null
        $n = 0; [int]::TryParse((($out | Out-String).Trim()), [ref]$n) | Out-Null
        return ($n -gt 0)
    } catch { return $false }
}

function Import-Db {
    $dbExists = Test-DbExists
    $hasTables = $false
    if ($dbExists) { $hasTables = Test-DbHasTables }

    if (Test-Path -LiteralPath $ImportMarker) {
        if ($dbExists -and $hasTables) { Log "БД уже помечена как импортированная ($ImportMarker)."; return }
        Log "Маркер импорта есть, но БД '$DbName' отсутствует или пустая. Используйте «Сбросить импорт»."
        throw "Маркер импорта есть, но БД отсутствует/пустая. Нужен повторный импорт."
    }

    if ($dbExists -and $hasTables) {
        Log "БД '$DbName' уже существует и содержит таблицы. Ставлю маркер импорта."
        Set-Content -LiteralPath $ImportMarker -Value (Get-Date -Format o) -Encoding ASCII
        return
    }

    Log "Создание БД $DbName..."
    Invoke-MySql "CREATE DATABASE IF NOT EXISTS $DbName CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"

    $isGz = $DbDumpGz.ToLower().EndsWith('.gz')
    $sqlToImport = $DbDumpGz
    $tmpSql = $null
    if ($isGz) {
        $tmpSql = Join-Path $LogDir "import_tmp.sql"
        if (Test-Path -LiteralPath $tmpSql) { Remove-Item -LiteralPath $tmpSql -Force -ErrorAction SilentlyContinue }
        Log "Распаковка дампа во временный SQL..."
        $gzStream = [System.IO.File]::OpenRead($DbDumpGz)
        try {
            $deflate = New-Object System.IO.Compression.GZipStream($gzStream, [System.IO.Compression.CompressionMode]::Decompress)
            $out = [System.IO.File]::Open($tmpSql, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
            try { $deflate.CopyTo($out) } finally { $out.Dispose(); $deflate.Dispose() }
        } finally { $gzStream.Dispose() }
        $sqlToImport = $tmpSql
    } else {
        Log "Дамп в формате SQL (без распаковки)."
    }

    Log "Импорт дампа в MySQL (это может занять несколько минут)..."
    $errFile = Join-Path $LogDir "mysql_import.err.log"
    if (Test-Path -LiteralPath $errFile) { Remove-Item -LiteralPath $errFile -Force -ErrorAction SilentlyContinue }
    $args = "-u$DbUser --host=$DbHost --port=$DbPort --default-character-set=utf8mb4 $DbName"
    $proc = Start-Process -FilePath $MysqlExe -ArgumentList $args -RedirectStandardInput $sqlToImport -RedirectStandardError $errFile -NoNewWindow -PassThru -Wait
    if ($proc.ExitCode -ne 0) {
        $err = ""; if (Test-Path -LiteralPath $errFile) { $err = Get-Content -LiteralPath $errFile -Raw -ErrorAction SilentlyContinue }
        if ($tmpSql -and (Test-Path -LiteralPath $tmpSql)) { Remove-Item -LiteralPath $tmpSql -Force -ErrorAction SilentlyContinue }
        throw "Импорт завершился с кодом $($proc.ExitCode): $err"
    }
    $err2 = ""; if (Test-Path -LiteralPath $errFile) { $err2 = Get-Content -LiteralPath $errFile -Raw -ErrorAction SilentlyContinue }
    if ($err2) { Log "mysql stderr: $err2" }
    if ($tmpSql -and (Test-Path -LiteralPath $tmpSql)) { Remove-Item -LiteralPath $tmpSql -Force -ErrorAction SilentlyContinue }
    Set-Content -LiteralPath $ImportMarker -Value (Get-Date -Format o) -Encoding ASCII
    Log "Импорт БД завершён."
}

function Backup-File([string]$path) {
    if (!(Test-Path -LiteralPath $path)) { return }
    $bak = "$path.bak_local"
    if (!(Test-Path -LiteralPath $bak)) { Copy-Item -LiteralPath $path -Destination $bak -Force; Log "Создан бэкап: $bak" }
}

function Patch-DbConn {
    $path = Join-Path $SiteDir 'bitrix\php_interface\dbconn.php'
    if (!(Test-Path -LiteralPath $path)) { Log "Нет файла: $path"; return }
    Backup-File $path
    $content = Get-Content -LiteralPath $path -Raw -Encoding UTF8
    $patched = $content
    $patched = [regex]::Replace($patched, '\$DBHost\s*=\s*"[^"]*"\s*;', "`$DBHost = `"$DbHost`";")
    $patched = [regex]::Replace($patched, "\$DBHost\s*=\s*'[^']*'\s*;", "`$DBHost = '$DbHost';")
    $patched = [regex]::Replace($patched, '\$DBName\s*=\s*"[^"]*"\s*;', "`$DBName = `"$DbName`";")
    $patched = [regex]::Replace($patched, "\$DBName\s*=\s*'[^']*'\s*;", "`$DBName = '$DbName';")
    $patched = [regex]::Replace($patched, '\$DBLogin\s*=\s*"[^"]*"\s*;', "`$DBLogin = `"$DbUser`";")
    $patched = [regex]::Replace($patched, "\$DBLogin\s*=\s*'[^']*'\s*;", "`$DBLogin = '$DbUser';")
    $patched = [regex]::Replace($patched, '\$DBPassword\s*=\s*"[^"]*"\s*;', "`$DBPassword = `"$DbPass`";")
    $patched = [regex]::Replace($patched, "\$DBPassword\s*=\s*'[^']*'\s*;", "`$DBPassword = '$DbPass';")
    if ($patched -ne $content) { [System.IO.File]::WriteAllText($path, $patched, (New-Object System.Text.UTF8Encoding($false))); Log "dbconn.php обновлён для локальной БД." }
    else { Log "dbconn.php: поля DB* не найдены для замены (проверьте вручную)." }
}

function Patch-Settings {
    $path = Join-Path $SiteDir 'bitrix\.settings.php'
    if (!(Test-Path -LiteralPath $path)) { Log "Нет файла: $path"; return }
    Backup-File $path
    $content = Get-Content -LiteralPath $path -Raw -Encoding UTF8
    $patched = $content
    $patched = [regex]::Replace($patched, "('host'\s*=>\s*')[^']*(')", "`${1}$DbHost`${2}")
    $patched = [regex]::Replace($patched, "('database'\s*=>\s*')[^']*(')", "`${1}$DbName`${2}")
    $patched = [regex]::Replace($patched, "('login'\s*=>\s*')[^']*(')", "`${1}$DbUser`${2}")
    $patched = [regex]::Replace($patched, "('password'\s*=>\s*')[^']*(')", "`${1}$DbPass`${2}")
    if ($patched -ne $content) { [System.IO.File]::WriteAllText($path, $patched, (New-Object System.Text.UTF8Encoding($false))); Log ".settings.php обновлён для локальной БД." }
    else { Log ".settings.php: шаблон не найден (проверьте вручную)." }
}

function Patch-Config { Patch-DbConn; Patch-Settings; Log "Патч конфигов завершён. Оригиналы: *.bak_local." }

function Ensure-Router {
    $router = @'
<?php
// Router для встроенного PHP-сервера (ограниченный режим для Bitrix).
$uri = parse_url($_SERVER['REQUEST_URI'], PHP_URL_PATH);
$doc = rtrim($_SERVER['DOCUMENT_ROOT'], '/\\');
$file = $doc . str_replace('/', DIRECTORY_SEPARATOR, $uri);
if ($uri !== '/' && file_exists($file) && !is_dir($file)) { return false; }
$_SERVER['REAL_FILE_PATH'] = $uri;
chdir($doc);
$bitrixRewrite = $doc . '/bitrix/urlrewrite.php';
if (file_exists($bitrixRewrite)) { include $bitrixRewrite; }
?>
'@
    [System.IO.File]::WriteAllText($RouterPhp, $router, (New-Object System.Text.UTF8Encoding($false)))
}

function Start-PhpServer {
    $ownPid = Get-PhpPid
    if ($ownPid) { Log "PHP уже запущен лаунчером (PID $ownPid)."; return }
    $portBusy = Test-PortInUse $LocalHost $LocalPort
    if ($portBusy) {
        $free = Find-FreePort $LocalHost ($LocalPort + 1)
        $owner = Get-PortOwner $LocalPort
        $ownerText = if ($owner) { " Занят: $owner." } else { "" }
        $hint = if ($free) { " Свободный порт рядом: $free." } else { "" }
        Log "Порт сайта $LocalHost`:$LocalPort уже занят.$ownerText$hint"
        throw "Порт сайта $LocalPort занят.$ownerText$hint"
    }
    Ensure-Router
    Log "Запуск PHP сервера на $SiteUrl ..."
    Log "ВНИМАНИЕ: php -S не полностью совместим с .htaccess Bitrix. Для полного режима лучше Apache/Nginx."
    $argList = @('-S', "$LocalHost`:$LocalPort", '-t', $SiteDir, $RouterPhp)
    $proc = Start-Process -FilePath $PhpExe -ArgumentList $argList -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $LogDir 'php.err.log')
    Save-Pid $PhpPidFile $proc.Id
    for ($i = 0; $i -lt 20; $i++) {
        $p = Get-ProcByPid $proc.Id
        if (-not $p) { throw "PHP не смог запуститься. Проверьте logs\php.err.log" }
        if (Test-PortInUse $LocalHost $LocalPort) { break }
        Start-Sleep -Milliseconds 250
    }
    Log "PHP сервер запущен (PID $($proc.Id)). URL: $SiteUrl"
}

function Stop-PhpServer {
    $pidVal = Get-PhpPid
    if ($pidVal) {
        $p = Get-ProcByPid $pidVal
        if ($p) { try { Stop-Process -Id $pidVal -Force -ErrorAction SilentlyContinue; Log "Остановлен PHP PID $pidVal" } catch { } }
        Remove-Pid $PhpPidFile
        return
    }
    # Fallback: только php, запущенный нашим router.php/портом
    try {
        $procs = Get-CimInstance Win32_Process -Filter "Name='php.exe'" -ErrorAction SilentlyContinue
        foreach ($proc in $procs) {
            $cmd = "" + $proc.CommandLine
            if ($cmd -like "*$RouterPhp*" -or $cmd -like "*$LocalHost`:$LocalPort*") {
                Stop-Process -Id $proc.ProcessId -Force -ErrorAction SilentlyContinue
                Log "Остановлен PHP PID $($proc.ProcessId) (найден по аргументам лаунчера)."
            }
        }
    } catch { }
    Remove-Pid $PhpPidFile
}

function Do-Status {
    Log "=== Статус ==="
    Log "SiteDir: $SiteDir"
    Log "DbDump:  $DbDumpGz"
    Log "PHP exe:    $(if (Test-Path -LiteralPath $PhpExe) { 'OK' } else { 'НЕТ' })"
    Log "MySQL exe:  $(if (Test-Path -LiteralPath $MysqldExe) { 'OK' } else { 'НЕТ' })"
    $mysqlPid = Get-MySqlPid
    $phpPid = Get-PhpPid
    $mysqlPort = Test-PortInUse $DbHost $DbPort
    $httpOk = Test-HttpReady $SiteUrl
    Log "MySQL (PID): $(if ($mysqlPid) { $mysqlPid } else { 'not running' })"
    Log "PHP (PID):   $(if ($phpPid) { $phpPid } else { 'not running' })"
    Log "DB port ${DbPort}: $(if ($mysqlPort) { 'BUSY/LISTEN' } else { 'free' })"
    Log "HTTP $SiteUrl : $(if ($httpOk) { 'OK' } else { 'NO RESPONSE' })"
    Log "Импорт БД:  $(if (Test-Path -LiteralPath $ImportMarker) { 'маркер есть' } else { 'маркер не найден' })"
    Log "URL: $SiteUrl"
}

function Do-Diagnose {
    Log "=== Diagnostics ==="
    Do-Status
    Log "--- Проверка runtime ---"
    $ok = Test-Runtime
    if ($ok) { Log "Runtime/paths: OK" }
    Log "--- Проверка портов ---"
    $dbBusy = Test-PortInUse $DbHost $DbPort
    $webBusy = Test-PortInUse $LocalHost $LocalPort
    Log "Site port ${LocalPort}: $(if ($webBusy) { 'BUSY' } else { 'free' })"
    Log "DB port ${DbPort}: $(if ($dbBusy) { 'BUSY/LISTEN' } else { 'free' })"
    if ($webBusy) { $free = Find-FreePort $LocalHost ($LocalPort + 1); if ($free) { Log "Подсказка: свободный порт сайта рядом: $free" } }
    if ($dbBusy) { $free2 = Find-FreePort $DbHost ($DbPort + 1); if ($free2) { Log "Подсказка: свободный порт БД рядом: $free2" } }
    Log "Diagnostics done."
}

function Do-Reset-Import {
    if (Test-Path -LiteralPath $ImportMarker) {
        Remove-Item -LiteralPath $ImportMarker -Force -ErrorAction SilentlyContinue
    Log "Import marker removed: $ImportMarker"
    } else {
    Log "Import marker not found."
    }
    Log "Next start/import will try to import DB again (if DB is empty/missing)."
}

function Do-Clear-Logs {
    $files = Get-ChildItem -LiteralPath $LogDir -File -ErrorAction SilentlyContinue
    $count = 0
    foreach ($f in $files) { try { Remove-Item -LiteralPath $f.FullName -Force -ErrorAction SilentlyContinue; $count++ } catch { } }
    Log "Deleted log files: $count"
}

function Do-Reset-Password {
    if (!(Test-Path -LiteralPath $PhpExe)) { throw "PHP не найден: $PhpExe" }
    if (!(Test-Path -LiteralPath $SiteDir)) { throw "Не найдена папка сайта: $SiteDir" }
    if (-not $Login) { throw "Не указан логин." }
    if (-not $NewPasswordB64 -and $env:EPL_PW_B64) { $NewPasswordB64 = $env:EPL_PW_B64 }
    if (-not $NewPasswordB64) { throw "Не указан новый пароль." }
    $plain = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String($NewPasswordB64))
    if (-not $plain) { throw "Пароль пустой." }

    $mysqld = Get-Process -Name mysqld -ErrorAction SilentlyContinue
    if (-not $mysqld) { throw "MySQL не запущен. Сначала запустите сайт." }

    $tmpPhp = Join-Path $LauncherDir "tmp_reset_pw.php"
    $loginPhp = $Login.Replace("\", "\\").Replace("'", "\'")
    $passPhp = $plain.Replace("\", "\\").Replace("'", "\'")
    $sitePhp = $SiteDir.Replace("\", "\\").Replace("'", "\'")
    $phpCode = "<?php`n" +
        "`$_SERVER['DOCUMENT_ROOT'] = '$sitePhp';`n" +
        "`$DOCUMENT_ROOT = `$_SERVER['DOCUMENT_ROOT'];`n" +
        "define('NO_KEEP_STATISTIC', true);`n" +
        "define('NOT_CHECK_PERMISSIONS', true);`n" +
        "define('CHK_EVENT', true);`n" +
        "@set_time_limit(30);`n" +
        "require `$_SERVER['DOCUMENT_ROOT'] . '/bitrix/modules/main/include/prolog_before.php';`n" +
        "global `$USER;`n" +
        "`$login = '$loginPhp';`n" +
        "`$newPassword = '$passPhp';`n" +
        "`$rsUser = CUser::GetByLogin(`$login);`n" +
        "if (!`$arUser = `$rsUser->Fetch()) { echo `"ERROR: user not found: `" . `$login; exit(2); }`n" +
        "`$u = new CUser;`n" +
        "`$ok = `$u->Update(`$arUser['ID'], array('PASSWORD' => `$newPassword, 'CONFIRM_PASSWORD' => `$newPassword, 'ACTIVE' => 'Y'));`n" +
        "if (`$ok) { echo `"OK: password updated for `" . `$login . `" (ID=`" . `$arUser['ID'] . `")`"; exit(0); }`n" +
        "echo `"ERROR: `" . `$u->LAST_ERROR;`n" +
        "exit(3);`n"
    [System.IO.File]::WriteAllText($tmpPhp, $phpCode, (New-Object System.Text.UTF8Encoding($false)))
    try {
        Log "Сброс пароля для пользователя '$Login' (локальная БД)..."
        $out = & $PhpExe $tmpPhp 2>&1
        $code = $LASTEXITCODE
        $out | ForEach-Object { Log "$_" }
        if ($code -ne 0) { throw "Сброс пароля завершился с кодом $code" }
        Log "Готово. Теперь можно войти в /bitrix/admin/"
    } finally {
        Remove-Item -LiteralPath $tmpPhp -Force -ErrorAction SilentlyContinue
    }
}
switch ($Action) {
    'status'       { Do-Status }
    'check'        { Do-Diagnose }
    'diagnose'     { Do-Diagnose }
    'init'         { if (!(Test-Runtime)) { exit 1 }; Init-MySql; Log "Init готов." }
    'patch-config' { Patch-Config }
    'import-db'    { if (!(Test-Runtime)) { exit 1 }; Start-MySql; Import-Db }
    'start' {
        if (!(Test-Runtime)) { exit 1 }
        Start-MySql
        Import-Db
        Patch-Config
        Start-PhpServer
        if (Wait-HttpReady $SiteUrl 20 500) { Log "HTTP проверка: сайт отвечает." } else { Log "Предупреждение: сайт ещё не отвечает по HTTP. Проверьте logs\php.err.log и logs\mysql.err.log" }
        Do-Status
        Log "Готово. Откройте $SiteUrl"
    }
    'stop' { Stop-PhpServer; Stop-MySql; Log "Остановлено." }
    'open' { Start-Process $SiteUrl }
    'open-admin' { Start-Process ($SiteUrl.TrimEnd('/') + '/bitrix/admin/') }
    'reset-password' { if (!(Test-Runtime)) { exit 1 }; Do-Reset-Password }
    'reset-import' { Do-Reset-Import }
    'clear-logs' { Do-Clear-Logs }
}

# Лаунчер локального запуска бэкапа arliupak.ru / похожих Bitrix-бэкапов
# Запуск: powershell -ExecutionPolicy Bypass -File launcher.ps1 -Action start

param(
    [ValidateSet('status','init','start','stop','import-db','patch-config','open','open-admin','reset-password')]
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
    $running = Get-Process -Name mysqld -ErrorAction SilentlyContinue
    if ($running) { Log "mysqld уже запущен (PID $($running.Id -join ','))"; return }
    Init-MySql
    Log "Запуск MySQL..."
    $args = @("--datadir=$(Get-ShortPathSafe $MysqlData)","--basedir=$(Get-ShortPathSafe $MysqlDir)","--port=$DbPort","--bind-address=$DbHost","--character-set-server=utf8mb4","--collation-server=utf8mb4_unicode_ci","--console")
    $proc = Start-Process -FilePath $MysqldExe -ArgumentList $args -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $LogDir 'mysql.err.log')
    Set-Content -LiteralPath $MysqlPidFile -Value $proc.Id -Encoding ASCII
    Start-Sleep -Seconds 3
    Log "MySQL запущен (PID $($proc.Id))."
}

function Stop-MySql {
    if (Test-Path -LiteralPath $MysqlAdmin) {
        try { & $MysqlAdmin "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "shutdown" 2>&1 | ForEach-Object { Log "$_" }; Log "Команда shutdown отправлена."; Start-Sleep -Seconds 2; return } catch { Log "mysqladmin shutdown не сработал: $_" }
    }
    foreach ($p in Get-Process -Name mysqld -ErrorAction SilentlyContinue) {
        try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; Log "Остановлен mysqld PID $($p.Id)" } catch {}
    }
}

function Invoke-MySql([string]$sql) {
    & $MysqlExe "-u$DbUser" "--host=$DbHost" "--port=$DbPort" "-e" $sql 2>&1 | ForEach-Object { Log "$_" }
    if ($LASTEXITCODE -ne 0) { throw "mysql вернул код $LASTEXITCODE" }
}

function Import-Db {
    if (Test-Path -LiteralPath $ImportMarker) { Log "БД уже помечена как импортированная ($ImportMarker). Для повторного импорта удалите этот файл."; return }
    Log "Создание БД $DbName..."
    Invoke-MySql "CREATE DATABASE IF NOT EXISTS $DbName CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"

    $tmpSql = Join-Path $LogDir "import_tmp.sql"
    if (Test-Path -LiteralPath $tmpSql) { Remove-Item -LiteralPath $tmpSql -Force -ErrorAction SilentlyContinue }

    Log "Распаковка дампа во временный SQL (быстрый режим)..."
    $gzStream = [System.IO.File]::OpenRead($DbDumpGz)
    try {
        $deflate = New-Object System.IO.Compression.GZipStream($gzStream, [System.IO.Compression.CompressionMode]::Decompress)
        $out = [System.IO.File]::Open($tmpSql, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
        try { $deflate.CopyTo($out) } finally { $out.Dispose(); $deflate.Dispose() }
    } finally { $gzStream.Dispose() }

    Log "Импорт дампа в MySQL (быстрый режим)..."
    $errFile = Join-Path $LogDir "mysql_import.err.log"
    if (Test-Path -LiteralPath $errFile) { Remove-Item -LiteralPath $errFile -Force -ErrorAction SilentlyContinue }
    $args = "-u$DbUser --host=$DbHost --port=$DbPort --default-character-set=utf8mb4 $DbName"
    $proc = Start-Process -FilePath $MysqlExe -ArgumentList $args -RedirectStandardInput $tmpSql -RedirectStandardError $errFile -NoNewWindow -PassThru -Wait
    if ($proc.ExitCode -ne 0) {
        $err = ""; if (Test-Path -LiteralPath $errFile) { $err = Get-Content -LiteralPath $errFile -Raw -ErrorAction SilentlyContinue }
        throw "Импорт завершился с кодом $($proc.ExitCode): $err"
    }
    $err2 = ""; if (Test-Path -LiteralPath $errFile) { $err2 = Get-Content -LiteralPath $errFile -Raw -ErrorAction SilentlyContinue }
    if ($err2) { Log "mysql stderr: $err2" }

    Remove-Item -LiteralPath $tmpSql -Force -ErrorAction SilentlyContinue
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
    $existing = Get-Process -Name php -ErrorAction SilentlyContinue
    if ($existing) { Log "PHP уже запущен (PID $($existing.Id -join ','))." }
    Ensure-Router
    Log "Запуск PHP сервера на $SiteUrl ..."
    Log "ВНИМАНИЕ: php -S не полностью совместим с .htaccess Bitrix. Для полного режима лучше Apache/Nginx."
    $argList = @('-S', "$LocalHost`:$LocalPort", '-t', $SiteDir, $RouterPhp)
    $proc = Start-Process -FilePath $PhpExe -ArgumentList $argList -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $LogDir 'php.err.log')
    Set-Content -LiteralPath $PhpPidFile -Value $proc.Id -Encoding ASCII
    Start-Sleep -Seconds 1
    Log "PHP сервер запущен (PID $($proc.Id)). URL: $SiteUrl"
}

function Stop-PhpServer {
    foreach ($p in Get-Process -Name php -ErrorAction SilentlyContinue) {
        try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; Log "Остановлен PHP PID $($p.Id)" } catch {}
    }
}

function Do-Status {
    Log "=== Статус ==="
    Log "SiteDir: $SiteDir"
    Log "DbDump:  $DbDumpGz"
    Log "PHP exe:    $(if (Test-Path -LiteralPath $PhpExe) { 'OK' } else { 'НЕТ' })"
    Log "MySQL exe:  $(if (Test-Path -LiteralPath $MysqldExe) { 'OK' } else { 'НЕТ' })"
    $mysqld = Get-Process -Name mysqld -ErrorAction SilentlyContinue
    Log "mysqld:     $(if ($mysqld) { 'запущен' } else { 'не запущен' })"
    $php = Get-Process -Name php -ErrorAction SilentlyContinue
    Log "php:        $(if ($php) { 'запущен' } else { 'не запущен' })"
    Log "Импорт БД:  $(if (Test-Path -LiteralPath $ImportMarker) { 'выполнен' } else { 'не выполнялся' })"
    Log "URL: $SiteUrl"
}

function Do-Reset-Password {
    if (!(Test-Path -LiteralPath $PhpExe)) { throw "PHP не найден: $PhpExe" }
    if (!(Test-Path -LiteralPath $SiteDir)) { throw "Не найдена папка сайта: $SiteDir" }
    if (-not $Login) { throw "Не указан логин." }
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
    'init'         { if (!(Test-Runtime)) { exit 1 }; Init-MySql; Log "Init готов." }
    'patch-config' { Patch-Config }
    'import-db'    { if (!(Test-Runtime)) { exit 1 }; Start-MySql; Import-Db }
    'start' {
        if (!(Test-Runtime)) { exit 1 }
        Start-MySql
        Import-Db
        Patch-Config
        Start-PhpServer
        Do-Status
        Log "Готово. Откройте $SiteUrl"
    }
    'stop' { Stop-PhpServer; Stop-MySql; Log "Остановлено." }
    'open' { Start-Process $SiteUrl }
    'open-admin' { Start-Process ($SiteUrl.TrimEnd('/') + '/bitrix/admin/') }
    'reset-password' { if (!(Test-Runtime)) { exit 1 }; Do-Reset-Password }
}

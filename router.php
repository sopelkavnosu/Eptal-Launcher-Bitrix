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
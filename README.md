# EptalLauncher for Bitrix (v0.35)

**RU:** Специальный лаунчер для 1C-Bitrix, который позволяет открыть и запустить сайт локально на компьютере из бэкапа — быстро и без лишних заморочек.  
**EN:** A dedicated launcher for 1C-Bitrix that lets you open and run a website locally on your computer from a backup — quickly and without hassle.

![EptalLauncher screenshot](screenshot.png)

---

## Русский

### Что это за программа
**EptalLauncher** — это portable Windows-приложение (GUI) для локального запуска сайта на 1C-Bitrix из резервной копии. Программа объединяет запуск окружения, подготовку базы данных и настройку подключения сайта в одном интерфейсе.

### Для чего она нужна
- Поднять локальную копию Bitrix-сайта из бэкапа на своём ПК.
- Посмотреть сайт локально без развёртывания полноценного серверного окружения вручную.
- Протестировать доработки/вёрстку/контент до публикации.
- Временно восстановить доступ к админке в локальной копии.
- Показать сайт локально (демо/презентация).

### Что она умеет и что может
- Запускает локальный Bitrix-сайт в несколько кликов (WinForms GUI, не bat).
- Проверяет окружение перед запуском: PHP, MySQL, папку сайта, дамп БД.
- Запускает локальный **MySQL/MariaDB** из папки `runtime\`.
- Запускает локальный **PHP built-in web server** (`php -S`) с роутером `router.php`.
- Импортирует дамп базы данных при первом запуске (поддерживается ручной импорт).
- Патчит конфигурацию Bitrix под локальную БД (`bitrix/.settings.php` и при наличии `bitrix/php_interface/dbconn.php`), создавая резервные копии `*.bak_local`.
- Открывает сайт в браузере.
- Открывает админ-панель Bitrix (`/bitrix/admin/`).
- Сбрасывает пароль пользователя Bitrix в локальной базе (только для локальной копии).
- Останавливает запущенные процессы PHP/MySQL.
- Показывает индикатор состояния сайта.
- Пишет логи и даёт быстрый доступ к папке лаунчера/логам.

### Что запускает
- `mysqld.exe` — локальный сервер MySQL/MariaDB.
- `php.exe -S` — локальный встроенный PHP-веб-сервер.
- Браузер — для открытия сайта/админки (по кнопке).

### Настройки
- Ручная настройка путей: сайт, дамп, PHP, MySQL, data dir.
- Автопоиск/очистка путей.
- Порты и параметры БД: host/port/name/user/password.
- Имя локальной БД по умолчанию: `site_local`.
- Защита от второго запуска (single-instance).
- Подсказки «?», встроенное руководство.
- Интерфейс RU/EN.

### Состав
- `EptalLauncher.exe` — GUI-приложение
- `EptalLauncher.cs` — исходный код GUI
- `launcher.ps1` — логика запуска/импорта/патча
- `router.php` — роутер для встроенного PHP-сервера
- `config.ini` — конфигурация
- `app.ico` — иконка
- `LICENSE` — MIT

### Быстрый старт
1. Положите папку лаунчера рядом с папкой сайта/бэкапом (или укажите пути вручную).
2. Запустите `EptalLauncher.exe`.
3. Откройте «Настройки» и проверьте пути.
4. Нажмите «Проверить», затем «Запустить сайт».
5. Когда индикатор станет зелёным — нажмите «Открыть в браузере».

### Безопасность
- Не устанавливает службы Windows и не пишет в реестр.
- Перед изменением конфигов Bitrix создаёт backup (`*.bak_local`).
- Сброс пароля влияет только на локальную копию.

### Ограничения
- Для локальной копии сайта, не для production.
- Нужны файлы сайта, дамп БД и runtime (PHP/MySQL).
- Встроенный PHP-сервер удобен для локального просмотра; полный режим Bitrix может требовать Apache/Nginx.

---

## English

### What this program is
**EptalLauncher** is a portable Windows GUI application for running a local 1C-Bitrix website from a backup. It combines environment startup, database preparation, and site connection setup in one interface.

### What it is for
- Run a local Bitrix site copy from a backup on your PC.
- View the site locally without manual server setup.
- Test changes/layout/content before publishing.
- Restore admin access in a local copy.
- Demo the site locally.

### What it can do
- Starts a local Bitrix site in a few clicks (WinForms GUI).
- Checks environment before launch: PHP, MySQL, site folder, DB dump.
- Starts local **MySQL/MariaDB** from `runtime\`.
- Starts local **PHP built-in web server** (`php -S`) with `router.php`.
- Imports DB dump on first run (manual import available).
- Patches Bitrix DB config for local use (`bitrix/.settings.php` and `bitrix/php_interface/dbconn.php` when present), creating `*.bak_local` backups.
- Opens site and Bitrix admin panel (`/bitrix/admin/`) in browser.
- Resets a Bitrix user password in the local database (local copy only).
- Stops PHP/MySQL processes.
- Shows site status indicator.
- Writes logs and provides quick access to launcher/logs.

### What it launches
- `mysqld.exe` — local MySQL/MariaDB server.
- `php.exe -S` — local built-in PHP web server.
- Browser — to open site/admin panel (by button).

### Settings
- Manual paths: site, dump, PHP, MySQL, data dir.
- Auto-detect/clear paths.
- DB/port settings: host/port/name/user/password.
- Default local DB name: `site_local`.
- Single-instance protection.
- "?" hints, built-in guide.
- RU/EN interface.

### Package contents
- `EptalLauncher.exe` — GUI app
- `EptalLauncher.cs` — GUI source code
- `launcher.ps1` — start/import/patch logic
- `router.php` — router for built-in PHP server
- `config.ini` — configuration
- `app.ico` — icon
- `LICENSE` — MIT

### Quick start
1. Place the launcher folder next to the site/backup folder (or set paths manually).
2. Run `EptalLauncher.exe`.
3. Open Settings and check paths.
4. Click Check, then Start site.
5. When the indicator turns green, click Open in browser.

### Safety
- Does not install Windows services and does not write to registry.
- Creates backups before Bitrix config changes (`*.bak_local`).
- Password reset affects local copy only.

### Limitations
- Intended for local website copies, not for production.
- Requires website files, DB dump, and runtime (PHP/MySQL).
- Built-in PHP server is convenient for local viewing; full Bitrix mode may require Apache/Nginx.

# EptalLauncher for Bitrix (v0.35)

**RU:** Специальный лаунчер для Bitrix, чтобы открывать сайт локально на компьютере — быстро и без лишних заморочек.  
**EN:** A dedicated launcher for Bitrix to open a website locally on your computer — quickly and without hassle.

---

## Русский

### Для чего предназначен
EptalLauncher — portable-лаунчер для Windows, который помогает быстро поднять локальную копию сайта на 1C-Bitrix из резервной копии (файлы сайта + дамп базы данных). Подходит для локального просмотра, тестирования, доработки и демонстрации сайта без установки в систему.

### Что умеет
- Запускает локальный Bitrix-сайт в несколько кликов (GUI, WinForms).
- Проверяет окружение перед запуском (PHP/MySQL, папка сайта, дамп БД).
- Запускает MySQL и PHP из локальной папки `runtime\`.
- Импортирует дамп БД при первом запуске (есть ручной импорт).
- Патчит конфигурацию Bitrix для локальной БД (`.settings.php` / `dbconn.php`) с созданием backup (`*.bak_local`).
- Открывает сайт и админ-панель Bitrix (`/bitrix/admin/`) в браузере.
- Сбрасывает пароль пользователя Bitrix в локальной базе (для локальной копии).
- Останавливает процессы PHP/MySQL.
- Показывает индикатор состояния сайта.
- Ведёт логи и даёт быстрый доступ к папке лаунчера/логам.

### Настройки и удобство
- Настройки с подсказками по полям.
- Ручная настройка путей + автопоиск/очистка.
- Порты и параметры БД (хост, порт, имя БД, пользователь, пароль).
- Имя локальной БД по умолчанию: `site_local`.
- Защита от второго запуска (single-instance).
- Кнопки «?», встроенное руководство.
- Интерфейс RU/EN.
- Тёмный интерфейс, скруглённые кнопки.

### Состав
- `EptalLauncher.exe` — GUI-приложение
- `EptalLauncher.cs` — исходный код GUI
- `launcher.ps1` — логика запуска/импорта/патча
- `router.php` — роутер для встроенного PHP-сервера
- `config.ini` — конфигурация
- `app.ico` — иконка

### Быстрый старт
1. Положите папку лаунчера рядом с папкой сайта/бэкапом (или укажите пути вручную в настройках).
2. Запустите `EptalLauncher.exe`.
3. Откройте «Настройки» и проверьте пути.
4. Нажмите «Проверить», затем «Запустить сайт».
5. Когда индикатор станет зелёным — нажмите «Открыть в браузере».

### Безопасность
- Не устанавливает службы и не пишет в реестр Windows.
- Изменения конфига Bitrix делаются с backup (`*.bak_local`).
- Сброс пароля влияет только на локальную копию.

### Ограничения
- Предназначен для локальной работы с копией сайта, не для production.
- Нужны файлы сайта, дамп БД и runtime (PHP/MySQL).
- Встроенный PHP-сервер удобен для локального просмотра; полный режим Bitrix может требовать Apache/Nginx.

---

## English

### Purpose
EptalLauncher is a portable Windows launcher that helps you quickly run a local copy of a 1C-Bitrix website from a backup (website files + database dump). It is designed for local viewing, testing, development, and demos without system installation.

### Features
- Starts a local Bitrix site in a few clicks (GUI, WinForms).
- Checks environment before launch (PHP/MySQL, site folder, DB dump).
- Starts MySQL and PHP from local `runtime\` folder.
- Imports DB dump on first run (manual import available).
- Patches Bitrix DB config for local use (`.settings.php` / `dbconn.php`) with backup (`*.bak_local`).
- Opens the site and Bitrix admin panel (`/bitrix/admin/`) in browser.
- Resets a Bitrix user password in the local database (local copy only).
- Stops PHP/MySQL processes.
- Shows site status indicator.
- Writes logs and provides quick access to launcher/logs folder.

### Settings & usability
- Settings with hints for each field.
- Manual paths + auto-detect/clear.
- DB/port settings (host, port, DB name, user, password).
- Default local DB name: `site_local`.
- Single-instance protection.
- "?" hints and built-in guide.
- RU/EN interface.
- Dark UI, rounded buttons.

### Package contents
- `EptalLauncher.exe` — GUI app
- `EptalLauncher.cs` — GUI source code
- `launcher.ps1` — start/import/patch logic
- `router.php` — router for built-in PHP server
- `config.ini` — configuration
- `app.ico` — icon

### Quick start
1. Place the launcher folder next to the site/backup folder (or set paths manually in settings).
2. Run `EptalLauncher.exe`.
3. Open Settings and check paths.
4. Click Check, then Start site.
5. When the indicator turns green, click Open in browser.

### Safety
- Does not install Windows services and does not write to registry.
- Bitrix config changes are made with backups (`*.bak_local`).
- Password reset affects local copy only.

### Limitations
- Intended for local website copies, not for production.
- Requires website files, DB dump, and runtime (PHP/MySQL).
- Built-in PHP server is convenient for local viewing; full Bitrix mode may require Apache/Nginx.

# EptalLauncher for Bitrix (v0.35)

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/Русская_версия-84A6C6?style=for-the-badge" alt="Русская версия"></a>
  <a href="README_EN.md"><img src="https://img.shields.io/badge/English_version-2A2F36?style=for-the-badge" alt="English version"></a>
</p>

**A dedicated launcher for 1C-Bitrix that lets you open and run a website locally on your computer from a backup — quickly and without hassle.**

[Русская версия](README.md)

![EptalLauncher screenshot](screenshot_en.png)

---

## What this program is
**EptalLauncher** is a portable Windows GUI application for running a local 1C-Bitrix website from a backup. It combines environment startup, database preparation, and site connection setup in one interface.

## What it is for
- Run a local Bitrix site copy from a backup on your PC.
- View the site locally without manual server setup.
- Test changes/layout/content before publishing.
- Restore admin access in a local copy.
- Demo the site locally.

## What it can do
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

## What it launches
- `mysqld.exe` — local MySQL/MariaDB server.
- `php.exe -S` — local built-in PHP web server.
- Browser — to open site/admin panel (by button).

## Settings
- Manual paths: site, dump, PHP, MySQL, data dir.
- Auto-detect/clear paths.
- DB/port settings: host/port/name/user/password.
- Default local DB name: `site_local`.
- Single-instance protection.
- "?" hints, built-in guide.
- RU/EN interface.

## Package contents
- `EptalLauncher.exe` — GUI app
- `EptalLauncher.cs` — GUI source code
- `launcher.ps1` — start/import/patch logic
- `router.php` — router for built-in PHP server
- `config.ini` — configuration
- `app.ico` — icon
- `LICENSE` — MIT

## How to use

### 1. Preparation
- Place `EptalLauncher` next to the site folder and DB dump (or keep them anywhere you prefer).
- Download portable runtime (no installation) and unpack into the launcher folder:

#### PHP (portable ZIP)
- Download page: https://windows.php.net/download/
- Choose: **PHP 8.2.x, VS16 x64 Non Thread Safe, Zip** (example). Different sites/backups may require a specific PHP 8.x version (8.1/8.2/8.3) — choose the version required by your Bitrix; in some cases the latest version is needed.
- Unpack to: `runtime\php\`
- Check: `runtime\php\php.exe` must exist

#### MariaDB (portable ZIP)
- Download page: https://mariadb.org/download/
- Choose: **MariaDB 10.11 LTS, Windows x64, ZIP** (pick a version compatible with your backup/site).
- Unpack to: `runtime\mysql\`
- Check: `runtime\mysql\bin\mysqld.exe`, `mysql.exe`, `mysqladmin.exe` must exist

> Important: different sites/backups may require different PHP/MySQL(MariaDB) versions. If the site does not start, verify version compatibility.
### 2. First launch
1. Run `EptalLauncher.exe`.
2. Open **Settings**.
3. Set paths:
   - **SiteDir** — website folder (where `index.php` and `bitrix` are located).
   - **DbDump** — dump file (`.sql` or `.sql.gz`).
   - Set PHP/MySQL paths and DB settings if needed.
4. Click **Save**.

### 3. Check
- Click **Check** — the launcher will show what is found and what is missing.

### 4. Start the site
1. Click **Start site**.
2. The launcher will start MySQL, import DB on first run, patch Bitrix config, and start PHP.
3. Wait for the green status indicator.
4. Click **Open in browser**.

### 5. Admin panel
- Click **Open admin panel** (`/bitrix/admin/`).
- If the password is unknown, use **Reset password** (works for the local copy when MySQL is running).

### 6. Stop
- Click **Stop** to terminate PHP/MySQL processes.

### 7. Troubleshooting
- **Blank page** — enable `short_open_tag=On` in `runtime\php\php.ini` and restart.
- **Port 8080 is busy** — change `LocalPort` in settings.
- **DB connection error** — make sure MySQL is running and DB settings are correct.
- **Need to re-import DB** — delete `.db_imported` in the launcher folder and run import again.
- **Broken DB after interrupted import** — stop site, rename/delete `runtime\mysql-data`, then start again.

## Safety
- Does not install Windows services and does not write to registry.
- Creates backups before Bitrix config changes (`*.bak_local`).
- Password reset affects local copy only.

## Author
- Developer: [sopelkavnosu](https://github.com/sopelkavnosu)

If you use this project, please keep the author credit and the MIT license notice.

## Limitations
- Intended for local website copies, not for production.
- Requires website files, DB dump, and runtime (PHP/MySQL).
- Built-in PHP server is convenient for local viewing; full Bitrix mode may require Apache/Nginx.

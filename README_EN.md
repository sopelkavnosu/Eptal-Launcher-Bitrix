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

## Quick start
1. Place the launcher folder next to the site/backup folder (or set paths manually).
2. Run `EptalLauncher.exe`.
3. Open Settings and check paths.
4. Click Check, then Start site.
5. When the indicator turns green, click Open in browser.

## Safety
- Does not install Windows services and does not write to registry.
- Creates backups before Bitrix config changes (`*.bak_local`).
- Password reset affects local copy only.

## Limitations
- Intended for local website copies, not for production.
- Requires website files, DB dump, and runtime (PHP/MySQL).
- Built-in PHP server is convenient for local viewing; full Bitrix mode may require Apache/Nginx.

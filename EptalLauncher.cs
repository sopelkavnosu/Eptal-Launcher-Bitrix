// Eptal Local Launcher - GUI для локального запуска бэкапа Bitrix-сайта
// Компиляция: C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:EptalLauncher.exe EptalLauncher.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace EptalLauncher
{
    class MainForm : Form
    {
        TextBox logBox;
        Label statusLabel;
        Label runStateLabel;
        Label sideTitle;
        Label logLabel;
        Label runHintLabel;
        Label langHintLabel;
        Label siteDetectLabel;
        Panel siteDetectDot;
        Panel runDot;
        string baseDir;
        string ps1Path;
        string configPath;
        Dictionary<string, string> cfg;
        bool siteRunning = false;
        string lang = "RU";
        RoundedButton langBtn;
        List<ActionRow> rows = new List<ActionRow>();

        Color bg = Color.FromArgb(32, 34, 37);
        Color panelBg = Color.FromArgb(45, 47, 51);
        Color panel2 = Color.FromArgb(58, 60, 66);
        Color text = Color.FromArgb(235, 235, 235);
        Color textDim = Color.FromArgb(170, 170, 170);
        Color accent = Color.FromArgb(88, 101, 242);
        Color red = Color.FromArgb(231, 76, 60);
        Color green = Color.FromArgb(46, 204, 113);

        public MainForm()
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            ps1Path = Path.Combine(baseDir, "launcher.ps1");
            configPath = Path.Combine(baseDir, "config.ini");
            cfg = Config.Load(configPath);
            lang = (Config.Get(cfg, "Lang") ?? "RU").ToUpper() == "EN" ? "EN" : "RU";

            Text = "Eptal Local Launcher";
            Width = 1180;
            Height = 1060;
            MinimumSize = new Size(980, 900);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = bg;
            ForeColor = text;
            try { string ico = Path.Combine(baseDir, "app.ico"); if (File.Exists(ico)) this.Icon = new Icon(ico); } catch { }

            var header = new Panel(); header.Dock = DockStyle.Top; header.Height = 84; header.BackColor = panelBg;

            var title = new Label(); title.Name = "title"; title.Text = T("title"); title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            title.ForeColor = text; title.AutoSize = true; title.Location = new Point(16, 12); header.Controls.Add(title);

            statusLabel = new Label(); statusLabel.Text = T("status_ready"); statusLabel.AutoSize = true; statusLabel.ForeColor = textDim;
            statusLabel.Location = new Point(18, 48); header.Controls.Add(statusLabel);

            // Индикатор состояния сайта (красный/зелёный)
            runDot = new Panel(); runDot.Size = new Size(14, 14); runDot.Location = new Point(600, 18); runDot.BackColor = red; header.Controls.Add(runDot);
            runStateLabel = new Label(); runStateLabel.Text = T("site_stopped"); runStateLabel.AutoSize = true; runStateLabel.ForeColor = Color.FromArgb(255, 150, 140);
            runStateLabel.Location = new Point(622, 15); header.Controls.Add(runStateLabel);
            runHintLabel = new Label(); runHintLabel.Name = "runHint"; runHintLabel.Text = T("run_hint"); runHintLabel.AutoSize = true; runHintLabel.ForeColor = Color.FromArgb(130, 130, 130);
            runHintLabel.Location = new Point(600, 48); header.Controls.Add(runHintLabel);

            // Индикатор автоопределения папки сайта
            siteDetectDot = new Panel(); siteDetectDot.Size = new Size(12, 12); siteDetectDot.Location = new Point(820, 18); siteDetectDot.BackColor = red; header.Controls.Add(siteDetectDot);
            siteDetectLabel = new Label(); siteDetectLabel.AutoSize = true; siteDetectLabel.ForeColor = Color.FromArgb(255,150,140); siteDetectLabel.Location = new Point(838, 15);
            siteDetectLabel.Text = (lang=="EN" ? "Site: not detected" : "Сайт: не найден"); header.Controls.Add(siteDetectLabel);

            // Переключатель языка
            langBtn = new RoundedButton(); langBtn.Text = (lang == "RU" ? "EN" : "RU"); langBtn.Width = 54; langBtn.Height = 34; langBtn.Location = new Point(1060, 14);
            langBtn.Font = new Font("Segoe UI", 9F, FontStyle.Bold); langBtn.Cursor = Cursors.Hand;
            langBtn.ButtonColor = panel2; langBtn.HoverColor = Color.FromArgb(75, 78, 86); langBtn.TextColor = Color.White; langBtn.Radius = 10; langBtn.CenterText = true;
            langBtn.Click += delegate { ToggleLang(); }; header.Controls.Add(langBtn);
            langHintLabel = new Label(); langHintLabel.Name = "langHint"; langHintLabel.Text = T("lang_hint"); langHintLabel.AutoSize = true; langHintLabel.ForeColor = Color.FromArgb(130,130,130);
            langHintLabel.Location = new Point(1005, 52); header.Controls.Add(langHintLabel);

            // Переставляем правые элементы при изменении размера окна
            header.Resize += delegate {
                int right = header.ClientSize.Width;
                langBtn.Location = new Point(right - 80, 14);
                langHintLabel.Location = new Point(right - 140, 52);
                runDot.Location = new Point(right - 560, 18);
                runStateLabel.Location = new Point(right - 538, 15);
                runHintLabel.Location = new Point(right - 560, 48);
                siteDetectDot.Location = new Point(right - 330, 18);
                siteDetectLabel.Location = new Point(right - 312, 15);
            };

            var sidebar = new Panel(); sidebar.Dock = DockStyle.Left; sidebar.Width = 320; sidebar.BackColor = panelBg; sidebar.Padding = new Padding(10, 10, 10, 10);
            sideTitle = new Label(); sideTitle.Text = T("actions"); sideTitle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold); sideTitle.ForeColor = textDim; sideTitle.AutoSize = true; sideTitle.Location = new Point(14, 10); sidebar.Controls.Add(sideTitle);

            var btnPanel = new FlowLayoutPanel(); btnPanel.Location = new Point(8, 36); btnPanel.Size = new Size(300, 940); btnPanel.FlowDirection = FlowDirection.TopDown;
            btnPanel.WrapContents = false; btnPanel.AutoScroll = true; btnPanel.BackColor = panelBg; btnPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;

            AddRow(btnPanel, "status", "btn_status", true, delegate { RunAction("status"); });
            AddRow(btnPanel, "start", "btn_start", true, delegate { RunAction("start"); });
            AddRow(btnPanel, "stop", "btn_stop", false, delegate { RunAction("stop"); });
            AddRow(btnPanel, "open", "btn_open", false, delegate { RunAction("open"); });
            btnPanel.Controls.Add(MakeSpacer());
            AddRow(btnPanel, "diagnose", "btn_diagnose", false, delegate { RunAction("check"); });
            AddRow(btnPanel, "import", "btn_import", false, delegate { RunAction("import-db"); });
            AddRow(btnPanel, "reset_import", "btn_reset_import", false, delegate { ConfirmAndRun(T("btn_reset_import"), T("help_reset_import"), "reset-import"); });
            AddRow(btnPanel, "patch", "btn_patch", false, delegate { RunAction("patch-config"); });
            btnPanel.Controls.Add(MakeSpacer());
            AddRow(btnPanel, "reset_pw", "btn_reset_pw", false, delegate { OpenResetPassword(); });
            AddRow(btnPanel, "admin", "btn_admin", false, delegate { RunAction("open-admin"); });
            btnPanel.Controls.Add(MakeSpacer());
            AddRow(btnPanel, "settings", "btn_settings", false, delegate { OpenSettings(); });
            AddRow(btnPanel, "guide", "btn_guide", false, delegate { OpenGuide(); });
            btnPanel.Controls.Add(MakeSpacer());
            AddRow(btnPanel, "open_config", "btn_open_config", false, delegate { OpenConfigFile(); });
            AddRow(btnPanel, "open_phpini", "btn_open_phpini", false, delegate { OpenPhpIni(); });
            AddRow(btnPanel, "folder", "btn_folder", false, delegate { OpenPath(baseDir); });
            AddRow(btnPanel, "logs", "btn_logs", false, delegate { OpenPath(Path.Combine(baseDir, "logs")); });
            AddRow(btnPanel, "clear_logs", "btn_clear_logs", false, delegate { ConfirmAndRun(T("btn_clear_logs"), T("help_clear_logs"), "clear-logs"); });
            sidebar.Controls.Add(btnPanel);

            var center = new Panel(); center.Dock = DockStyle.Fill; center.Padding = new Padding(12, 12, 12, 12); center.BackColor = bg;
            logLabel = new Label(); logLabel.Text = T("log"); logLabel.Dock = DockStyle.Top; logLabel.Height = 28; logLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold); logLabel.ForeColor = textDim;
            logBox = new TextBox(); logBox.Multiline = true; logBox.ScrollBars = ScrollBars.Both; logBox.WordWrap = false; logBox.ReadOnly = true; logBox.Dock = DockStyle.Fill;
            logBox.Font = new Font("Consolas", 9.5F); logBox.BackColor = Color.FromArgb(24, 25, 28); logBox.ForeColor = Color.FromArgb(220, 220, 220); logBox.BorderStyle = BorderStyle.FixedSingle;
            center.Controls.Add(logBox); center.Controls.Add(logLabel);

            Controls.Add(center); Controls.Add(sidebar); Controls.Add(header);

            Append(T("ready"));
            Append(T("script") + ": " + ps1Path);
            Append(File.Exists(configPath) ? T("config_loaded") : T("config_missing"));
            ApplyLang();
        }

        class ActionRow { public string Key; public RoundedButton Main; public RoundedButton Help; }

        void AddRow(FlowLayoutPanel panel, string key, string labelKey, bool primary, EventHandler onClick)
        {
            var row = new Panel(); row.Width = 280; row.Height = 44; row.Margin = new Padding(0, 0, 0, 6); row.BackColor = panelBg;
            var b = new RoundedButton(); b.Text = T(labelKey); b.Width = 238; b.Height = 40; b.Location = new Point(0, 0);
            b.Font = new Font("Segoe UI", 9.5F, primary ? FontStyle.Bold : FontStyle.Regular); b.Cursor = Cursors.Hand;
            b.ButtonColor = primary ? accent : panel2; b.HoverColor = primary ? Color.FromArgb(108, 121, 255) : Color.FromArgb(75, 78, 86);
            b.TextColor = Color.White; b.Radius = 12; b.Click += onClick; row.Controls.Add(b);
            var q = new RoundedButton(); q.Text = "?"; q.Width = 34; q.Height = 40; q.Location = new Point(244, 0);
            q.Font = new Font("Segoe UI", 10F, FontStyle.Bold); q.Cursor = Cursors.Hand; q.ButtonColor = Color.FromArgb(68, 70, 76); q.HoverColor = Color.FromArgb(90, 92, 100);
            q.TextColor = Color.White; q.Radius = 12; q.CenterText = true; q.Click += delegate { ShowHelp(T(labelKey), T("help_" + key)); }; row.Controls.Add(q);
            panel.Controls.Add(row);
            rows.Add(new ActionRow { Key = key, Main = b, Help = q });
        }

        Control MakeSpacer() { var p = new Panel(); p.Height = 8; p.Width = 260; p.BackColor = panelBg; return p; }

        string T(string key) { return Strings.Get(lang, key); }

        void ToggleLang()
        {
            lang = (lang == "RU") ? "EN" : "RU";
            cfg["Lang"] = lang;
            Config.Save(configPath, cfg);
            ApplyLang();
            Append(lang == "EN" ? "Language switched to English." : "Язык переключён на русский.");
        }

        void ApplyLang()
        {
            Control[] t = Controls.Find("title", true); if (t.Length > 0) t[0].Text = T("title");
            statusLabel.Text = siteRunning ? T("ready") : T("status_ready");
            runStateLabel.Text = siteRunning ? T("site_running") : T("site_stopped");
            runStateLabel.ForeColor = siteRunning ? Color.FromArgb(140, 235, 170) : Color.FromArgb(255, 150, 140);
            runDot.BackColor = siteRunning ? green : red;
            runHintLabel.Text = T("run_hint");
            langHintLabel.Text = T("lang_hint");
            sideTitle.Text = T("actions");
            logLabel.Text = T("log");
            langBtn.Text = (lang == "RU" ? "EN" : "RU");
            foreach (var r in rows) r.Main.Text = T("btn_" + r.Key);
            UpdateSiteDetect();
        }

        void ShowHelp(string title, string text)
        {
            var f = new Form();
            f.Text = title;
            f.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            f.StartPosition = FormStartPosition.Manual;
            f.Size = new Size(420, 170);
            f.BackColor = Color.FromArgb(45, 47, 51);
            f.ForeColor = Color.FromArgb(235, 235, 235);
            f.Font = new Font("Segoe UI", 9.5F);
            f.TopMost = true;
            f.ShowInTaskbar = false;
            var tb = new Label();
            tb.Text = text;
            tb.Dock = DockStyle.Fill;
            tb.Padding = new Padding(12);
            tb.AutoSize = false;
            f.Controls.Add(tb);
            // Позиция рядом с курсором
            var p = Cursor.Position;
            var screen = Screen.FromPoint(p).WorkingArea;
            int x = p.X + 10; int y = p.Y + 10;
            if (x + f.Width > screen.Right) x = screen.Right - f.Width - 10;
            if (y + f.Height > screen.Bottom) y = screen.Bottom - f.Height - 10;
            f.Location = new Point(Math.Max(screen.Left, x), Math.Max(screen.Top, y));
            // Закрыть по клику или Escape
            f.KeyPreview = true;
            f.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) f.Close(); };
            tb.Click += delegate { f.Close(); };
            f.Click += delegate { f.Close(); };
            f.Deactivate += delegate { try { f.Close(); } catch { } };
            f.Show(this);
        }

        void SetRunState(bool running, string message)
        {
            siteRunning = running;
            runDot.BackColor = running ? green : red;
            runStateLabel.Text = message;
            runStateLabel.ForeColor = running ? Color.FromArgb(140, 235, 170) : Color.FromArgb(255, 150, 140);
        }

        bool LooksLikeSite(string path)
        {
            try { return !string.IsNullOrEmpty(path) && File.Exists(Path.Combine(path, "index.php")) && Directory.Exists(Path.Combine(path, "bitrix")); }
            catch { return false; }
        }

        void UpdateSiteDetect()
        {
            try {
                string siteDir = Config.Get(cfg, "SiteDir");
                bool ok = LooksLikeSite(siteDir);
                if (siteDetectDot != null) siteDetectDot.BackColor = ok ? green : red;
                if (siteDetectLabel != null)
                {
                    siteDetectLabel.ForeColor = ok ? Color.FromArgb(140, 235, 170) : Color.FromArgb(255, 150, 140);
                    siteDetectLabel.Text = ok ? (lang=="EN" ? "Site: detected" : "Сайт: найден") : (lang=="EN" ? "Site: not detected" : "Сайт: не найден");
                }
            } catch { }
        }

        void Append(string text)
        {
            if (logBox.InvokeRequired) { logBox.Invoke(new Action<string>(Append), text); return; }
            if (text.StartsWith("[")) logBox.AppendText(text + Environment.NewLine);
            else logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine);
        }

        void OpenPath(string path)
        {
            try { if (!Directory.Exists(path) && !File.Exists(path)) Directory.CreateDirectory(path); Process.Start("explorer.exe", "\"" + path + "\""); }
            catch (Exception ex) { Append(T("open_error") + ": " + ex.Message); }
        }

        void SetBusy(bool busy) {
            statusLabel.Text = busy ? T("busy") : T("ready");
            UseWaitCursor = busy;
            foreach (var r in rows) { try { r.Main.Enabled = !busy; } catch { } }
        }

        void RunAction(string action)
        {
            RunActionArgs(action, "", null, null);
        }

        void RunActionArgs(string action, string extraArgs)
        {
            RunActionArgs(action, extraArgs, null, null);
        }

        void RunActionArgs(string action, string extraArgs, string envName, string envValue)
        {
            if (!File.Exists(ps1Path)) { Append("launcher.ps1 not found: " + ps1Path); return; }
            SetBusy(true); Append("=== " + action + " ===");
            var psi = new ProcessStartInfo();
            psi.FileName = "powershell.exe";
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + ps1Path + "\" -Action " + action + (string.IsNullOrEmpty(extraArgs) ? "" : " " + extraArgs);
            psi.WorkingDirectory = baseDir;
            psi.UseShellExecute = false; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; psi.CreateNoWindow = true;
            psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
            if (!string.IsNullOrEmpty(envName)) psi.EnvironmentVariables[envName] = envValue ?? "";
            try
            {
                var proc = new Process(); proc.StartInfo = psi; proc.EnableRaisingEvents = true;
                proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) Append(e.Data); };
                proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) Append("ERR: " + e.Data); };
                proc.Exited += delegate(object s, EventArgs e)
                {
                    int code = proc.ExitCode;
                    Append(T("exit_code") + ": " + code);
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            SetBusy(false);
                            if (action == "start" && code == 0) SetRunState(true, T("site_running"));
                            if (action == "stop" && code == 0) SetRunState(false, T("site_stopped"));
                            if (action == "start" && code != 0) SetRunState(false, T("site_error"));
                        }));
                    }
                    catch { }
                    proc.Dispose();
                };
                proc.Start(); proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
            }
            catch (Exception ex) { Append(T("start_error") + ": " + ex.Message); SetBusy(false); }
        }

        void OpenResetPassword()
        {
            var f = new Form();
            f.Text = lang=="EN" ? "Reset password (local)" : "Сброс пароля (локально)";
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.StartPosition = FormStartPosition.CenterParent;
            f.Size = new Size(460, 280);
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.BackColor = Color.FromArgb(45,47,51); f.ForeColor = Color.FromArgb(235,235,235);
            f.Font = new Font("Segoe UI", 9.5F);

            var lblLogin = new Label(); lblLogin.Text = lang=="EN"?"Login":"Логин"; lblLogin.Location = new Point(16,18); lblLogin.AutoSize = true;
            var tbLogin = new TextBox(); tbLogin.Text = "admin"; tbLogin.Location = new Point(160,15); tbLogin.Width = 260; tbLogin.BackColor = Color.FromArgb(32,34,37); tbLogin.ForeColor = Color.FromArgb(235,235,235); tbLogin.BorderStyle = BorderStyle.FixedSingle;
            var lblPass = new Label(); lblPass.Text = lang=="EN"?"New password":"Новый пароль"; lblPass.Location = new Point(16,58); lblPass.AutoSize = true;
            var tbPass = new TextBox(); tbPass.Location = new Point(160,55); tbPass.Width = 260; tbPass.UseSystemPasswordChar = true; tbPass.BackColor = Color.FromArgb(32,34,37); tbPass.ForeColor = Color.FromArgb(235,235,235); tbPass.BorderStyle = BorderStyle.FixedSingle;
            var lblPass2 = new Label(); lblPass2.Text = lang=="EN"?"Repeat password":"Повтор пароля"; lblPass2.Location = new Point(16,98); lblPass2.AutoSize = true;
            var tbPass2 = new TextBox(); tbPass2.Location = new Point(160,95); tbPass2.Width = 260; tbPass2.UseSystemPasswordChar = true; tbPass2.BackColor = Color.FromArgb(32,34,37); tbPass2.ForeColor = Color.FromArgb(235,235,235); tbPass2.BorderStyle = BorderStyle.FixedSingle;
            var note = new Label(); note.Text = lang=="EN"?"Changes local DB only. MySQL must be running. Minimum 6-8 characters recommended.":"Меняется только локальная БД. MySQL должен быть запущен. Минимум 6–8 символов."; note.Location = new Point(16,135); note.Size = new Size(400,40); note.ForeColor = Color.FromArgb(170,170,170);

            var btnOk = new Button(); btnOk.Text = lang=="EN"?"Reset":"Сбросить"; btnOk.Location = new Point(150,185); btnOk.Width = 130; btnOk.Height = 34; btnOk.FlatStyle = FlatStyle.Flat; btnOk.BackColor = Color.FromArgb(88,101,242); btnOk.ForeColor = Color.White;
            var btnCancel = new Button(); btnCancel.Text = lang=="EN"?"Cancel":"Отмена"; btnCancel.Location = new Point(290,185); btnCancel.Width = 130; btnCancel.Height = 34; btnCancel.FlatStyle = FlatStyle.Flat; btnCancel.BackColor = Color.FromArgb(70,72,78); btnCancel.ForeColor = Color.White;
            btnCancel.Click += delegate { f.Close(); };
            btnOk.Click += delegate {
                string login = tbLogin.Text.Trim();
                string p1 = tbPass.Text;
                string p2 = tbPass2.Text;
                if (string.IsNullOrEmpty(login)) { DarkMessage.Show(f, "Error", lang=="EN"?"Login is empty.":"Логин пустой."); return; }
                if (string.IsNullOrEmpty(p1)) { DarkMessage.Show(f, "Error", lang=="EN"?"Password is empty.":"Пароль пустой."); return; }
                if (p1 != p2) { DarkMessage.Show(f, "Error", lang=="EN"?"Passwords do not match.":"Пароли не совпадают."); return; }
                string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(p1));
                // Передаём пароль через env, чтобы не светить его в аргументах процесса
                string args = "-Login \"" + login.Replace("\"", "") + "\"";
                f.Close();
                RunActionArgs("reset-password", args, "EPL_PW_B64", b64);
            };

            f.Controls.Add(lblLogin); f.Controls.Add(tbLogin);
            f.Controls.Add(lblPass); f.Controls.Add(tbPass);
            f.Controls.Add(lblPass2); f.Controls.Add(tbPass2);
            f.Controls.Add(note); f.Controls.Add(btnOk); f.Controls.Add(btnCancel);
            f.AcceptButton = btnOk;
            f.ShowDialog(this);
        }

        void ConfirmAndRun(string title, string text, string action)
        {
            var f = new Form();
            f.Text = title;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.StartPosition = FormStartPosition.CenterParent;
            f.Size = new Size(460, 190);
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.BackColor = Color.FromArgb(45,47,51); f.ForeColor = Color.FromArgb(235,235,235);
            f.Font = new Font("Segoe UI", 9.5F);
            var lbl = new Label(); lbl.Text = text; lbl.Dock = DockStyle.Fill; lbl.Padding = new Padding(12);
            var bottom = new FlowLayoutPanel(); bottom.Dock = DockStyle.Bottom; bottom.Height = 52; bottom.Padding = new Padding(10); bottom.BackColor = Color.FromArgb(45,47,51);
            var ok = new Button(); ok.Text = (lang=="EN"?"Run":"Выполнить"); ok.AutoSize = true; ok.FlatStyle = FlatStyle.Flat; ok.BackColor = Color.FromArgb(88,101,242); ok.ForeColor = Color.White;
            var cancel = new Button(); cancel.Text = (lang=="EN"?"Cancel":"Отмена"); cancel.AutoSize = true; cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.FromArgb(70,72,78); cancel.ForeColor = Color.White;
            ok.Click += delegate { f.DialogResult = DialogResult.OK; f.Close(); };
            cancel.Click += delegate { f.DialogResult = DialogResult.Cancel; f.Close(); };
            bottom.Controls.Add(ok); bottom.Controls.Add(cancel);
            f.Controls.Add(lbl); f.Controls.Add(bottom);
            if (f.ShowDialog(this) == DialogResult.OK) RunAction(action);
        }

        void OpenConfigFile()
        {
            try { if (!File.Exists(configPath)) Config.Save(configPath, cfg); Process.Start("notepad.exe", "\"" + configPath + "\""); }
            catch (Exception ex) { Append(T("open_error") + ": " + ex.Message); }
        }

        void OpenPhpIni()
        {
            try {
                string phpExe = Config.Get(cfg, "PhpExe");
                if (string.IsNullOrEmpty(phpExe)) phpExe = Path.Combine(baseDir, "runtime\\php\\php.exe");
                string phpDir = Path.GetDirectoryName(phpExe);
                string ini = Path.Combine(phpDir ?? "", "php.ini");
                if (!File.Exists(ini)) { DarkMessage.Show(this, "php.ini", (lang=="EN"?"php.ini not found: ":"php.ini не найден: ") + ini); return; }
                Process.Start("notepad.exe", "\"" + ini + "\"");
            } catch (Exception ex) { Append(T("open_error") + ": " + ex.Message); }
        }

        void OpenAdvanced()
        {
            var f = new Form();
            f.Text = T("advanced_title");
            f.StartPosition = FormStartPosition.CenterParent;
            f.Size = new Size(540, 720);
            f.MinimumSize = new Size(500, 600);
            f.BackColor = Color.FromArgb(45, 47, 51);
            f.ForeColor = Color.FromArgb(235,235,235);
            f.Font = new Font("Segoe UI", 9.5F);

            var panel = new FlowLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.FlowDirection = FlowDirection.TopDown;
            panel.WrapContents = false;
            panel.AutoScroll = true;
            panel.Padding = new Padding(12);
            panel.BackColor = Color.FromArgb(45,47,51);

            Action<string,string,EventHandler> add = delegate(string key, string labelKey, EventHandler onClick) {
                var row = new Panel(); row.Width = 460; row.Height = 44; row.Margin = new Padding(0,0,0,6); row.BackColor = Color.FromArgb(45,47,51);
                var b = new RoundedButton(); b.Text = T(labelKey); b.Width = 410; b.Height = 40; b.Location = new Point(0,0);
                b.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular); b.Cursor = Cursors.Hand;
                b.ButtonColor = Color.FromArgb(58,60,66); b.HoverColor = Color.FromArgb(75,78,86); b.TextColor = Color.White; b.Radius = 12;
                b.Click += onClick; row.Controls.Add(b);
                var q = new RoundedButton(); q.Text = "?"; q.Width = 34; q.Height = 40; q.Location = new Point(418,0);
                q.Font = new Font("Segoe UI", 10F, FontStyle.Bold); q.Cursor = Cursors.Hand; q.ButtonColor = Color.FromArgb(68,70,76); q.HoverColor = Color.FromArgb(90,92,100);
                q.TextColor = Color.White; q.Radius = 12; q.CenterText = true; q.Click += delegate { ShowHelp(T(labelKey), T("help_" + key)); }; row.Controls.Add(q);
                panel.Controls.Add(row);
            };

            add("status", "btn_status", delegate { RunAction("status"); });
            add("diagnose", "btn_diagnose", delegate { RunAction("check"); });
            add("import", "btn_import", delegate { RunAction("import-db"); });
            add("reset_import", "btn_reset_import", delegate { ConfirmAndRun(T("btn_reset_import"), T("help_reset_import"), "reset-import"); });
            add("patch", "btn_patch", delegate { RunAction("patch-config"); });
            panel.Controls.Add(MakeSpacer());
            add("reset_pw", "btn_reset_pw", delegate { OpenResetPassword(); });
            panel.Controls.Add(MakeSpacer());
            add("open_config", "btn_open_config", delegate { OpenConfigFile(); });
            add("open_phpini", "btn_open_phpini", delegate { OpenPhpIni(); });
            add("folder", "btn_folder", delegate { OpenPath(baseDir); });
            add("logs", "btn_logs", delegate { OpenPath(Path.Combine(baseDir, "logs")); });
            add("clear_logs", "btn_clear_logs", delegate { ConfirmAndRun(T("btn_clear_logs"), T("help_clear_logs"), "clear-logs"); });

            f.Controls.Add(panel);
            f.ShowDialog(this);
        }

        void OpenSettings() { using (var f = new SettingsForm(configPath, cfg, lang, baseDir)) { if (f.ShowDialog(this) == DialogResult.OK) { cfg = Config.Load(configPath); lang = (Config.Get(cfg, "Lang") ?? lang).ToUpper() == "EN" ? "EN" : "RU"; ApplyLang(); UpdateSiteDetect(); Append(T("settings_saved")); } } }
        void OpenGuide() { using (var f = new GuideForm(lang)) { f.ShowDialog(this); } }

        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new System.Threading.Mutex(true, "EptalLocalLauncher_SingleInstance", out created))
            {
                if (!created)
                {
                    // Уже запущен — тихо выходим, второй экземпляр не нужен
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }

    static class Strings
    {
        static Dictionary<string, string> RU = new Dictionary<string, string>();
        static Dictionary<string, string> EN = new Dictionary<string, string>();
        static bool init = false;
        static void Init()
        {
            if (init) return; init = true;
            RU["title"]="От Eptal под Bitrix v0.51"; EN["title"]="By Eptal for Bitrix v0.51";
            RU["status_ready"]="Готово. Откройте «Настройки», затем нажмите «Проверить»."; EN["status_ready"]="Ready. Open Settings, then click Check.";
            RU["site_stopped"]="Сайт не запущен"; EN["site_stopped"]="Site is stopped";
            RU["site_running"]="Сайт запущен — можно открыть в браузере"; EN["site_running"]="Site is running — you can open it in browser";
            RU["site_error"]="Ошибка запуска — смотрите журнал"; EN["site_error"]="Start error — see log";
            RU["run_hint"]="Зелёный — сайт работает, красный — остановлен"; EN["run_hint"]="Green — site is running, red — stopped";
            RU["lang_hint"]="Язык / Language"; EN["lang_hint"]="Language / Язык";
            RU["actions"]="ДЕЙСТВИЯ"; EN["actions"]="ACTIONS";
            RU["log"]="Журнал"; EN["log"]="Log";
            RU["ready"]="Лаунчер готов."; EN["ready"]="Launcher ready.";
            RU["script"]="Скрипт"; EN["script"]="Script";
            RU["config_loaded"]="Загружен config.ini."; EN["config_loaded"]="config.ini loaded.";
            RU["config_missing"]="Конфиг не найден — откройте «Настройки» и сохраните."; EN["config_missing"]="Config not found — open Settings and save.";
            RU["busy"]="Выполняется..."; EN["busy"]="Working...";
            RU["exit_code"]="Завершено. Код выхода"; EN["exit_code"]="Done. Exit code";
            RU["open_error"]="Ошибка открытия"; EN["open_error"]="Open error";
            RU["start_error"]="Ошибка запуска"; EN["start_error"]="Start error";
            RU["settings_saved"]="Настройки сохранены в config.ini."; EN["settings_saved"]="Settings saved to config.ini.";
            RU["btn_status"]="Проверить"; EN["btn_status"]="Check";
            RU["btn_start"]="Запустить сайт"; EN["btn_start"]="Start site";
            RU["btn_stop"]="Остановить"; EN["btn_stop"]="Stop";
            RU["btn_open"]="Открыть в браузере"; EN["btn_open"]="Open in browser";
            RU["btn_import"]="Импорт БД"; EN["btn_import"]="Import DB";
            RU["btn_patch"]="Патч конфигов"; EN["btn_patch"]="Patch configs";
            RU["btn_settings"]="Настройки"; EN["btn_settings"]="Settings";
            RU["btn_guide"]="Руководство"; EN["btn_guide"]="Guide";
            RU["btn_folder"]="Папка лаунчера"; EN["btn_folder"]="Launcher folder";
            RU["btn_logs"]="Логи"; EN["btn_logs"]="Logs";
            RU["btn_reset_pw"]="Сброс пароля"; EN["btn_reset_pw"]="Reset password";
            RU["btn_admin"]="Открыть админку"; EN["btn_admin"]="Open admin panel";
            RU["help_reset_pw"]="Сбрасывает пароль пользователя Bitrix в локальной базе. Нужны запущенный сайт/MySQL. Меняет только локальную копию.";
            EN["help_reset_pw"]="Resets a Bitrix user password in the local database. Site/MySQL must be running. Affects local copy only.";
            RU["help_admin"]="Открывает админ-панель Bitrix (/bitrix/admin/) в браузере.";
            EN["help_admin"]="Opens Bitrix admin panel (/bitrix/admin/) in browser.";
            RU["help_status"]="Проверяет, найдены ли PHP/MySQL, папка сайта и дамп БД. Ничего не запускает."; EN["help_status"]="Checks PHP/MySQL, site folder and DB dump. Does not start anything.";
            RU["help_start"]="Запускает MySQL, импортирует БД (первый раз), патчит конфиги Bitrix и запускает PHP. После зелёного индикатора сайт можно открыть."; EN["help_start"]="Starts MySQL, imports DB (first time), patches Bitrix configs and starts PHP. When indicator turns green, open the site.";
            RU["help_stop"]="Останавливает PHP и MySQL. Файлы и база на диске остаются."; EN["help_stop"]="Stops PHP and MySQL. Files and DB remain on disk.";
            RU["help_open"]="Открывает локальный адрес сайта в обычном браузере."; EN["help_open"]="Opens local site URL in your default browser.";
            RU["help_import"]="Импортирует дамп БД вручную. Обычно делается автоматически при запуске."; EN["help_import"]="Imports DB dump manually. Usually done automatically on start.";
            RU["help_patch"]="Прописывает локальные доступы к БД в .settings.php/dbconn.php. Оригиналы сохраняются как *.bak_local."; EN["help_patch"]="Writes local DB settings into .settings.php/dbconn.php. Originals are saved as *.bak_local.";
            RU["help_settings"]="Пути к сайту/дампу/runtime, порты и доступы к БД. Для другого Bitrix-бэкапа меняйте пути здесь."; EN["help_settings"]="Paths, ports and DB credentials. For another Bitrix backup, change paths here.";
            RU["help_guide"]="Подробная инструкция, функции и решения проблем."; EN["help_guide"]="Detailed instructions, functions and troubleshooting.";
            RU["help_folder"]="Открывает папку лаунчера в проводнике."; EN["help_folder"]="Opens launcher folder in Explorer.";
            RU["help_logs"]="Открывает папку logs с логами PHP/MySQL/импорта."; EN["help_logs"]="Opens logs folder (PHP/MySQL/import logs).";
            RU["btn_advanced"]="Дополнительно"; EN["btn_advanced"]="Advanced";
            RU["help_advanced"]="Служебные функции (диагностика, импорт, сброс, логи). Для обычного запуска не нужны."; EN["help_advanced"]="Service functions (diagnostics, import, reset, logs). Not needed for normal start.";
            RU["advanced_title"]="Дополнительно"; EN["advanced_title"]="Advanced";
            RU["btn_diagnose"]="Диагностика"; EN["btn_diagnose"]="Diagnose";
            RU["help_diagnose"]="Проверяет пути, порты, HTTP и состояние БД без изменений."; EN["help_diagnose"]="Checks paths, ports, HTTP and DB state without changes.";
            RU["btn_reset_import"]="Сбросить импорт"; EN["btn_reset_import"]="Reset import";
            RU["help_reset_import"]="Удаляет маркер .db_imported, чтобы импорт можно было запустить заново."; EN["help_reset_import"]="Removes .db_imported marker so import can run again.";
            RU["btn_clear_logs"]="Очистить логи"; EN["btn_clear_logs"]="Clear logs";
            RU["help_clear_logs"]="Удаляет файлы из папки logs."; EN["help_clear_logs"]="Deletes files from logs folder.";
            RU["btn_open_config"]="Открыть config.ini"; EN["btn_open_config"]="Open config.ini";
            RU["help_open_config"]="Открывает config.ini в блокноте."; EN["help_open_config"]="Opens config.ini in Notepad.";
            RU["btn_open_phpini"]="Открыть php.ini"; EN["btn_open_phpini"]="Open php.ini";
            RU["help_open_phpini"]="Открывает runtime\\php\\php.ini (если найден)."; EN["help_open_phpini"]="Opens runtime\\php\\php.ini (if found).";
        }
        public static string Get(string lang, string key)
        {
            Init();
            string v;
            var d = (lang == "EN") ? EN : RU;
            if (d.TryGetValue(key, out v)) return v;
            if (RU.TryGetValue(key, out v)) return v;
            return key;
        }
    }

    class RoundedButton : Button
    {
        public Color ButtonColor = Color.FromArgb(60, 60, 65);
        public Color HoverColor = Color.FromArgb(80, 80, 88);
        public Color TextColor = Color.White;
        public int Radius = 10;
        public bool CenterText = false;
        bool hover = false;
        public RoundedButton() { FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; BackColor = Color.Transparent; ForeColor = Color.White; DoubleBuffered = true; }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = RoundedRect(rect, Radius))
            using (var brush = new SolidBrush(hover ? HoverColor : ButtonColor))
            {
                e.Graphics.Clear(Parent != null ? Parent.BackColor : BackColor);
                e.Graphics.FillPath(brush, path);
                if (CenterText)
                    TextRenderer.DrawText(e.Graphics, Text, Font, rect, TextColor, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                else
                {
                    var textRect = new Rectangle(rect.X + 14, rect.Y, rect.Width - 18, rect.Height);
                    TextRenderer.DrawText(e.Graphics, Text, Font, textRect, TextColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
            }
        }
        GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2; var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }

    static class Config
    {
        public static Dictionary<string, string> Defaults()
        {
            var d = new Dictionary<string, string>();
            d["Lang"] = "RU";
            d["SiteDir"] = ""; d["DbDump"] = ""; d["PhpExe"] = ""; d["MysqldExe"] = ""; d["MysqlExe"] = ""; d["MysqlAdmin"] = ""; d["MysqlData"] = "";
            d["LocalHost"] = "127.0.0.1"; d["LocalPort"] = "8080";
            d["DbHost"] = "127.0.0.1"; d["DbPort"] = "3306"; d["DbName"] = "site_local"; d["DbUser"] = "root"; d["DbPass"] = "";
            return d;
        }
        public static Dictionary<string, string> Load(string path)
        {
            var d = Defaults();
            if (!File.Exists(path)) return d;
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line == "" || line.StartsWith("#") || line.StartsWith(";")) continue;
                var idx = line.IndexOf('='); if (idx < 1) continue;
                var k = line.Substring(0, idx).Trim(); var v = line.Substring(idx + 1).Trim();
                if (d.ContainsKey(k)) d[k] = v; else d.Add(k, v);
            }
            return d;
        }
        public static void Save(string path, Dictionary<string, string> d)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Конфиг Eptal Local Launcher");
            sb.AppendLine("# Пустое значение = использовать значение по умолчанию из launcher.ps1");
            sb.AppendLine("Lang=" + Get(d, "Lang"));
            sb.AppendLine();
            sb.AppendLine("# --- Сайт и дамп ---");
            sb.AppendLine("SiteDir=" + Get(d, "SiteDir"));
            sb.AppendLine("DbDump=" + Get(d, "DbDump"));
            sb.AppendLine();
            sb.AppendLine("# --- Portable runtime ---");
            sb.AppendLine("PhpExe=" + Get(d, "PhpExe"));
            sb.AppendLine("MysqldExe=" + Get(d, "MysqldExe"));
            sb.AppendLine("MysqlExe=" + Get(d, "MysqlExe"));
            sb.AppendLine("MysqlAdmin=" + Get(d, "MysqlAdmin"));
            sb.AppendLine("MysqlData=" + Get(d, "MysqlData"));
            sb.AppendLine();
            sb.AppendLine("# --- Локальный веб-сервер ---");
            sb.AppendLine("LocalHost=" + Get(d, "LocalHost"));
            sb.AppendLine("LocalPort=" + Get(d, "LocalPort"));
            sb.AppendLine();
            sb.AppendLine("# --- Локальная база данных ---");
            sb.AppendLine("DbHost=" + Get(d, "DbHost"));
            sb.AppendLine("DbPort=" + Get(d, "DbPort"));
            sb.AppendLine("DbName=" + Get(d, "DbName"));
            sb.AppendLine("DbUser=" + Get(d, "DbUser"));
            sb.AppendLine("DbPass=" + Get(d, "DbPass"));
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }
        public static string Get(Dictionary<string, string> d, string key) { string v; return d.TryGetValue(key, out v) ? v : ""; }
    }

    class SettingsForm : Form
    {
        Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        string configPath; string lang; string baseDir;
        Label siteDetectDot;
        Label siteDetectText;

        bool LooksLikeSite(string path)
        {
            try { return !string.IsNullOrEmpty(path) && File.Exists(Path.Combine(path, "index.php")) && Directory.Exists(Path.Combine(path, "bitrix")); }
            catch { return false; }
        }

        void UpdateSiteDetect()
        {
            if (siteDetectDot == null || siteDetectText == null) return;
            bool ok = boxes.ContainsKey("SiteDir") && LooksLikeSite(boxes["SiteDir"].Text.Trim());
            siteDetectDot.ForeColor = ok ? Color.FromArgb(46, 204, 113) : Color.FromArgb(231, 76, 60);
            siteDetectText.ForeColor = ok ? Color.FromArgb(140, 235, 170) : Color.FromArgb(255, 150, 140);
            siteDetectText.Text = ok ? (lang=="EN" ? "Site detected" : "Сайт найден") : (lang=="EN" ? "Site not detected" : "Сайт не найден");
        }

        public SettingsForm(string configPath, Dictionary<string, string> cfg, string lang, string baseDir)
        {
            this.configPath = configPath; this.lang = lang; this.baseDir = baseDir;
            string projectRoot = Path.GetDirectoryName(baseDir) ?? baseDir;
            string defSite = Path.Combine(projectRoot, "backup-33-snapshot-42.tar\\backup-33-snapshot-42\\site");
            string defDump = Path.Combine(projectRoot, "backup-33-snapshot-42.tar\\backup-33-snapshot-42\\database.sql.gz");
            string defPhp = Path.Combine(baseDir, "runtime\\php\\php.exe");
            string defMysqld = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysqld.exe");
            string defMysql = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysql.exe");
            string defAdmin = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysqladmin.exe");
            string defData = Path.Combine(baseDir, "runtime\\mysql-data");
            Text = lang == "EN" ? "Settings" : "Настройки лаунчера"; Width = 980; Height = 720; StartPosition = FormStartPosition.CenterParent; Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(45, 47, 51); ForeColor = Color.FromArgb(235,235,235);
            var root = new TableLayoutPanel(); root.Dock = DockStyle.Fill; root.ColumnCount = 3; root.RowCount = 0; root.AutoScroll = true; root.Padding = new Padding(10);
            root.BackColor = Color.FromArgb(45, 47, 51);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            AddSection(root, lang=="EN"?"Site and DB dump":"Сайт и дамп БД");
            AddRow(root, "SiteDir", lang=="EN"?"Site folder":"Папка сайта (document root)", cfg, true, false, (lang=="EN"?"Default: ":"По умолчанию: ") + defSite);
            AddRow(root, "DbDump", lang=="EN"?"DB dump (.sql/.sql.gz)":"Файл дампа БД (.sql/.sql.gz)", cfg, false, true, (lang=="EN"?"Default: ":"По умолчанию: ") + defDump);
            AddSection(root, "Portable runtime (PHP / MySQL)");
            AddRow(root, "PhpExe", "php.exe", cfg, false, true, (lang=="EN"?"Default: ":"По умолчанию: ") + defPhp);
            AddRow(root, "MysqldExe", "mysqld.exe", cfg, false, true, (lang=="EN"?"Default: ":"По умолчанию: ") + defMysqld);
            AddRow(root, "MysqlExe", "mysql.exe", cfg, false, true, (lang=="EN"?"Default: ":"По умолчанию: ") + defMysql);
            AddRow(root, "MysqlAdmin", "mysqladmin.exe", cfg, false, true, (lang=="EN"?"Default: ":"По умолчанию: ") + defAdmin);
            AddRow(root, "MysqlData", lang=="EN"?"MySQL data folder":"Папка данных MySQL", cfg, true, false, (lang=="EN"?"Default: ":"По умолчанию: ") + defData);
            AddSection(root, lang=="EN"?"Local web server":"Локальный веб-сервер");
            AddRow(root, "LocalHost", lang=="EN"?"Site host":"Хост сайта", cfg, false, false, "127.0.0.1");
            AddRow(root, "LocalPort", lang=="EN"?"Site port":"Порт сайта", cfg, false, false, lang=="EN"?"Example: 8080":"Например 8080.");
            AddSection(root, lang=="EN"?"Local database":"Локальная база данных");
            AddRow(root, "DbHost", lang=="EN"?"DB host":"Хост БД", cfg, false, false, "127.0.0.1");
            AddRow(root, "DbPort", lang=="EN"?"DB port":"Порт БД", cfg, false, false, "3306");
            AddRow(root, "DbName", lang=="EN"?"DB name":"Имя БД", cfg, false, false, "site_local");
            AddRow(root, "DbUser", lang=="EN"?"DB user":"Пользователь БД", cfg, false, false, "root");
            AddRow(root, "DbPass", lang=="EN"?"DB password":"Пароль БД", cfg, false, false, lang=="EN"?"Usually empty for portable MySQL":"Для portable обычно пустой.");
            var bottom = new FlowLayoutPanel(); bottom.Dock = DockStyle.Bottom; bottom.Height = 55; bottom.Padding = new Padding(10); bottom.BackColor = Color.FromArgb(45,47,51);
            var save = new Button(); save.Text = lang=="EN"?"Save":"Сохранить"; save.AutoSize = true; save.FlatStyle = FlatStyle.Flat; save.BackColor = Color.FromArgb(88,101,242); save.ForeColor = Color.White;
            save.Click += delegate { Save(); };
            var cancel = new Button(); cancel.Text = lang=="EN"?"Cancel":"Отмена"; cancel.AutoSize = true; cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.FromArgb(70,72,78); cancel.ForeColor = Color.White;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            var openCfg = new Button(); openCfg.Text = "config.ini"; openCfg.AutoSize = true; openCfg.FlatStyle = FlatStyle.Flat; openCfg.BackColor = Color.FromArgb(70,72,78); openCfg.ForeColor = Color.White;
            openCfg.Click += delegate { try { if (!File.Exists(configPath)) Save(); Process.Start("notepad.exe", "\"" + configPath + "\""); } catch { } };
            var auto = new Button(); auto.Text = lang=="EN" ? "Auto-detect" : "Автопоиск"; auto.AutoSize = true; auto.FlatStyle = FlatStyle.Flat; auto.BackColor = Color.FromArgb(70,72,78); auto.ForeColor = Color.White;
            auto.Click += delegate { AutoDetect(); };
            var clear = new Button(); clear.Text = lang=="EN" ? "Clear" : "Очистить"; clear.AutoSize = true; clear.FlatStyle = FlatStyle.Flat; clear.BackColor = Color.FromArgb(70,72,78); clear.ForeColor = Color.White;
            clear.Click += delegate { ClearFields(); };
            bottom.Controls.Add(save); bottom.Controls.Add(cancel); bottom.Controls.Add(auto); bottom.Controls.Add(clear); bottom.Controls.Add(openCfg);
            Controls.Add(root); Controls.Add(bottom);
            this.Shown += delegate { UpdateSiteDetect(); };
        }

        void AutoDetect()
        {
            string projectRoot = Path.GetDirectoryName(baseDir) ?? baseDir;
            string foundSite = null;
            string foundDump = null;
            try
            {
                foreach (var dir in Directory.GetDirectories(projectRoot))
                {
                    if (File.Exists(Path.Combine(dir, "index.php")) && Directory.Exists(Path.Combine(dir, "bitrix"))) { foundSite = dir; break; }
                    foreach (var sub in Directory.GetDirectories(dir, "*", SearchOption.AllDirectories))
                    {
                        // ограничим глубину вручную
                        string rel = sub.Substring(dir.Length).TrimStart('\\');
                        int depth = rel.Length == 0 ? 0 : rel.Split('\\').Length;
                        if (depth > 3) continue;
                        if (File.Exists(Path.Combine(sub, "index.php")) && Directory.Exists(Path.Combine(sub, "bitrix"))) { foundSite = sub; break; }
                    }
                    if (foundSite != null) break;
                }
            } catch { }

            try
            {
                foreach (var file in Directory.GetFiles(projectRoot, "*.sql.gz", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(projectRoot.Length).TrimStart('\\');
                    int depth = rel.Split('\\').Length;
                    if (depth <= 5) { foundDump = file; break; }
                }
                if (foundDump == null)
                {
                    foreach (var file in Directory.GetFiles(projectRoot, "*.sql", SearchOption.AllDirectories))
                    {
                        string rel = file.Substring(projectRoot.Length).TrimStart('\\');
                        int depth = rel.Split('\\').Length;
                        if (depth <= 5) { foundDump = file; break; }
                    }
                }
            } catch { }

            // Runtime ищем относительно папки лаунчера
            string php = Path.Combine(baseDir, "runtime\\php\\php.exe");
            string mysqld = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysqld.exe");
            string mysql = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysql.exe");
            string admin = Path.Combine(baseDir, "runtime\\mysql\\bin\\mysqladmin.exe");
            string data = Path.Combine(baseDir, "runtime\\mysql-data");

            if (foundSite != null && boxes.ContainsKey("SiteDir")) boxes["SiteDir"].Text = foundSite;
            if (foundDump != null && boxes.ContainsKey("DbDump")) boxes["DbDump"].Text = foundDump;
            if (File.Exists(php) && boxes.ContainsKey("PhpExe")) boxes["PhpExe"].Text = php;
            if (File.Exists(mysqld) && boxes.ContainsKey("MysqldExe")) boxes["MysqldExe"].Text = mysqld;
            if (File.Exists(mysql) && boxes.ContainsKey("MysqlExe")) boxes["MysqlExe"].Text = mysql;
            if (File.Exists(admin) && boxes.ContainsKey("MysqlAdmin")) boxes["MysqlAdmin"].Text = admin;
            if (boxes.ContainsKey("MysqlData")) boxes["MysqlData"].Text = data;

            string msg;
            if (lang == "EN")
                msg = "Site: " + (foundSite ?? "not found") + "\nDump: " + (foundDump ?? "not found")
                    + "\nPHP: " + (File.Exists(php) ? php : "not found")
                    + "\nMySQL: " + (File.Exists(mysqld) ? mysqld : "not found")
                    + "\n\nCheck the fields and click Save.";
            else
                msg = "Сайт: " + (foundSite ?? "не найден") + "\nДамп: " + (foundDump ?? "не найден")
                    + "\nPHP: " + (File.Exists(php) ? php : "не найден")
                    + "\nMySQL: " + (File.Exists(mysqld) ? mysqld : "не найден")
                    + "\n\nПроверьте поля и нажмите «Сохранить».";
            UpdateSiteDetect();
            DarkMessage.Show(this, lang=="EN"?"Auto-detect":"Автопоиск", msg);
        }
        void AddSection(TableLayoutPanel root, string title) { int r = root.RowCount++; root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); var lbl = new Label(); lbl.Text = title; lbl.Font = new Font("Segoe UI", 9F, FontStyle.Bold); lbl.AutoSize = true; lbl.Margin = new Padding(3, 12, 3, 6); lbl.ForeColor = Color.FromArgb(235,235,235); root.Controls.Add(lbl, 0, r); root.SetColumnSpan(lbl, 3); }
        void AddRow(TableLayoutPanel root, string key, string label, Dictionary<string, string> cfg, bool browseFolder, bool browseFile, string hint)
        {
            int r = root.RowCount++; root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label(); lbl.Text = label; lbl.AutoSize = true; lbl.Margin = new Padding(3, 8, 3, 2); lbl.ForeColor = Color.FromArgb(235,235,235); root.Controls.Add(lbl, 0, r);
            var panel = new Panel(); panel.Dock = DockStyle.Fill; panel.Height = 52; panel.Margin = new Padding(0);
            var tb = new TextBox(); tb.Width = 600; tb.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top; tb.Location = new Point(0, 3); tb.Text = Config.Get(cfg, key);
            tb.BackColor = Color.FromArgb(32,34,37); tb.ForeColor = Color.FromArgb(235,235,235); tb.BorderStyle = BorderStyle.FixedSingle;
            panel.Controls.Add(tb);
            var hintLbl = new Label(); hintLbl.Text = hint; hintLbl.AutoSize = true; hintLbl.ForeColor = Color.FromArgb(170,170,170); hintLbl.Location = new Point(0, 28); panel.Controls.Add(hintLbl);

            // Индикатор для папки сайта: найден/не найден
            if (key == "SiteDir")
            {
                siteDetectDot = new Label(); siteDetectDot.Text = "●"; siteDetectDot.AutoSize = true; siteDetectDot.Location = new Point(420, 28); siteDetectDot.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                panel.Controls.Add(siteDetectDot);
                siteDetectText = new Label(); siteDetectText.AutoSize = true; siteDetectText.Location = new Point(436, 29); siteDetectText.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
                panel.Controls.Add(siteDetectText);
                tb.TextChanged += delegate { UpdateSiteDetect(); };
            }

            root.Controls.Add(panel, 1, r); boxes[key] = tb;
            if (browseFolder || browseFile)
            {
                var btn = new Button(); btn.Text = lang=="EN"?"Browse...":"Обзор..."; btn.AutoSize = true; btn.Margin = new Padding(3, 2, 3, 2); btn.FlatStyle = FlatStyle.Flat; btn.BackColor = Color.FromArgb(70,72,78); btn.ForeColor = Color.White;
                bool folder = browseFolder; btn.Click += delegate { if (folder) { using (var dlg = new FolderBrowserDialog()) { dlg.SelectedPath = tb.Text; if (dlg.ShowDialog(this) == DialogResult.OK) { tb.Text = dlg.SelectedPath; UpdateSiteDetect(); } } } else { using (var dlg = new OpenFileDialog()) { dlg.FileName = tb.Text; if (dlg.ShowDialog(this) == DialogResult.OK) tb.Text = dlg.FileName; } } };
                root.Controls.Add(btn, 2, r);
            }
            else { root.Controls.Add(new Label(), 2, r); }
        }
        void ClearFields()
        {
            string[] keys = new string[] { "SiteDir","DbDump","PhpExe","MysqldExe","MysqlExe","MysqlAdmin","MysqlData" };
            foreach (var k in keys) { if (boxes.ContainsKey(k)) boxes[k].Text = ""; }
            // Чистим и сохраняем конфиг (пути), служебные поля оставляем по умолчанию
            var d = Config.Defaults();
            d["Lang"] = lang;
            d["LocalHost"] = boxes.ContainsKey("LocalHost") ? boxes["LocalHost"].Text.Trim() : "127.0.0.1";
            d["LocalPort"] = boxes.ContainsKey("LocalPort") ? boxes["LocalPort"].Text.Trim() : "8080";
            d["DbHost"] = boxes.ContainsKey("DbHost") ? boxes["DbHost"].Text.Trim() : "127.0.0.1";
            d["DbPort"] = boxes.ContainsKey("DbPort") ? boxes["DbPort"].Text.Trim() : "3306";
            d["DbName"] = boxes.ContainsKey("DbName") ? boxes["DbName"].Text.Trim() : "arliupak_local";
            d["DbUser"] = boxes.ContainsKey("DbUser") ? boxes["DbUser"].Text.Trim() : "root";
            d["DbPass"] = boxes.ContainsKey("DbPass") ? boxes["DbPass"].Text.Trim() : "";
            Config.Save(configPath, d);
            DarkMessage.Show(this, lang=="EN"?"Clear":"Очистить", lang=="EN" ? "Paths cleared and config saved." : "Пути очищены, config.ini сохранён.");
        }

        void Save() { var d = Config.Load(configPath); foreach (var kv in boxes) d[kv.Key] = kv.Value.Text.Trim(); d["Lang"] = lang; Config.Save(configPath, d); DialogResult = DialogResult.OK; Close(); }
    }

    static class DarkMessage
    {
        public static void Show(IWin32Window owner, string title, string text)
        {
            var f = new Form();
            f.Text = title;
            f.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            f.StartPosition = FormStartPosition.Manual;
            f.Size = new Size(460, 180);
            f.BackColor = Color.FromArgb(45, 47, 51);
            f.ForeColor = Color.FromArgb(235, 235, 235);
            f.Font = new Font("Segoe UI", 9.5F);
            f.TopMost = true;
            f.ShowInTaskbar = false;
            var tb = new Label();
            tb.Text = text;
            tb.Dock = DockStyle.Fill;
            tb.Padding = new Padding(12);
            tb.AutoSize = false;
            f.Controls.Add(tb);
            var p = Cursor.Position;
            var screen = Screen.FromPoint(p).WorkingArea;
            int x = p.X + 10; int y = p.Y + 10;
            if (x + f.Width > screen.Right) x = screen.Right - f.Width - 10;
            if (y + f.Height > screen.Bottom) y = screen.Bottom - f.Height - 10;
            f.Location = new Point(Math.Max(screen.Left, x), Math.Max(screen.Top, y));
            f.KeyPreview = true;
            f.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) f.Close(); };
            tb.Click += delegate { f.Close(); };
            f.Click += delegate { f.Close(); };
            f.Deactivate += delegate { try { f.Close(); } catch { } };
            if (owner is Control) f.Show((Control)owner); else f.Show();
        }
    }

    class GuideForm : Form
    {
        public GuideForm(string lang)
        {
            Text = lang=="EN"?"Guide":"Руководство"; Width = 920; Height = 700; StartPosition = FormStartPosition.CenterParent; Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(45,47,51);
            var tb = new TextBox(); tb.Multiline = true; tb.ReadOnly = true; tb.ScrollBars = ScrollBars.Vertical; tb.Dock = DockStyle.Fill; tb.Font = new Font("Segoe UI", 9.5F);
            tb.BackColor = Color.FromArgb(32,34,37); tb.ForeColor = Color.FromArgb(230,230,230); tb.BorderStyle = BorderStyle.None;
            tb.Text = lang=="EN" ? GuideEn() : GuideRu();
            tb.SelectionStart = 0; tb.SelectionLength = 0; Controls.Add(tb);
        }
        string GuideRu() { return "БЫСТРЫЙ ЗАПУСК\r\n1) Откройте «Настройки» и проверьте пути (по умолчанию уже настроены).\r\n2) Нажмите «Проверить».\r\n3) Нажмите «Запустить сайт».\r\n4) Когда индикатор станет зелёным — нажмите «Открыть в браузере».\r\n5) Для завершения нажмите «Остановить».\r\n\r\nАВТОПОИСК САЙТА\r\n- Положите папку EptalLauncher рядом с папкой сайта/бэкапа. В «Настройках» нажмите кнопку «Автопоиск» — лаунчер найдёт рядом папку сайта (index.php + bitrix) и дамп БД (*.sql.gz / *.sql) и подставит пути.\r\n- Автоматически пути не меняются: проверьте результат и нажмите «Сохранить».\r\n- Можно также указать пути вручную.\r\n\r\nФУНКЦИИ КНОПОК\r\n- Проверить: проверяет наличие PHP/MySQL, папки сайта и дампа.\r\n- Запустить сайт: поднимает MySQL, импортирует БД (первый раз), патчит конфиги Bitrix, запускает PHP.\r\n- Остановить: останавливает процессы PHP/MySQL.\r\n- Открыть в браузере: открывает локальный адрес сайта.\r\n- Импорт БД: ручной импорт дампа (обычно не нужен).\r\n- Патч конфигов: обновляет DB-настройки в .settings.php/dbconn.php (делает *.bak_local).\r\n- Настройки: пути/порты/доступы. Пустые поля = значения по умолчанию.\r\n- Папка лаунчера / Логи: быстрый доступ к файлам и логам.\r\n\r\nВОЗМОЖНЫЕ ПРОБЛЕМЫ И РЕШЕНИЯ\r\n- Белый экран: включите short_open_tag=On в runtime\\php\\php.ini и перезапустите сайт.\r\n- Не найден PHP/MySQL: проверьте пути в «Настройках» и наличие файлов в runtime\\.\r\n- Ошибка подключения к БД: проверьте, что MySQL запущен, порт 3306 свободен, а в config.ini верные DbHost/DbPort/DbName/DbUser/DbPass.\r\n- Импорт нужен заново: удалите файл .db_imported в папке лаунчера и запустите импорт.\r\n- Частично сломанная база после прерванного импорта: остановите сайт и удалите/переименуйте runtime\\mysql-data, затем запустите снова.\r\n- Порт 8080 занят: поменяйте LocalPort в «Настройках».\r\n- Сайт выглядит криво / не все ссылки работают: встроенный php -S ограничен; для полного режима Bitrix используйте Apache/Nginx (OSPanel).\r\n- Долгая первая загрузка: Bitrix строит кеш и php -S однопоточный — это нормально.\r\n\r\nБЕЗОПАСНОСТЬ\r\n- Лаунчер не ставит службы и не пишет в реестр.\r\n- «Остановить» завершает процессы PHP/MySQL.\r\n- Данные БД остаются в runtime\\mysql-data, логи — в logs\\."; }
        string GuideEn() { return "QUICK START\r\n1) Open Settings and check paths (defaults are already set).\r\n2) Click Check.\r\n3) Click Start site.\r\n4) When the indicator turns green, click Open in browser.\r\n5) Click Stop to finish.\r\n\r\nAUTO-DETECT\r\n- Place the EptalLauncher folder next to the site/backup folder. In Settings click \"Auto-detect\" to find a nearby site folder (index.php + bitrix) and DB dump (*.sql.gz / *.sql) and fill the fields.\r\n- Paths are not changed automatically: review and click Save.\r\n- You can also set paths manually.\r\n\r\nBUTTONS\r\n- Check: verifies PHP/MySQL, site folder and DB dump.\r\n- Start site: starts MySQL, imports DB (first time), patches Bitrix configs, starts PHP.\r\n- Stop: stops PHP/MySQL processes.\r\n- Open in browser: opens local site URL.\r\n- Import DB: manual DB import (usually not needed).\r\n- Patch configs: updates DB settings in .settings.php/dbconn.php (creates *.bak_local).\r\n- Settings: paths/ports/credentials. Empty fields = defaults.\r\n- Launcher folder / Logs: quick access to files and logs.\r\n\r\nTROUBLESHOOTING\r\n- Blank page: set short_open_tag=On in runtime\\php\\php.ini and restart site.\r\n- PHP/MySQL not found: check Settings and runtime folder.\r\n- DB connection error: make sure MySQL is running, port 3306 is free, and DB settings are correct.\r\n- Need to re-import DB: delete .db_imported in launcher folder and run import.\r\n- Broken DB after interrupted import: stop site, delete/rename runtime\\mysql-data, then start again.\r\n- Port 8080 busy: change LocalPort in Settings.\r\n- Site looks broken / links fail: built-in php -S is limited; use Apache/Nginx (OSPanel) for full Bitrix mode.\r\n- Slow first load: Bitrix builds cache and php -S is single-threaded — normal.\r\n\r\nSAFETY\r\n- Launcher does not install services or write to registry.\r\n- Stop ends PHP/MySQL processes.\r\n- DB data stays in runtime\\mysql-data, logs in logs\\."; }
    }
}

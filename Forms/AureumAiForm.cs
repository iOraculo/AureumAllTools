using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using _4RTools.Model.AureumAI;
using _4RTools.Utils;

namespace _4RTools.Forms
{
    public sealed class AureumAiForm : Form, IObserver
    {
        private readonly Subject subject;
        private readonly ToolTip aiToolTip;
        private readonly Font regularFont;
        private readonly Font boldFont;
        private readonly Font smallFont;
        private readonly Font smallBoldFont;

        private ModernCardPanel cardFolder;
        private Label lblRoFolder;
        private ComboBox cbRoFolder;
        private Button btnBrowseRo;
        private Button btnOpenAiFolder;
        private StatusDot statusDot;
        private Label lblInstallStatus;
        private Label lblUserAiPath;

        private ModernCardPanel cardActions;
        private Button btnOpenWebUi;
        private Button btnInstallUpdate;
        private Button btnReinstallReset;
        private Label lblInGameHint;

        private ModernCardPanel cardFeedback;
        private Label lblServerStatus;
        private Label lblLastFeedback;

        private bool isPopulatingUi;

        public AureumAiForm(Subject subject)
        {
            this.subject = subject;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(616, 289);
            this.DoubleBuffered = true;

            this.regularFont = FontManager.Get(8.5F, FontStyle.Regular);
            this.boldFont = FontManager.Get(8.5F, FontStyle.Bold);
            this.smallFont = FontManager.Get(7.8F, FontStyle.Regular);
            this.smallBoldFont = FontManager.Get(7.8F, FontStyle.Bold);

            this.aiToolTip = FormUtils.CreateHelpToolTip();

            BuildUi();

            AureumAiService.Instance.StateChanged += OnServiceStateChanged;
            if (this.subject != null)
            {
                this.subject.Attach(this);
            }

            ApplyLocalizedTexts();
            RefreshUiFromService();
            ApplyCustomThemeStyling();
        }

        private void BuildUi()
        {
            // Card 1: Pasta do RO & Status da Instalacao (6, 4, 604 x 116)
            this.cardFolder = new ModernCardPanel
            {
                Location = new Point(6, 4),
                Name = "cardAureumAiFolder",
                Size = new Size(604, 116),
                CornerRadius = 8
            };

            this.lblRoFolder = new Label
            {
                AutoSize = true,
                Font = this.smallBoldFont,
                Location = new Point(12, 10),
                Name = "lblAureumAiRoFolder",
                Text = "Pasta do AureumRO / Ragnarok Online:"
            };

            this.cbRoFolder = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = this.regularFont,
                Location = new Point(12, 29),
                Name = "cbAureumAiRoFolder",
                Size = new Size(396, 23)
            };
            this.cbRoFolder.SelectedIndexChanged += OnRoCandidateSelected;
            this.cbRoFolder.KeyDown += OnRoFolderKeyDown;

            this.btnBrowseRo = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(414, 28),
                Name = "btnAureumAiBrowse",
                Size = new Size(88, 25),
                Text = "Procurar...",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnBrowseRo.Click += OnBrowseClicked;

            this.btnOpenAiFolder = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(508, 28),
                Name = "btnAureumAiOpenFolder",
                Size = new Size(84, 25),
                Text = "Abrir Pasta",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnOpenAiFolder.Click += OnOpenFolderClicked;

            this.statusDot = new StatusDot
            {
                Location = new Point(14, 66),
                Name = "aureumAiStatusDot"
            };

            this.lblInstallStatus = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.boldFont,
                Location = new Point(28, 62),
                Name = "lblAureumAiInstallStatus",
                Size = new Size(564, 18),
                Text = "Verificando..."
            };

            this.lblUserAiPath = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(12, 85),
                Name = "lblAureumAiUserPath",
                Size = new Size(580, 24),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = ""
            };

            this.cardFolder.Controls.Add(this.lblRoFolder);
            this.cardFolder.Controls.Add(this.cbRoFolder);
            this.cardFolder.Controls.Add(this.btnBrowseRo);
            this.cardFolder.Controls.Add(this.btnOpenAiFolder);
            this.cardFolder.Controls.Add(this.statusDot);
            this.cardFolder.Controls.Add(this.lblInstallStatus);
            this.cardFolder.Controls.Add(this.lblUserAiPath);

            // Card 2: Acoes Principais (6, 126, 604 x 100)
            this.cardActions = new ModernCardPanel
            {
                Location = new Point(6, 126),
                Name = "cardAureumAiActions",
                Size = new Size(604, 100),
                CornerRadius = 8
            };

            this.btnOpenWebUi = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.boldFont,
                Location = new Point(12, 14),
                Name = "btnAureumAiOpenWeb",
                Size = new Size(256, 36),
                Text = "Abrir Configurador Visual (AureumAI)",
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false,
                UseVisualStyleBackColor = false
            };
            this.btnOpenWebUi.Click += OnOpenWebConfiguratorClicked;

            this.btnInstallUpdate = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(276, 14),
                Name = "btnAureumAiInstall",
                Size = new Size(164, 36),
                Text = "Instalar / Atualizar Motor",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnInstallUpdate.Click += delegate { RunInstall(false); };

            this.btnReinstallReset = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(446, 14),
                Name = "btnAureumAiReset",
                Size = new Size(146, 36),
                Text = "Reinstalar (Resetar)",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnReinstallReset.Click += OnResetInstallClicked;

            this.lblInGameHint = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(12, 60),
                Name = "lblAureumAiInGameHint",
                Size = new Size(580, 30),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = "Dica: no jogo, digite /hoai (Homunculo) ou /merai (Mercenario/Espirito) e troque de mapa."
            };

            this.cardActions.Controls.Add(this.btnOpenWebUi);
            this.cardActions.Controls.Add(this.btnInstallUpdate);
            this.cardActions.Controls.Add(this.btnReinstallReset);
            this.cardActions.Controls.Add(this.lblInGameHint);

            // Card 3: Servidor Local & Retorno (6, 232, 604 x 51)
            this.cardFeedback = new ModernCardPanel
            {
                Location = new Point(6, 232),
                Name = "cardAureumAiFeedback",
                Size = new Size(604, 51),
                CornerRadius = 8
            };

            this.lblServerStatus = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(12, 7),
                Name = "lblAureumAiServerStatus",
                Size = new Size(580, 17),
                Text = ""
            };

            this.lblLastFeedback = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(12, 26),
                Name = "lblAureumAiLastFeedback",
                Size = new Size(580, 18),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = ""
            };

            this.cardFeedback.Controls.Add(this.lblServerStatus);
            this.cardFeedback.Controls.Add(this.lblLastFeedback);

            this.Controls.Add(this.cardFolder);
            this.Controls.Add(this.cardActions);
            this.Controls.Add(this.cardFeedback);
        }

        private void OnRoCandidateSelected(object sender, EventArgs e)
        {
            if (this.isPopulatingUi || this.cbRoFolder.SelectedItem == null) return;
            string selected = this.cbRoFolder.SelectedItem.ToString();
            TrySelectRoFolder(selected);
        }

        private void OnRoFolderKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TrySelectRoFolder(this.cbRoFolder.Text);
            }
        }

        private void TrySelectRoFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                AureumAiService.Instance.SelectRoFolder(path);
                SetFeedback(LocalizationManager.T("aureum_ai.folder_selected", path.Trim()), false);
            }
            catch (Exception ex)
            {
                SetFeedback(ex.Message, true);
            }
        }

        private void OnBrowseClicked(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = LocalizationManager.T("aureum_ai.browse_title");
                dlg.ShowNewFolderButton = false;
                if (!string.IsNullOrWhiteSpace(this.cbRoFolder.Text) && Directory.Exists(this.cbRoFolder.Text.Trim()))
                {
                    dlg.SelectedPath = this.cbRoFolder.Text.Trim();
                }
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    TrySelectRoFolder(dlg.SelectedPath);
                }
            }
        }

        private void OnOpenFolderClicked(object sender, EventArgs e)
        {
            if (!AureumAiService.Instance.OpenTargetFolderInExplorer())
            {
                SetFeedback(LocalizationManager.T("aureum_ai.select_folder_first"), true);
            }
        }

        private void OnOpenWebConfiguratorClicked(object sender, EventArgs e)
        {
            try
            {
                string url = AureumAiService.Instance.OpenWebConfigurator();
                RefreshUiFromService();
                SetFeedback(LocalizationManager.T("aureum_ai.web_opened", url), false);
            }
            catch (Exception ex)
            {
                SetFeedback(ex.Message, true);
            }
        }

        private void OnResetInstallClicked(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show(
                this,
                LocalizationManager.T("aureum_ai.reset_confirm"),
                LocalizationManager.T("title.confirm"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                RunInstall(true);
            }
        }

        private void RunInstall(bool overwriteConfig)
        {
            string typed = this.cbRoFolder.Text != null ? this.cbRoFolder.Text.Trim() : string.Empty;
            if (!string.IsNullOrEmpty(typed) && Directory.Exists(typed))
            {
                try { AureumAiService.Instance.SelectRoFolder(typed); } catch { }
            }

            AureumAiInstallResult res = AureumAiService.Instance.InstallEngine(overwriteConfig);
            RefreshUiFromService();
            if (res.Ok)
            {
                string msg = LocalizationManager.T(
                    "aureum_ai.install_ok",
                    res.CopiedFiles.Count,
                    string.IsNullOrEmpty(res.BackupDir) ? "-" : Path.GetFileName(res.BackupDir));
                SetFeedback(msg, false);
            }
            else
            {
                SetFeedback(res.Error, true);
            }
        }

        private void SetFeedback(string message, bool isError)
        {
            if (this.lblLastFeedback == null) return;
            this.lblLastFeedback.Text = message ?? string.Empty;
            this.lblLastFeedback.ForeColor = isError
                ? Color.FromArgb(226, 99, 99)
                : (ThemeManager.IsDarkMode ? Color.FromArgb(179, 160, 121) : Color.FromArgb(113, 90, 59));
        }

        private void OnServiceStateChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            MethodInvoker update = delegate
            {
                if (!this.IsDisposed) RefreshUiFromService();
            };
            if (this.InvokeRequired) this.BeginInvoke(update);
            else update();
        }

        public void RefreshUiFromService()
        {
            AureumAiStatusSnapshot snap = AureumAiService.Instance.GetStatusSnapshot();
            this.isPopulatingUi = true;
            try
            {
                this.cbRoFolder.Items.Clear();
                for (int i = 0; i < snap.DetectedCandidates.Count; i++)
                {
                    this.cbRoFolder.Items.Add(snap.DetectedCandidates[i]);
                }
                if (!string.IsNullOrEmpty(snap.RoDir))
                {
                    this.cbRoFolder.Text = snap.RoDir;
                }
            }
            finally
            {
                this.isPopulatingUi = false;
            }

            if (string.IsNullOrEmpty(snap.RoDir))
            {
                this.statusDot.CustomColor = Color.FromArgb(158, 140, 102);
                this.lblInstallStatus.Text = LocalizationManager.T("aureum_ai.status_no_folder");
                this.lblUserAiPath.Text = LocalizationManager.T("aureum_ai.path_hint");
            }
            else if (snap.Installed)
            {
                if (snap.EngineOutdated)
                {
                    this.statusDot.CustomColor = Color.FromArgb(245, 158, 11);
                    this.lblInstallStatus.Text = LocalizationManager.T("aureum_ai.status_outdated", snap.InstalledEngineVersion, snap.Version);
                }
                else
                {
                    this.statusDot.CustomColor = Color.FromArgb(46, 204, 113);
                    this.lblInstallStatus.Text = LocalizationManager.T("aureum_ai.status_installed", snap.Version);
                }
                string azzyNote = snap.AzzyOk
                    ? LocalizationManager.T("aureum_ai.azzy_ok")
                    : LocalizationManager.T("aureum_ai.azzy_missing", string.Join(", ", snap.MissingBase.ToArray()));
                this.lblUserAiPath.Text = snap.UserAiDir + "  (" + azzyNote + ")";
            }
            else
            {
                this.statusDot.CustomColor = Color.FromArgb(245, 158, 11);
                this.lblInstallStatus.Text = LocalizationManager.T("aureum_ai.status_not_installed");
                string azzyNote = snap.AzzyOk
                    ? LocalizationManager.T("aureum_ai.azzy_ok")
                    : LocalizationManager.T("aureum_ai.azzy_missing", string.Join(", ", snap.MissingBase.ToArray()));
                this.lblUserAiPath.Text = snap.UserAiDir + "  (" + azzyNote + ")";
            }

            this.btnOpenAiFolder.Enabled = !string.IsNullOrEmpty(snap.RoDir) && Directory.Exists(snap.RoDir);
            this.btnInstallUpdate.Enabled = !string.IsNullOrEmpty(snap.RoDir);
            this.btnReinstallReset.Enabled = !string.IsNullOrEmpty(snap.RoDir);

            this.lblServerStatus.Text = snap.ServerRunning
                ? LocalizationManager.T("aureum_ai.server_on", snap.BaseUrl)
                : LocalizationManager.T("aureum_ai.server_off");

            if (string.IsNullOrEmpty(this.lblLastFeedback.Text))
            {
                this.lblLastFeedback.Text = LocalizationManager.T("aureum_ai.ready_hint");
            }
        }

        public void ApplyLocalizedTexts()
        {
            this.lblRoFolder.Text = LocalizationManager.T("aureum_ai.ro_folder");
            this.btnBrowseRo.Text = LocalizationManager.T("aureum_ai.browse");
            this.btnOpenAiFolder.Text = LocalizationManager.T("aureum_ai.open_folder");
            this.btnOpenWebUi.Text = LocalizationManager.T("aureum_ai.open_web");
            this.btnInstallUpdate.Text = LocalizationManager.T("aureum_ai.install_update");
            this.btnReinstallReset.Text = LocalizationManager.T("aureum_ai.reinstall_reset");
            this.lblInGameHint.Text = LocalizationManager.T("aureum_ai.ingame_hint");

            this.aiToolTip.SetToolTip(this.cbRoFolder, LocalizationManager.T("tooltip.aureum_ai_folder"));
            this.aiToolTip.SetToolTip(this.btnOpenWebUi, LocalizationManager.T("tooltip.aureum_ai_web"));
            this.aiToolTip.SetToolTip(this.btnInstallUpdate, LocalizationManager.T("tooltip.aureum_ai_install"));
            this.aiToolTip.SetToolTip(this.btnReinstallReset, LocalizationManager.T("tooltip.aureum_ai_reset"));
            RefreshUiFromService();
        }

        public void ApplyCustomThemeStyling()
        {
            bool dark = ThemeManager.IsDarkMode;
            Color cardBg = dark ? Color.FromArgb(30, 21, 7) : Color.FromArgb(255, 252, 243);
            Color border = dark ? Color.FromArgb(89, 66, 20) : Color.FromArgb(212, 192, 152);
            Color goldBtnBg = dark ? Color.FromArgb(212, 175, 55) : Color.FromArgb(184, 138, 28);
            Color goldBtnFore = dark ? Color.FromArgb(18, 12, 3) : Color.White;
            Color goldBtnBorder = dark ? Color.FromArgb(244, 217, 122) : Color.FromArgb(148, 108, 16);

            ModernCardPanel[] cards = new ModernCardPanel[] { this.cardFolder, this.cardActions, this.cardFeedback };
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].BackColor = cardBg;
                    cards[i].BorderColor = border;
                }
            }

            if (this.btnOpenWebUi != null)
            {
                this.btnOpenWebUi.FlatStyle = FlatStyle.Flat;
                this.btnOpenWebUi.BackColor = goldBtnBg;
                this.btnOpenWebUi.ForeColor = goldBtnFore;
                this.btnOpenWebUi.FlatAppearance.BorderColor = goldBtnBorder;
                this.btnOpenWebUi.FlatAppearance.BorderSize = 1;
            }
        }

        public void Update(ISubject subject)
        {
            Subject subj = subject as Subject;
            if (subj == null || subj.Message == null) return;
            if (subj.Message.code == MessageCode.LANGUAGE_CHANGED)
            {
                ApplyLocalizedTexts();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                AureumAiService.Instance.StateChanged -= OnServiceStateChanged;
                if (this.aiToolTip != null)
                {
                    this.aiToolTip.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}

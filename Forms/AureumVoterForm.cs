using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Media;
using System.Text;
using System.Windows.Forms;
using _4RTools.Model;
using _4RTools.Model.AureumVoter;
using _4RTools.Utils;

namespace _4RTools.Forms
{
    public sealed class AureumVoterForm : Form, IObserver
    {
        private readonly Subject subject;
        private readonly bool enableVoteAlertDispatch;
        private readonly AureumCatalogData catalog;
        private AureumProgressData progress;

        private readonly ToolTip voterToolTip;
        private readonly Font regularFont;
        private readonly Font boldFont;
        private readonly Font smallFont;
        private readonly Font smallBoldFont;
        private readonly Font monoFont;

        private ModernCardPanel cardTop;
        private StatusDot runDot;
        private Label lblSummaryStats;
        private Button btnOpenWebUi;
        private Button btnRunNow;
        private Button btnSyncSite;
        private Button btnQuickAdd;
        private Button btnRemoveAccount;
        private Button btnManualTime;
        private Button btnOpenVotePage;
        private Button btnToggleSidePanel;

        private DataGridView dgvAccounts;
        private ContextMenuStrip accountContextMenu;
        private ToolStripMenuItem mnuSyncAccount;
        private ToolStripMenuItem mnuRunAccount;
        private ToolStripMenuItem mnuSetManualTime;
        private ToolStripMenuItem mnuResetVoteCooldown;
        private ToolStripMenuItem mnuTogglePause;
        private ToolStripMenuItem mnuDeleteAccount;

        private ModernCardPanel cardSchedule;
        private Label lblSchedTitle;
        private Label lblSchedBadge;
        private TextBox txtSchedTime;
        private Label lblSchedPreview;
        private CheckBox chkHeadlessRun;
        private Button btnSaveSchedule;
        private Button btnDeleteSchedule;
        private Panel pnlSideDivider;
        private CheckBox chkVoteReminder;
        private CheckBox chkVoteSound;

        private ModernCardPanel cardConsole;
        private TextBox txtConsole;

        private System.Windows.Forms.Timer liveTickTimer;
        private readonly List<AccountRowState> rowStates = new List<AccountRowState>();
        private int lastActiveCount;
        private int lastRouletteDoneCount;
        private string lastScheduleSummary = "";
        private bool sidePanelVisible = true;
        private bool isPopulatingUi;

        public bool IsSidePanelVisible { get { return this.sidePanelVisible; } }

        public event Action<string> VoteNotificationRequested;

        private sealed class AccountRowState
        {
            public string Usuario;
            public bool Paused;
            public bool RouletteDone;
            public DateTime? NextVoteUtc;
            public bool WasInCooldown;
        }

        public AureumVoterForm(Subject subject, bool enableVoteAlertDispatch = true)
        {
            this.subject = subject;
            this.enableVoteAlertDispatch = enableVoteAlertDispatch;
            this.catalog = AureumCatalog.Load();
            this.progress = AureumProgressStore.Load();

            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(708, 329);
            this.DoubleBuffered = true;

            this.regularFont = FontManager.Get(9F, FontStyle.Regular);
            this.boldFont = FontManager.Get(9F, FontStyle.Bold);
            this.smallFont = FontManager.Get(8.5F, FontStyle.Regular);
            this.smallBoldFont = FontManager.Get(8.5F, FontStyle.Bold);
            this.monoFont = new Font("Consolas", 8.5F, FontStyle.Regular);

            this.voterToolTip = FormUtils.CreateHelpToolTip();

            BuildUi();
            BuildContextMenu();

            bool hideSidePanel = false;
            try
            {
                hideSidePanel = AppSettings.Load().VoterHideSidePanel;
            }
            catch
            {
            }
            SetSidePanelVisible(!hideSidePanel, false);

            this.liveTickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            this.liveTickTimer.Tick += OnLiveTick;
            this.liveTickTimer.Start();

            AureumProgressStore.ProgressChanged += OnExternalProgressChanged;
            AureumVoterService.Instance.StateChanged += OnVoterStateChanged;
            AureumVoterService.Instance.LogPublished += OnVoterLogPublished;
            if (this.subject != null)
            {
                this.subject.Attach(this);
            }

            ApplyLocalizedTexts();
            LoadInitialLogs();
            RefreshAllState();
            ApplyCustomThemeStyling();
        }

        private void BuildUi()
        {
            // Top bar: 6, 4, 696 x 58
            this.cardTop = new ModernCardPanel
            {
                Location = new Point(6, 4),
                Name = "cardVoterTop",
                Size = new Size(696, 58),
                CornerRadius = 10
            };

            this.runDot = new StatusDot
            {
                Location = new Point(10, 10),
                Name = "voterRunDot"
            };

            this.lblSummaryStats = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(24, 6),
                Name = "lblVoterSummaryStats",
                Size = new Size(664, 18),
                Text = "",
                UseMnemonic = false
            };

            this.btnOpenWebUi = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(8, 28),
                Name = "btnVoterOpenWeb",
                Size = new Size(94, 25),
                Text = "Painel Web",
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false,
                UseVisualStyleBackColor = false
            };
            this.btnOpenWebUi.Click += OnOpenWebClicked;

            this.btnRunNow = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(108, 28),
                Name = "btnVoterRunNow",
                Size = new Size(70, 25),
                Text = "Rodar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnRunNow.Click += OnRunNowClicked;

            this.btnSyncSite = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(184, 28),
                Name = "btnVoterSyncSite",
                Size = new Size(92, 25),
                Text = "Sincronizar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnSyncSite.Click += OnSyncSiteClicked;

            this.btnQuickAdd = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(282, 28),
                Name = "btnVoterQuickAdd",
                Size = new Size(76, 25),
                Text = "+ Conta",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnQuickAdd.Click += OnQuickAddClicked;

            this.btnRemoveAccount = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(364, 28),
                Name = "btnVoterRemoveAccount",
                Size = new Size(68, 25),
                Text = "Excluir",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnRemoveAccount.Click += (s, e) => RemoveSelectedAccountWithConfirm();

            this.btnManualTime = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(438, 28),
                Name = "btnVoterManualTime",
                Size = new Size(62, 25),
                Text = "Hora",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnManualTime.Click += (s, e) => OpenManualTimeDialog(GetSelectedAccountUser());

            this.btnOpenVotePage = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(506, 28),
                Name = "btnVoterOpenSite",
                Size = new Size(54, 25),
                Text = "Site",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnOpenVotePage.Click += (s, e) => OpenExternalUrl(this.catalog.VotePageUrl);

            this.btnToggleSidePanel = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(566, 28),
                Name = "btnVoterToggleSidePanel",
                Size = new Size(122, 25),
                Text = "Ocultar Painel ▸",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnToggleSidePanel.Click += (s, e) => SetSidePanelVisible(!this.sidePanelVisible, true);

            this.cardTop.Controls.Add(this.runDot);
            this.cardTop.Controls.Add(this.lblSummaryStats);
            this.cardTop.Controls.Add(this.btnOpenWebUi);
            this.cardTop.Controls.Add(this.btnRunNow);
            this.cardTop.Controls.Add(this.btnSyncSite);
            this.cardTop.Controls.Add(this.btnQuickAdd);
            this.cardTop.Controls.Add(this.btnRemoveAccount);
            this.cardTop.Controls.Add(this.btnManualTime);
            this.cardTop.Controls.Add(this.btnOpenVotePage);
            this.cardTop.Controls.Add(this.btnToggleSidePanel);

            // Middle Left (or full width when side panel hidden): Accounts Grid (6, 68, 484 x 172)
            this.dgvAccounts = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeight = 24,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                Location = new Point(6, 68),
                MultiSelect = false,
                Name = "dgvVoterAccounts",
                ReadOnly = true,
                RowHeadersVisible = false,
                ScrollBars = ScrollBars.Vertical,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(484, 172)
            };
            this.dgvAccounts.RowTemplate.Height = 22;

            DataGridViewTextBoxColumn colAccount = new DataGridViewTextBoxColumn
            {
                Name = "colAccount",
                HeaderText = "Conta",
                FillWeight = 33F,
                MinimumWidth = 85
            };
            DataGridViewTextBoxColumn colRoulette = new DataGridViewTextBoxColumn
            {
                Name = "colRoulette",
                HeaderText = "Roleta",
                FillWeight = 17F,
                MinimumWidth = 52
            };
            DataGridViewTextBoxColumn colVotes = new DataGridViewTextBoxColumn
            {
                Name = "colVotes",
                HeaderText = "Votos",
                FillWeight = 29F,
                MinimumWidth = 84
            };
            DataGridViewTextBoxColumn colState = new DataGridViewTextBoxColumn
            {
                Name = "colState",
                HeaderText = "Estado",
                FillWeight = 13F,
                MinimumWidth = 46
            };
            DataGridViewButtonColumn colDelete = new DataGridViewButtonColumn
            {
                Name = "colDelete",
                HeaderText = "",
                Text = "✕",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 26,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colDelete.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            this.dgvAccounts.Columns.Add(colAccount);
            this.dgvAccounts.Columns.Add(colRoulette);
            this.dgvAccounts.Columns.Add(colVotes);
            this.dgvAccounts.Columns.Add(colState);
            this.dgvAccounts.Columns.Add(colDelete);

            this.dgvAccounts.CellContentClick += OnAccountsCellContentClick;
            this.dgvAccounts.CellDoubleClick += OnAccountDoubleClick;
            this.dgvAccounts.KeyDown += OnAccountsKeyDown;
            this.dgvAccounts.MouseDown += OnAccountsMouseDown;
            this.dgvAccounts.SelectionChanged += (s, e) => UpdateSelectionDependentButtons();

            // Middle Right: Collapsible 12h Scheduler & Vote Reminder Side Panel (496, 68, 206 x 172)
            this.cardSchedule = new ModernCardPanel
            {
                Location = new Point(496, 68),
                Name = "cardVoterSchedule",
                Size = new Size(206, 172),
                CornerRadius = 10
            };

            this.lblSchedTitle = new Label
            {
                AutoSize = true,
                Font = this.smallBoldFont,
                Location = new Point(10, 8),
                Name = "lblVoterSchedTitle",
                Text = "Agenda 12h",
                UseMnemonic = false
            };

            this.lblSchedBadge = new Label
            {
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(112, 8),
                Name = "lblVoterSchedBadge",
                Size = new Size(84, 18),
                Text = "Inativo",
                TextAlign = ContentAlignment.MiddleRight,
                UseMnemonic = false
            };

            this.txtSchedTime = new TextBox
            {
                Font = this.regularFont,
                Location = new Point(10, 30),
                MaxLength = 5,
                Name = "txtVoterSchedTime",
                Size = new Size(56, 23),
                Text = "08:00"
            };
            this.txtSchedTime.TextChanged += delegate
            {
                if (!this.isPopulatingUi) UpdateSchedulePreviewLabel();
            };

            this.lblSchedPreview = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(72, 33),
                Name = "lblVoterSchedPreview",
                Size = new Size(124, 18),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = "08:00 / 20:00",
                UseMnemonic = false
            };

            this.chkHeadlessRun = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(10, 58),
                Name = "chkVoterHeadless",
                Text = "Modo oculto (Headless)",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };

            this.btnSaveSchedule = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(10, 82),
                Name = "btnVoterSaveSchedule",
                Size = new Size(90, 25),
                Text = "Ativar 12h",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnSaveSchedule.Click += OnSaveScheduleClicked;

            this.btnDeleteSchedule = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(106, 82),
                Name = "btnVoterDeleteSchedule",
                Size = new Size(90, 25),
                Text = "Desativar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnDeleteSchedule.Click += OnDeleteScheduleClicked;

            this.pnlSideDivider = new Panel
            {
                Location = new Point(10, 114),
                Name = "pnlVoterSideDivider",
                Size = new Size(186, 1),
                Tag = ThemeManager.PRESERVE_COLORS_TAG
            };

            this.chkVoteReminder = new CheckBox
            {
                AutoSize = true,
                Checked = this.progress.VoteReminderEnabled,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(10, 121),
                Name = "chkVoteReminder",
                Text = "Avisar quando liberar voto",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkVoteReminder.CheckedChanged += OnVoteReminderSettingChanged;

            this.chkVoteSound = new CheckBox
            {
                AutoSize = true,
                Checked = this.progress.VoteReminderSound,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(10, 144),
                Name = "chkVoteSound",
                Text = "Tocar som no lembrete",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkVoteSound.CheckedChanged += OnVoteReminderSettingChanged;

            this.cardSchedule.Controls.Add(this.lblSchedTitle);
            this.cardSchedule.Controls.Add(this.lblSchedBadge);
            this.cardSchedule.Controls.Add(this.txtSchedTime);
            this.cardSchedule.Controls.Add(this.lblSchedPreview);
            this.cardSchedule.Controls.Add(this.chkHeadlessRun);
            this.cardSchedule.Controls.Add(this.btnSaveSchedule);
            this.cardSchedule.Controls.Add(this.btnDeleteSchedule);
            this.cardSchedule.Controls.Add(this.pnlSideDivider);
            this.cardSchedule.Controls.Add(this.chkVoteReminder);
            this.cardSchedule.Controls.Add(this.chkVoteSound);

            // Bottom Console Card (6, 246, 696 x 77)
            this.cardConsole = new ModernCardPanel
            {
                Location = new Point(6, 246),
                Name = "cardVoterConsole",
                Size = new Size(696, 77),
                CornerRadius = 10
            };

            this.txtConsole = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = this.monoFont,
                Location = new Point(8, 6),
                Multiline = true,
                Name = "txtVoterConsole",
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Size = new Size(680, 65),
                WordWrap = false
            };

            this.cardConsole.Controls.Add(this.txtConsole);

            this.Controls.Add(this.cardTop);
            this.Controls.Add(this.dgvAccounts);
            this.Controls.Add(this.cardSchedule);
            this.Controls.Add(this.cardConsole);
        }

        private void BuildContextMenu()
        {
            this.accountContextMenu = new ContextMenuStrip();
            this.mnuSyncAccount = new ToolStripMenuItem();
            this.mnuRunAccount = new ToolStripMenuItem();
            this.mnuSetManualTime = new ToolStripMenuItem();
            this.mnuResetVoteCooldown = new ToolStripMenuItem();
            this.mnuTogglePause = new ToolStripMenuItem();
            this.mnuDeleteAccount = new ToolStripMenuItem();

            this.mnuSyncAccount.Click += (s, e) => StartAccountTargetedRun(GetSelectedAccountUser(), "sincronizar", true);
            this.mnuRunAccount.Click += (s, e) => StartAccountTargetedRun(GetSelectedAccountUser(), "tudo", this.chkHeadlessRun.Checked);
            this.mnuSetManualTime.Click += (s, e) => OpenManualTimeDialog(GetSelectedAccountUser());
            this.mnuResetVoteCooldown.Click += (s, e) => ResetSelectedAccountCooldown();
            this.mnuTogglePause.Click += (s, e) => ToggleSelectedAccountPause();
            this.mnuDeleteAccount.Click += (s, e) => RemoveSelectedAccountWithConfirm();

            this.accountContextMenu.Items.AddRange(new ToolStripItem[]
            {
                this.mnuSyncAccount,
                this.mnuRunAccount,
                new ToolStripSeparator(),
                this.mnuSetManualTime,
                this.mnuResetVoteCooldown,
                this.mnuTogglePause,
                new ToolStripSeparator(),
                this.mnuDeleteAccount
            });

            this.dgvAccounts.ContextMenuStrip = this.accountContextMenu;
        }

        public void SetSidePanelVisible(bool visible, bool persist = true)
        {
            this.sidePanelVisible = visible;
            if (this.cardSchedule != null)
            {
                this.cardSchedule.Visible = visible;
            }
            if (this.dgvAccounts != null)
            {
                this.dgvAccounts.Width = visible ? 484 : 696;
            }
            UpdateToggleSidePanelButtonText();

            if (persist)
            {
                try
                {
                    AppSettings settings = AppSettings.Load();
                    if (settings.VoterHideSidePanel != !visible)
                    {
                        settings.VoterHideSidePanel = !visible;
                        AppSettings.Save(settings);
                    }
                }
                catch
                {
                }
            }
        }

        private void UpdateToggleSidePanelButtonText()
        {
            if (this.btnToggleSidePanel == null) return;
            this.btnToggleSidePanel.Text = this.sidePanelVisible
                ? LocalizationManager.T("aureum_voter.hide_panel")
                : LocalizationManager.T("aureum_voter.show_panel");
        }

        private string GetSelectedAccountUser()
        {
            if (this.dgvAccounts == null || this.dgvAccounts.SelectedRows.Count == 0) return null;
            object val = this.dgvAccounts.SelectedRows[0].Cells["colAccount"].Value;
            return val as string;
        }

        private AccountRowState GetRowState(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= this.rowStates.Count) return null;
            return this.rowStates[rowIndex];
        }

        private void UpdateSelectionDependentButtons()
        {
            string selectedUser = GetSelectedAccountUser();
            if (this.btnRemoveAccount != null)
            {
                this.btnRemoveAccount.Enabled = !string.IsNullOrEmpty(selectedUser);
            }
        }

        private void OnOpenWebClicked(object sender, EventArgs e)
        {
            try
            {
                AureumVoterService.Instance.OpenWebPanel();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnRunNowClicked(object sender, EventArgs e)
        {
            try
            {
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["modo"] = "tudo";
                payload["headless"] = this.chkHeadlessRun.Checked;
                payload["forcar"] = false;
                AureumVoterService.Instance.StartRun(payload);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnSyncSiteClicked(object sender, EventArgs e)
        {
            try
            {
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["modo"] = "sincronizar";
                payload["headless"] = true;
                payload["forcar"] = true;
                AureumVoterService.Instance.StartRun(payload);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void StartAccountTargetedRun(string user, string mode, bool headless)
        {
            if (string.IsNullOrEmpty(user)) return;
            try
            {
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["modo"] = mode;
                payload["headless"] = headless;
                payload["forcar"] = true;
                payload["contas"] = new string[] { user };
                AureumVoterService.Instance.StartRun(payload);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnQuickAddClicked(object sender, EventArgs e)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = LocalizationManager.T("aureum_voter.quick_add_title");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(320, 176);

                Label lblUser = new Label { Text = LocalizationManager.T("aureum_voter.user_label"), Location = new Point(14, 14), AutoSize = true, Font = this.regularFont };
                TextBox txtUser = new TextBox { Location = new Point(14, 34), Size = new Size(290, 23), Font = this.regularFont };

                Label lblPass = new Label { Text = LocalizationManager.T("aureum_voter.pass_label"), Location = new Point(14, 66), AutoSize = true, Font = this.regularFont };
                TextBox txtPass = new TextBox { Location = new Point(14, 86), Size = new Size(290, 23), UseSystemPasswordChar = true, Font = this.regularFont };

                CheckBox chkDefaultPass = new CheckBox { Text = LocalizationManager.T("aureum_voter.save_as_default_pass"), Location = new Point(14, 114), AutoSize = true, Checked = true, Font = this.smallFont };
                Button btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(148, 140), Size = new Size(74, 26), Font = this.boldFont };
                Button btnCancel = new Button { Text = LocalizationManager.T("title.no"), DialogResult = DialogResult.Cancel, Location = new Point(230, 140), Size = new Size(74, 26), Font = this.regularFont };

                dlg.Controls.Add(lblUser);
                dlg.Controls.Add(txtUser);
                dlg.Controls.Add(lblPass);
                dlg.Controls.Add(txtPass);
                dlg.Controls.Add(chkDefaultPass);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string user = txtUser.Text != null ? txtUser.Text.Trim() : string.Empty;
                string pass = txtPass.Text ?? string.Empty;
                if (string.IsNullOrEmpty(user)) return;

                try
                {
                    if (chkDefaultPass.Checked && !string.IsNullOrWhiteSpace(pass))
                    {
                        Dictionary<string, object> cfgUpd = new Dictionary<string, object>();
                        cfgUpd["senha_padrao"] = pass;
                        AureumVoterService.Instance.UpdateConfig(cfgUpd);
                    }

                    Dictionary<string, object> accPayload = new Dictionary<string, object>();
                    accPayload["modo"] = "unica";
                    accPayload["usuario"] = user;
                    accPayload["usar_senha_padrao"] = chkDefaultPass.Checked;
                    if (!chkDefaultPass.Checked)
                    {
                        accPayload["senha"] = pass;
                    }
                    AureumVoterService.Instance.AddAccounts(accPayload);
                    RefreshAllState();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OpenManualTimeDialog(string selectedUser)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = LocalizationManager.T("aureum_voter.manual_time_title");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(344, 174);

                Label lblScope = new Label
                {
                    Text = LocalizationManager.T("aureum_voter.manual_scope"),
                    Location = new Point(14, 14),
                    AutoSize = true,
                    Font = this.regularFont
                };

                RadioButton rbSelected = new RadioButton
                {
                    Text = !string.IsNullOrEmpty(selectedUser)
                        ? LocalizationManager.T("aureum_voter.scope_selected", selectedUser)
                        : LocalizationManager.T("aureum_voter.scope_none"),
                    Location = new Point(14, 34),
                    AutoSize = true,
                    Enabled = !string.IsNullOrEmpty(selectedUser),
                    Checked = !string.IsNullOrEmpty(selectedUser),
                    Font = this.smallFont
                };

                RadioButton rbAll = new RadioButton
                {
                    Text = LocalizationManager.T("aureum_voter.scope_all"),
                    Location = new Point(14, 54),
                    AutoSize = true,
                    Checked = string.IsNullOrEmpty(selectedUser),
                    Font = this.smallFont
                };

                Label lblTime = new Label
                {
                    Text = LocalizationManager.T("aureum_voter.manual_hhmm"),
                    Location = new Point(14, 84),
                    AutoSize = true,
                    Font = this.regularFont
                };

                TextBox txtTime = new TextBox
                {
                    Location = new Point(176, 81),
                    MaxLength = 5,
                    Size = new Size(64, 23),
                    Text = DateTime.Now.ToString("HH:mm"),
                    TextAlign = HorizontalAlignment.Center,
                    Font = this.regularFont
                };

                Button btnApply = new Button
                {
                    Text = LocalizationManager.T("aureum_voter.manual_apply"),
                    Location = new Point(14, 124),
                    Size = new Size(102, 28),
                    Font = this.boldFont
                };
                Button btnMarkNow = new Button
                {
                    Text = LocalizationManager.T("aureum_voter.manual_now"),
                    Location = new Point(122, 124),
                    Size = new Size(100, 28),
                    Font = this.smallBoldFont
                };
                Button btnReset = new Button
                {
                    Text = LocalizationManager.T("aureum_voter.manual_reset"),
                    Location = new Point(228, 124),
                    Size = new Size(102, 28),
                    Font = this.smallFont
                };

                btnApply.Click += delegate
                {
                    DateTime resolvedUtc;
                    if (!AureumProgressStore.TryParseLastVoteLocalTime(txtTime.Text, DateTime.Now, out resolvedUtc))
                    {
                        MessageBox.Show(
                            dlg,
                            LocalizationManager.T("aureum.vote_invalid_time"),
                            LocalizationManager.T("title.warning"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        txtTime.Focus();
                        txtTime.SelectAll();
                        return;
                    }

                    try
                    {
                        string target = rbSelected.Checked ? selectedUser : null;
                        DateTimeOffset localDto = new DateTimeOffset(resolvedUtc.ToLocalTime(), TimeZoneInfo.Local.GetUtcOffset(resolvedUtc.ToLocalTime()));
                        AureumVoterService.Instance.SetManualVoteStatus(target, localDto, false);
                        RefreshAllState();
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dlg, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnMarkNow.Click += delegate
                {
                    try
                    {
                        string target = rbSelected.Checked ? selectedUser : null;
                        AureumVoterService.Instance.SetManualVoteStatus(target, DateTimeOffset.Now, false);
                        RefreshAllState();
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dlg, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnReset.Click += delegate
                {
                    try
                    {
                        string target = rbSelected.Checked ? selectedUser : null;
                        AureumVoterService.Instance.SetManualVoteStatus(target, null, true);
                        RefreshAllState();
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dlg, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                dlg.Controls.Add(lblScope);
                dlg.Controls.Add(rbSelected);
                dlg.Controls.Add(rbAll);
                dlg.Controls.Add(lblTime);
                dlg.Controls.Add(txtTime);
                dlg.Controls.Add(btnApply);
                dlg.Controls.Add(btnMarkNow);
                dlg.Controls.Add(btnReset);
                dlg.AcceptButton = btnApply;

                dlg.ShowDialog(this);
            }
        }

        private void ResetSelectedAccountCooldown()
        {
            string user = GetSelectedAccountUser();
            if (string.IsNullOrEmpty(user)) return;
            try
            {
                AureumVoterService.Instance.SetManualVoteStatus(user, null, true);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnAccountsCellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            DataGridViewColumn delCol = this.dgvAccounts.Columns["colDelete"];
            if (delCol != null && e.ColumnIndex == delCol.Index)
            {
                string user = this.dgvAccounts.Rows[e.RowIndex].Cells["colAccount"].Value as string;
                RemoveAccountWithConfirm(user);
            }
        }

        private void OnAccountsKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                RemoveSelectedAccountWithConfirm();
            }
        }

        private void OnAccountsMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            DataGridView.HitTestInfo hit = this.dgvAccounts.HitTest(e.X, e.Y);
            if (hit.RowIndex >= 0 && hit.RowIndex < this.dgvAccounts.Rows.Count)
            {
                this.dgvAccounts.ClearSelection();
                this.dgvAccounts.Rows[hit.RowIndex].Selected = true;
                AccountRowState st = GetRowState(hit.RowIndex);
                if (this.mnuTogglePause != null && st != null)
                {
                    this.mnuTogglePause.Text = st.Paused
                        ? LocalizationManager.T("aureum_voter.ctx_resume")
                        : LocalizationManager.T("aureum_voter.ctx_pause");
                }
            }
        }

        private void OnAccountDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= this.dgvAccounts.Rows.Count) return;
            DataGridViewColumn delCol = this.dgvAccounts.Columns["colDelete"];
            if (delCol != null && e.ColumnIndex == delCol.Index) return;

            string user = this.dgvAccounts.Rows[e.RowIndex].Cells["colAccount"].Value as string;
            bool paused = this.dgvAccounts.Rows[e.RowIndex].Tag is bool && (bool)this.dgvAccounts.Rows[e.RowIndex].Tag;
            TogglePauseForUser(user, paused);
        }

        private void ToggleSelectedAccountPause()
        {
            if (this.dgvAccounts.SelectedRows.Count == 0) return;
            DataGridViewRow row = this.dgvAccounts.SelectedRows[0];
            string user = row.Cells["colAccount"].Value as string;
            bool paused = row.Tag is bool && (bool)row.Tag;
            TogglePauseForUser(user, paused);
        }

        private void TogglePauseForUser(string user, bool currentlyPaused)
        {
            if (string.IsNullOrEmpty(user)) return;
            try
            {
                Dictionary<string, object> upd = new Dictionary<string, object>();
                upd["pausada"] = !currentlyPaused;
                AureumVoterService.Instance.UpdateAccount(user, upd);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RemoveSelectedAccountWithConfirm()
        {
            RemoveAccountWithConfirm(GetSelectedAccountUser());
        }

        private void RemoveAccountWithConfirm(string user)
        {
            if (string.IsNullOrEmpty(user)) return;

            DialogResult ans = MessageBox.Show(
                this,
                LocalizationManager.T("aureum_voter.confirm_delete", user),
                LocalizationManager.T("title.warning"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (ans != DialogResult.Yes) return;

            try
            {
                AureumVoterService.Instance.RemoveAccount(user);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSaveScheduleClicked(object sender, EventArgs e)
        {
            try
            {
                AureumVoterService.Instance.SaveSchedule(this.txtSchedTime.Text);
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDeleteScheduleClicked(object sender, EventArgs e)
        {
            try
            {
                AureumVoterService.Instance.DeleteSchedule();
                RefreshAllState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateSchedulePreviewLabel()
        {
            try
            {
                string h1, h2;
                VoterScheduler.Calculate12hTimes(this.txtSchedTime.Text, out h1, out h2);
                this.lblSchedPreview.Text = h1 + " / " + h2;
            }
            catch
            {
                this.lblSchedPreview.Text = "--:-- / --:--";
            }
        }

        private void OnVoteReminderSettingChanged(object sender, EventArgs e)
        {
            if (this.isPopulatingUi) return;
            this.progress.VoteReminderEnabled = this.chkVoteReminder.Checked;
            this.progress.VoteReminderSound = this.chkVoteSound.Checked;
            AureumProgressStore.Save(this.progress);
        }

        private void OnExternalProgressChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            MethodInvoker reload = delegate
            {
                if (this.IsDisposed) return;
                this.progress = AureumProgressStore.Load();
                this.isPopulatingUi = true;
                try
                {
                    if (this.chkVoteReminder != null) this.chkVoteReminder.Checked = this.progress.VoteReminderEnabled;
                    if (this.chkVoteSound != null) this.chkVoteSound.Checked = this.progress.VoteReminderSound;
                }
                finally
                {
                    this.isPopulatingUi = false;
                }
            };
            if (this.InvokeRequired) this.BeginInvoke(reload);
            else reload();
        }

        private void LoadInitialLogs()
        {
            List<VoterLogEntry> entries = AureumVoterService.Instance.GetLogsSnapshot();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                sb.AppendLine(entries[i].Linha);
            }
            if (sb.Length == 0)
            {
                sb.AppendLine(LocalizationManager.T("aureum_voter.console_ready"));
            }
            this.txtConsole.Text = sb.ToString();
            this.txtConsole.SelectionStart = this.txtConsole.TextLength;
            this.txtConsole.ScrollToCaret();
        }

        private void OnVoterLogPublished(VoterLogEntry entry)
        {
            if (this.IsDisposed || !this.IsHandleCreated || entry == null) return;
            MethodInvoker append = delegate
            {
                if (this.IsDisposed || this.txtConsole == null) return;
                if (this.txtConsole.Lines.Length > 350)
                {
                    string[] lines = this.txtConsole.Lines;
                    int keepFrom = Math.Max(0, lines.Length - 200);
                    StringBuilder sb = new StringBuilder();
                    for (int i = keepFrom; i < lines.Length; i++)
                    {
                        sb.AppendLine(lines[i]);
                    }
                    this.txtConsole.Text = sb.ToString();
                }
                this.txtConsole.AppendText(entry.Linha + Environment.NewLine);
                this.txtConsole.SelectionStart = this.txtConsole.TextLength;
                this.txtConsole.ScrollToCaret();
            };

            if (this.InvokeRequired) this.BeginInvoke(append);
            else append();
        }

        private void OnVoterStateChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            MethodInvoker refresh = delegate
            {
                if (!this.IsDisposed) RefreshAllState();
            };
            if (this.InvokeRequired) this.BeginInvoke(refresh);
            else refresh();
        }

        private void OnLiveTick(object sender, EventArgs e)
        {
            if (this.IsDisposed) return;

            DateTime nowUtc = DateTime.UtcNow;
            bool dark = ThemeManager.IsDarkMode;
            Color readyColor = dark ? Color.FromArgb(88, 224, 134) : Color.FromArgb(22, 138, 66);
            Color waitColor = dark ? Color.FromArgb(245, 190, 74) : Color.FromArgb(182, 108, 12);

            int votesAvail = 0;
            List<string> newlyReady = new List<string>();
            int rowCount = Math.Min(this.dgvAccounts.Rows.Count, this.rowStates.Count);

            for (int i = 0; i < rowCount; i++)
            {
                AccountRowState st = this.rowStates[i];
                DataGridViewRow row = this.dgvAccounts.Rows[i];
                if (st.Paused) continue;

                if (st.NextVoteUtc.HasValue)
                {
                    TimeSpan rem = st.NextVoteUtc.Value - nowUtc;
                    if (rem > TimeSpan.Zero)
                    {
                        string cdText = FormatLiveCountdown(rem);
                        if (!string.Equals(row.Cells["colVotes"].Value as string, cdText, StringComparison.Ordinal))
                        {
                            row.Cells["colVotes"].Value = cdText;
                        }
                        row.Cells["colVotes"].Style.ForeColor = waitColor;
                    }
                    else
                    {
                        st.NextVoteUtc = null;
                        if (st.WasInCooldown)
                        {
                            st.WasInCooldown = false;
                            newlyReady.Add(st.Usuario);
                        }
                        string readyText = LocalizationManager.T("aureum_voter.state_available");
                        row.Cells["colVotes"].Value = readyText;
                        row.Cells["colVotes"].Style.ForeColor = readyColor;
                        votesAvail++;
                    }
                }
                else
                {
                    votesAvail++;
                }
            }

            if (newlyReady.Count > 0)
            {
                UpdateSummaryLabel(votesAvail);
                if (this.enableVoteAlertDispatch && this.progress.VoteReminderEnabled)
                {
                    if (this.progress.VoteReminderSound)
                    {
                        try { SystemSounds.Exclamation.Play(); } catch { }
                    }
                    string names = string.Join(", ", newlyReady.ToArray());
                    string alertMsg = LocalizationManager.T("aureum.vote_alert_body", names);
                    Action<string> notify = this.VoteNotificationRequested;
                    if (notify != null)
                    {
                        notify(alertMsg);
                    }
                }
            }
        }

        private static string FormatLiveCountdown(TimeSpan rem)
        {
            int totalHours = (int)rem.TotalHours;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}h {1:00}m {2:00}s", totalHours, rem.Minutes, rem.Seconds);
        }

        private void UpdateSummaryLabel(int votesAvail)
        {
            this.lblSummaryStats.Text = LocalizationManager.T(
                "aureum_voter.summary",
                this.lastActiveCount,
                this.lastRouletteDoneCount,
                this.lastActiveCount,
                votesAvail,
                this.lastScheduleSummary);
        }

        public void RefreshAllState()
        {
            string selectedUserBefore = GetSelectedAccountUser();
            int firstDisplayedBefore = this.dgvAccounts.Rows.Count > 0 ? this.dgvAccounts.FirstDisplayedScrollingRowIndex : -1;

            Dictionary<string, object> state = AureumVoterService.Instance.GetStatePayload();
            Dictionary<string, object> sched = AureumVoterService.Instance.GetSchedule();

            IList contas = state["contas"] as IList;
            IDictionary<string, object> cfg = state["config"] as IDictionary<string, object>;
            IDictionary<string, object> exec = state["execucao"] as IDictionary<string, object>;
            bool running = exec != null && VoterConfig.GetBool(exec, "executando", false);

            int activeCount = 0;
            int rouletteDone = 0;
            int votesAvail = 0;
            DateTime nowUtc = DateTime.UtcNow;

            this.dgvAccounts.Rows.Clear();
            this.rowStates.Clear();

            string txtPaused = LocalizationManager.T("aureum_voter.state_paused");
            string txtActive = LocalizationManager.T("aureum_voter.state_active");
            string txtDone = LocalizationManager.T("aureum_voter.state_done");
            string txtPending = LocalizationManager.T("aureum_voter.state_pending");
            string txtAvail = LocalizationManager.T("aureum_voter.state_available");

            if (contas != null)
            {
                for (int i = 0; i < contas.Count; i++)
                {
                    IDictionary<string, object> c = contas[i] as IDictionary<string, object>;
                    if (c == null) continue;
                    string usuario = VoterConfig.GetString(c, "usuario", "");
                    bool paused = VoterConfig.GetBool(c, "pausada", false);
                    bool rDone = VoterConfig.GetBool(c, "roleta_feita", false);
                    bool vDisp = VoterConfig.GetBool(c, "votos_disponivel", false);
                    int remSeconds = VoterConfig.GetInt(c, "votos_restante_s", 0);

                    DateTime? nextUtc = (!paused && !vDisp && remSeconds > 0)
                        ? nowUtc.AddSeconds(remSeconds)
                        : (DateTime?)null;

                    if (!paused)
                    {
                        activeCount++;
                        if (rDone) rouletteDone++;
                        if (!nextUtc.HasValue) votesAvail++;
                    }

                    string rCell = paused ? txtPaused : (rDone ? txtDone : txtPending);
                    string vCell = paused
                        ? txtPaused
                        : (nextUtc.HasValue ? FormatLiveCountdown(TimeSpan.FromSeconds(remSeconds)) : txtAvail);
                    string sCell = paused ? txtPaused : txtActive;

                    int idx = this.dgvAccounts.Rows.Add(usuario, rCell, vCell, sCell, "✕");
                    this.dgvAccounts.Rows[idx].Tag = paused;

                    this.rowStates.Add(new AccountRowState
                    {
                        Usuario = usuario,
                        Paused = paused,
                        RouletteDone = rDone,
                        NextVoteUtc = nextUtc,
                        WasInCooldown = nextUtc.HasValue
                    });
                }
            }

            if (!string.IsNullOrEmpty(selectedUserBefore))
            {
                for (int i = 0; i < this.dgvAccounts.Rows.Count; i++)
                {
                    if (string.Equals(this.dgvAccounts.Rows[i].Cells["colAccount"].Value as string, selectedUserBefore, StringComparison.Ordinal))
                    {
                        this.dgvAccounts.ClearSelection();
                        this.dgvAccounts.Rows[i].Selected = true;
                        break;
                    }
                }
            }
            if (firstDisplayedBefore >= 0 && firstDisplayedBefore < this.dgvAccounts.Rows.Count)
            {
                try { this.dgvAccounts.FirstDisplayedScrollingRowIndex = firstDisplayedBefore; } catch { }
            }

            bool schedActive = VoterConfig.GetBool(sched, "ativo", false);
            string[] schedHrs = sched["horarios"] as string[];
            this.lastScheduleSummary = schedActive && schedHrs != null ? string.Join("/", schedHrs) : LocalizationManager.T("aureum_voter.sched_off");
            this.lastActiveCount = activeCount;
            this.lastRouletteDoneCount = rouletteDone;

            this.runDot.CustomColor = running
                ? Color.FromArgb(46, 204, 113)
                : (activeCount > 0 ? Color.FromArgb(244, 217, 122) : Color.FromArgb(158, 140, 102));
            this.btnRunNow.Enabled = !running && activeCount > 0;
            this.btnSyncSite.Enabled = !running && activeCount > 0;
            UpdateSummaryLabel(votesAvail);
            UpdateSelectionDependentButtons();

            this.isPopulatingUi = true;
            try
            {
                if (cfg != null)
                {
                    this.chkHeadlessRun.Checked = VoterConfig.GetBool(cfg, "headless", false);
                }
                if (!this.txtSchedTime.Focused)
                {
                    this.txtSchedTime.Text = VoterConfig.GetString(sched, "hora_inicial", "08:00");
                }
                UpdateSchedulePreviewLabel();
            }
            finally
            {
                this.isPopulatingUi = false;
            }

            this.lblSchedBadge.Text = schedActive ? LocalizationManager.T("aureum_voter.sched_on") : LocalizationManager.T("aureum_voter.sched_off");
            this.lblSchedBadge.ForeColor = schedActive ? Color.FromArgb(46, 204, 113) : Color.FromArgb(158, 140, 102);
            this.btnDeleteSchedule.Enabled = schedActive;

            ApplyCustomThemeStyling();
        }

        public void ApplyLocalizedTexts()
        {
            this.btnOpenWebUi.Text = LocalizationManager.T("aureum_voter.open_web");
            this.btnRunNow.Text = LocalizationManager.T("aureum_voter.run_now");
            this.btnSyncSite.Text = LocalizationManager.T("aureum_voter.sync_site");
            this.btnQuickAdd.Text = LocalizationManager.T("aureum_voter.quick_add");
            this.btnRemoveAccount.Text = LocalizationManager.T("aureum_voter.remove_account");
            this.btnManualTime.Text = LocalizationManager.T("aureum_voter.manual_time");
            this.btnOpenVotePage.Text = LocalizationManager.T("aureum_voter.open_site");
            UpdateToggleSidePanelButtonText();

            this.lblSchedTitle.Text = LocalizationManager.T("aureum_voter.sched_title");
            this.chkHeadlessRun.Text = LocalizationManager.T("aureum_voter.headless");
            this.btnSaveSchedule.Text = LocalizationManager.T("aureum_voter.sched_enable");
            this.btnDeleteSchedule.Text = LocalizationManager.T("aureum_voter.sched_disable");
            this.chkVoteReminder.Text = LocalizationManager.T("aureum.vote_reminder");
            this.chkVoteSound.Text = LocalizationManager.T("aureum.vote_sound");

            this.dgvAccounts.Columns["colAccount"].HeaderText = LocalizationManager.T("aureum_voter.col_account");
            this.dgvAccounts.Columns["colRoulette"].HeaderText = LocalizationManager.T("aureum_voter.col_roulette");
            this.dgvAccounts.Columns["colVotes"].HeaderText = LocalizationManager.T("aureum_voter.col_votes");
            this.dgvAccounts.Columns["colState"].HeaderText = LocalizationManager.T("aureum_voter.col_state");

            if (this.accountContextMenu != null)
            {
                this.mnuSyncAccount.Text = LocalizationManager.T("aureum_voter.ctx_sync");
                this.mnuRunAccount.Text = LocalizationManager.T("aureum_voter.ctx_run");
                this.mnuSetManualTime.Text = LocalizationManager.T("aureum_voter.ctx_manual_time");
                this.mnuResetVoteCooldown.Text = LocalizationManager.T("aureum_voter.ctx_reset_vote");
                this.mnuTogglePause.Text = LocalizationManager.T("aureum_voter.ctx_pause");
                this.mnuDeleteAccount.Text = LocalizationManager.T("aureum_voter.ctx_delete");
            }

            this.voterToolTip.SetToolTip(this.btnOpenWebUi, LocalizationManager.T("tooltip.aureum_voter_web"));
            this.voterToolTip.SetToolTip(this.btnRunNow, LocalizationManager.T("tooltip.aureum_voter_run"));
            this.voterToolTip.SetToolTip(this.btnSyncSite, LocalizationManager.T("tooltip.aureum_voter_sync"));
            this.voterToolTip.SetToolTip(this.btnRemoveAccount, LocalizationManager.T("tooltip.aureum_voter_remove"));
            this.voterToolTip.SetToolTip(this.btnManualTime, LocalizationManager.T("tooltip.aureum_voter_manual"));
            this.voterToolTip.SetToolTip(this.btnOpenVotePage, LocalizationManager.T("tooltip.aureum_open_vote"));
            this.voterToolTip.SetToolTip(this.btnToggleSidePanel, LocalizationManager.T("tooltip.aureum_voter_toggle_panel"));
            this.voterToolTip.SetToolTip(this.dgvAccounts, LocalizationManager.T("tooltip.aureum_voter_grid"));
            this.voterToolTip.SetToolTip(this.btnSaveSchedule, LocalizationManager.T("tooltip.aureum_voter_sched"));
            this.voterToolTip.SetToolTip(this.chkVoteReminder, LocalizationManager.T("tooltip.aureum_vote_reminder"));
            this.voterToolTip.SetToolTip(this.chkVoteSound, LocalizationManager.T("tooltip.aureum_vote_sound"));
        }

        public void ApplyCustomThemeStyling()
        {
            bool dark = ThemeManager.IsDarkMode;
            Color cardBg = dark ? Color.FromArgb(30, 21, 7) : Color.FromArgb(255, 252, 243);
            Color border = dark ? Color.FromArgb(89, 66, 20) : Color.FromArgb(212, 192, 152);
            Color goldBtnBg = dark ? Color.FromArgb(212, 175, 55) : Color.FromArgb(184, 138, 28);
            Color goldBtnFore = dark ? Color.FromArgb(18, 12, 3) : Color.White;
            Color goldBtnBorder = dark ? Color.FromArgb(244, 217, 122) : Color.FromArgb(148, 108, 16);

            ModernCardPanel[] cards = new ModernCardPanel[] { this.cardTop, this.cardSchedule, this.cardConsole };
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].BackColor = cardBg;
                    cards[i].BorderColor = border;
                }
            }

            if (this.pnlSideDivider != null)
            {
                this.pnlSideDivider.BackColor = border;
            }

            if (this.btnOpenWebUi != null)
            {
                this.btnOpenWebUi.FlatStyle = FlatStyle.Flat;
                this.btnOpenWebUi.BackColor = goldBtnBg;
                this.btnOpenWebUi.ForeColor = goldBtnFore;
                this.btnOpenWebUi.FlatAppearance.BorderColor = goldBtnBorder;
                this.btnOpenWebUi.FlatAppearance.BorderSize = 1;
            }

            if (this.dgvAccounts != null)
            {
                Color bg = dark ? Color.FromArgb(26, 18, 6) : Color.FromArgb(255, 253, 246);
                Color gridColor = dark ? Color.FromArgb(72, 52, 18) : Color.FromArgb(218, 200, 162);
                Color headerBg = dark ? Color.FromArgb(46, 33, 10) : Color.FromArgb(242, 229, 194);
                Color headerFore = dark ? Color.FromArgb(244, 217, 122) : Color.FromArgb(62, 44, 16);
                Color textFore = dark ? Color.FromArgb(236, 224, 192) : Color.FromArgb(42, 30, 14);
                Color selBg = dark ? Color.FromArgb(74, 54, 16) : Color.FromArgb(236, 216, 162);

                Color readyColor = dark ? Color.FromArgb(88, 224, 134) : Color.FromArgb(22, 138, 66);
                Color waitColor = dark ? Color.FromArgb(245, 190, 74) : Color.FromArgb(182, 108, 12);
                Color mutedColor = dark ? Color.FromArgb(148, 134, 102) : Color.FromArgb(128, 114, 88);
                Color deleteBg = dark ? Color.FromArgb(66, 28, 22) : Color.FromArgb(252, 232, 228);
                Color deleteFore = dark ? Color.FromArgb(244, 132, 120) : Color.FromArgb(166, 38, 28);

                this.dgvAccounts.BackgroundColor = bg;
                this.dgvAccounts.GridColor = gridColor;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.BackColor = headerBg;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.ForeColor = headerFore;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerBg;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.SelectionForeColor = headerFore;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.Font = this.smallBoldFont;
                this.dgvAccounts.DefaultCellStyle.BackColor = bg;
                this.dgvAccounts.DefaultCellStyle.ForeColor = textFore;
                this.dgvAccounts.DefaultCellStyle.Font = this.smallFont;
                this.dgvAccounts.DefaultCellStyle.SelectionBackColor = selBg;
                this.dgvAccounts.DefaultCellStyle.SelectionForeColor = textFore;

                int count = Math.Min(this.dgvAccounts.Rows.Count, this.rowStates.Count);
                for (int i = 0; i < count; i++)
                {
                    DataGridViewRow row = this.dgvAccounts.Rows[i];
                    AccountRowState st = this.rowStates[i];
                    if (st.Paused)
                    {
                        row.DefaultCellStyle.ForeColor = mutedColor;
                        row.Cells["colRoulette"].Style.ForeColor = mutedColor;
                        row.Cells["colVotes"].Style.ForeColor = mutedColor;
                        row.Cells["colState"].Style.ForeColor = mutedColor;
                    }
                    else
                    {
                        row.DefaultCellStyle.ForeColor = textFore;
                        row.Cells["colRoulette"].Style.ForeColor = st.RouletteDone ? readyColor : waitColor;
                        row.Cells["colVotes"].Style.ForeColor = st.NextVoteUtc.HasValue ? waitColor : readyColor;
                        row.Cells["colState"].Style.ForeColor = readyColor;
                    }

                    row.Cells["colDelete"].Style.BackColor = deleteBg;
                    row.Cells["colDelete"].Style.ForeColor = deleteFore;
                    row.Cells["colDelete"].Style.SelectionBackColor = deleteBg;
                    row.Cells["colDelete"].Style.SelectionForeColor = deleteFore;
                }
            }

            if (this.txtConsole != null)
            {
                this.txtConsole.BackColor = dark ? Color.FromArgb(16, 11, 3) : Color.FromArgb(250, 244, 226);
                this.txtConsole.ForeColor = dark ? Color.FromArgb(228, 216, 185) : Color.FromArgb(42, 30, 14);
            }
        }

        private static void OpenExternalUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logger.Warn("AureumVoterForm", "Failed to open URL: " + url, ex);
            }
        }

        public void Update(ISubject subject)
        {
            Subject subj = subject as Subject;
            if (subj == null || subj.Message == null) return;
            if (subj.Message.code == MessageCode.LANGUAGE_CHANGED)
            {
                ApplyLocalizedTexts();
                RefreshAllState();
            }
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            ApplyCustomThemeStyling();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                AureumProgressStore.ProgressChanged -= OnExternalProgressChanged;
                AureumVoterService.Instance.StateChanged -= OnVoterStateChanged;
                AureumVoterService.Instance.LogPublished -= OnVoterLogPublished;
                if (this.liveTickTimer != null)
                {
                    this.liveTickTimer.Stop();
                    this.liveTickTimer.Dispose();
                    this.liveTickTimer = null;
                }
                if (this.accountContextMenu != null)
                {
                    this.accountContextMenu.Dispose();
                    this.accountContextMenu = null;
                }
                if (this.voterToolTip != null)
                {
                    this.voterToolTip.Dispose();
                }
                if (this.monoFont != null)
                {
                    this.monoFont.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}

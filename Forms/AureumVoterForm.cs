using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading;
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
        private List<AureumVoteSite> activeTopsites;
        private AureumProgressData progress;

        private readonly ToolTip voterToolTip;
        private readonly Font regularFont;
        private readonly Font boldFont;
        private readonly Font smallFont;
        private readonly Font smallBoldFont;
        private readonly Font monoFont;

        private SegmentedTabButton btnSubAuto;
        private SegmentedTabButton btnSubManual;
        private Panel panelAutoVoter;
        private Panel panelManualVote;

        private ModernCardPanel cardTop;
        private StatusDot runDot;
        private Label lblSummaryStats;
        private Button btnOpenWebUi;
        private Button btnRunNow;
        private Button btnQuickAdd;

        private DataGridView dgvAccounts;

        private ModernCardPanel cardSchedule;
        private Label lblSchedTitle;
        private Label lblSchedBadge;
        private TextBox txtSchedTime;
        private Label lblSchedPreview;
        private CheckBox chkHeadlessRun;
        private Button btnSaveSchedule;
        private Button btnDeleteSchedule;

        private ModernCardPanel cardConsole;
        private TextBox txtConsole;

        // Manual vote timer controls (Hora da Votação 12h)
        private System.Windows.Forms.Timer voteTickTimer;
        private Button btnOpenVotePage;
        private Button btnMarkAllVoted;
        private Button btnRefreshTopsites;
        private Panel panelTopsitesList;
        private CheckBox chkVoteReminder;
        private CheckBox chkVoteSound;
        private Label lblVoteStatusInfo;
        private readonly List<VoteSiteCardControls> voteCardControls = new List<VoteSiteCardControls>();

        private string activeSubTab = "auto"; // "auto" | "manual"
        private bool isPopulatingUi;
        private bool isRefreshingRemoteTopsites;

        public string ActiveSubTab { get { return this.activeSubTab; } }

        public event Action<string> VoteNotificationRequested;

        private sealed class VoteSiteCardControls
        {
            public AureumVoteSite Site;
            public Panel CardPanel;
            public StatusDot Dot;
            public Label TitleLabel;
            public Label SubLabel;
            public Label CountdownLabel;
            public Button VoteButton;
            public Button ResetButton;
            public Label LastVoteLabel;
            public TextBox LastVoteTimeBox;
            public Button ApplyTimeButton;
        }

        public AureumVoterForm(Subject subject, bool enableVoteAlertDispatch = true)
        {
            this.subject = subject;
            this.enableVoteAlertDispatch = enableVoteAlertDispatch;
            this.catalog = AureumCatalog.Load();
            this.activeTopsites = new List<AureumVoteSite>(this.catalog.Topsites);
            this.progress = AureumProgressStore.Load();

            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(616, 289);
            this.DoubleBuffered = true;

            this.regularFont = FontManager.Get(8.5F, FontStyle.Regular);
            this.boldFont = FontManager.Get(8.5F, FontStyle.Bold);
            this.smallFont = FontManager.Get(8F, FontStyle.Regular);
            this.smallBoldFont = FontManager.Get(8F, FontStyle.Bold);
            this.monoFont = new Font("Consolas", 7.8F, FontStyle.Regular);

            this.voterToolTip = FormUtils.CreateHelpToolTip();

            BuildUi();

            this.voteTickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            this.voteTickTimer.Tick += (s, e) => RefreshVoteCountdowns(true);
            this.voteTickTimer.Start();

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
            SelectSubTab("auto");
            ApplyCustomThemeStyling();
        }

        private void BuildUi()
        {
            this.btnSubAuto = new SegmentedTabButton("Auto-Voter (Contas & 12h)")
            {
                Location = new Point(6, 4),
                Name = "btnVoterSubAuto",
                Size = new Size(204, 25),
                IsActive = true
            };
            this.btnSubAuto.Click += (s, e) => SelectSubTab("auto");

            this.btnSubManual = new SegmentedTabButton("Hora da Votação (Timer 12h)")
            {
                Location = new Point(216, 4),
                Name = "btnVoterSubManual",
                Size = new Size(204, 25),
                IsActive = false
            };
            this.btnSubManual.Click += (s, e) => SelectSubTab("manual");

            this.Controls.Add(this.btnSubAuto);
            this.Controls.Add(this.btnSubManual);

            BuildAutoVoterPanel();
            BuildManualVotePanel();
        }

        private void BuildAutoVoterPanel()
        {
            this.panelAutoVoter = new Panel
            {
                Location = new Point(0, 32),
                Name = "panelVoterAuto",
                Size = new Size(616, 257),
                Visible = true
            };

            // Top bar: 6, 2, 604 x 52
            this.cardTop = new ModernCardPanel
            {
                Location = new Point(6, 2),
                Name = "cardVoterTop",
                Size = new Size(604, 52),
                CornerRadius = 8
            };

            this.runDot = new StatusDot
            {
                Location = new Point(12, 11),
                Name = "voterRunDot"
            };

            this.lblSummaryStats = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(26, 6),
                Name = "lblVoterSummaryStats",
                Size = new Size(274, 40),
                Text = ""
            };

            this.btnOpenWebUi = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(304, 11),
                Name = "btnVoterOpenWeb",
                Size = new Size(124, 30),
                Text = "Abrir Painel Web",
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false,
                UseVisualStyleBackColor = false
            };
            this.btnOpenWebUi.Click += OnOpenWebClicked;

            this.btnRunNow = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(434, 11),
                Name = "btnVoterRunNow",
                Size = new Size(92, 30),
                Text = "Rodar Agora",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnRunNow.Click += OnRunNowClicked;

            this.btnQuickAdd = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(532, 11),
                Name = "btnVoterQuickAdd",
                Size = new Size(62, 30),
                Text = "+ Conta",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnQuickAdd.Click += OnQuickAddClicked;

            this.cardTop.Controls.Add(this.runDot);
            this.cardTop.Controls.Add(this.lblSummaryStats);
            this.cardTop.Controls.Add(this.btnOpenWebUi);
            this.cardTop.Controls.Add(this.btnRunNow);
            this.cardTop.Controls.Add(this.btnQuickAdd);

            // Middle Left: Accounts Grid (6, 58, 398 x 118)
            this.dgvAccounts = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeight = 24,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                Location = new Point(6, 58),
                MultiSelect = false,
                Name = "dgvVoterAccounts",
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(398, 118)
            };
            this.dgvAccounts.RowTemplate.Height = 21;
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colAccount", HeaderText = "Conta", Width = 126 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRoulette", HeaderText = "Roleta", Width = 72 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colVotes", HeaderText = "Votos", Width = 120 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colState", HeaderText = "Estado", Width = 62 });
            this.dgvAccounts.CellDoubleClick += OnAccountDoubleClick;

            // Middle Right: 12h Scheduler Card (410, 58, 200 x 118)
            this.cardSchedule = new ModernCardPanel
            {
                Location = new Point(410, 58),
                Name = "cardVoterSchedule",
                Size = new Size(200, 118),
                CornerRadius = 8
            };

            this.lblSchedTitle = new Label
            {
                AutoSize = true,
                Font = this.smallBoldFont,
                Location = new Point(10, 6),
                Name = "lblVoterSchedTitle",
                Text = "Agenda 12h"
            };

            this.lblSchedBadge = new Label
            {
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(116, 6),
                Name = "lblVoterSchedBadge",
                Size = new Size(74, 16),
                Text = "Inativo",
                TextAlign = ContentAlignment.MiddleRight
            };

            this.txtSchedTime = new TextBox
            {
                Font = this.regularFont,
                Location = new Point(10, 26),
                MaxLength = 5,
                Name = "txtVoterSchedTime",
                Size = new Size(56, 22),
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
                Location = new Point(72, 29),
                Name = "lblVoterSchedPreview",
                Size = new Size(118, 17),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = "08:00 / 20:00"
            };

            this.chkHeadlessRun = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(10, 54),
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
                Size = new Size(92, 26),
                Text = "Ativar 12h",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnSaveSchedule.Click += OnSaveScheduleClicked;

            this.btnDeleteSchedule = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(108, 82),
                Name = "btnVoterDeleteSchedule",
                Size = new Size(82, 26),
                Text = "Desativar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnDeleteSchedule.Click += OnDeleteScheduleClicked;

            this.cardSchedule.Controls.Add(this.lblSchedTitle);
            this.cardSchedule.Controls.Add(this.lblSchedBadge);
            this.cardSchedule.Controls.Add(this.txtSchedTime);
            this.cardSchedule.Controls.Add(this.lblSchedPreview);
            this.cardSchedule.Controls.Add(this.chkHeadlessRun);
            this.cardSchedule.Controls.Add(this.btnSaveSchedule);
            this.cardSchedule.Controls.Add(this.btnDeleteSchedule);

            // Bottom Console Card (6, 180, 604 x 73)
            this.cardConsole = new ModernCardPanel
            {
                Location = new Point(6, 180),
                Name = "cardVoterConsole",
                Size = new Size(604, 73),
                CornerRadius = 8
            };

            this.txtConsole = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = this.monoFont,
                Location = new Point(8, 5),
                Multiline = true,
                Name = "txtVoterConsole",
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Size = new Size(588, 63),
                WordWrap = false
            };

            this.cardConsole.Controls.Add(this.txtConsole);

            this.panelAutoVoter.Controls.Add(this.cardTop);
            this.panelAutoVoter.Controls.Add(this.dgvAccounts);
            this.panelAutoVoter.Controls.Add(this.cardSchedule);
            this.panelAutoVoter.Controls.Add(this.cardConsole);
            this.Controls.Add(this.panelAutoVoter);
        }

        private void BuildManualVotePanel()
        {
            this.panelManualVote = new Panel
            {
                Location = new Point(0, 32),
                Name = "panelVoterManual",
                Size = new Size(616, 257),
                Visible = false
            };

            this.btnOpenVotePage = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(6, 4),
                Name = "btnOpenVotePage",
                Size = new Size(218, 25),
                Text = "Abrir aureumro.com/votar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnOpenVotePage.Click += (s, e) => OpenExternalUrl(this.catalog.VotePageUrl);

            this.btnMarkAllVoted = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(230, 4),
                Name = "btnMarkAllVoted",
                Size = new Size(196, 25),
                Text = "Marcar Todos (12h)",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnMarkAllVoted.Click += (s, e) => MarkAllSitesVoted();

            this.btnRefreshTopsites = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(432, 4),
                Name = "btnRefreshTopsites",
                Size = new Size(178, 25),
                Text = "Sincronizar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnRefreshTopsites.Click += (s, e) => RefreshRemoteTopsitesAsync();

            this.panelTopsitesList = new Panel
            {
                AutoScroll = true,
                Location = new Point(6, 34),
                Name = "panelTopsitesList",
                Size = new Size(604, 152)
            };

            this.chkVoteReminder = new CheckBox
            {
                AutoSize = true,
                Checked = this.progress.VoteReminderEnabled,
                Cursor = Cursors.Hand,
                Font = this.regularFont,
                Location = new Point(8, 192),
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
                Font = this.regularFont,
                Location = new Point(240, 192),
                Name = "chkVoteSound",
                Text = "Tocar som no lembrete",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkVoteSound.CheckedChanged += OnVoteReminderSettingChanged;

            this.lblVoteStatusInfo = new Label
            {
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(8, 215),
                Name = "lblVoteStatusInfo",
                Size = new Size(600, 36),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                UseMnemonic = false
            };

            this.panelManualVote.Controls.Add(this.btnOpenVotePage);
            this.panelManualVote.Controls.Add(this.btnMarkAllVoted);
            this.panelManualVote.Controls.Add(this.btnRefreshTopsites);
            this.panelManualVote.Controls.Add(this.panelTopsitesList);
            this.panelManualVote.Controls.Add(this.chkVoteReminder);
            this.panelManualVote.Controls.Add(this.chkVoteSound);
            this.panelManualVote.Controls.Add(this.lblVoteStatusInfo);
            this.Controls.Add(this.panelManualVote);

            RebuildVoteCards();
        }

        public void SelectSubTab(string subTab)
        {
            bool isManual = string.Equals(subTab, "manual", StringComparison.OrdinalIgnoreCase);
            this.activeSubTab = isManual ? "manual" : "auto";

            this.btnSubAuto.IsActive = !isManual;
            this.btnSubManual.IsActive = isManual;

            if (this.panelAutoVoter != null)
            {
                this.panelAutoVoter.Visible = !isManual;
            }
            if (this.panelManualVote != null)
            {
                this.panelManualVote.Visible = isManual;
            }

            if (isManual)
            {
                RefreshVoteCountdowns(false);
            }
            else
            {
                RefreshAllState();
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

        private void OnAccountDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= this.dgvAccounts.Rows.Count) return;
            DataGridViewRow row = this.dgvAccounts.Rows[e.RowIndex];
            string user = row.Cells["colAccount"].Value as string;
            bool paused = row.Tag is bool && (bool)row.Tag;
            if (string.IsNullOrEmpty(user)) return;

            try
            {
                Dictionary<string, object> upd = new Dictionary<string, object>();
                upd["pausada"] = !paused;
                AureumVoterService.Instance.UpdateAccount(user, upd);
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

        public void RefreshAllState()
        {
            Dictionary<string, object> state = AureumVoterService.Instance.GetStatePayload();
            Dictionary<string, object> sched = AureumVoterService.Instance.GetSchedule();

            IList contas = state["contas"] as IList;
            IDictionary<string, object> cfg = state["config"] as IDictionary<string, object>;
            IDictionary<string, object> exec = state["execucao"] as IDictionary<string, object>;
            bool running = exec != null && VoterConfig.GetBool(exec, "executando", false);

            int activeCount = 0;
            int rouletteDone = 0;
            int votesAvail = 0;

            this.dgvAccounts.Rows.Clear();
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
                    string vTxt = VoterConfig.GetString(c, "votos_texto", "");

                    if (!paused)
                    {
                        activeCount++;
                        if (rDone) rouletteDone++;
                        if (vDisp) votesAvail++;
                    }

                    string rCell = paused ? "Pausada" : (rDone ? "Feita" : "Pendente");
                    string vCell = paused ? "Pausada" : (vDisp ? "Disponível" : vTxt);
                    string sCell = paused ? "Pausada" : "Ativa";

                    int idx = this.dgvAccounts.Rows.Add(usuario, rCell, vCell, sCell);
                    this.dgvAccounts.Rows[idx].Tag = paused;
                }
            }

            bool schedActive = VoterConfig.GetBool(sched, "ativo", false);
            string[] schedHrs = sched["horarios"] as string[];
            string schedSummary = schedActive && schedHrs != null ? string.Join("/", schedHrs) : LocalizationManager.T("aureum_voter.sched_off");

            this.runDot.CustomColor = running
                ? Color.FromArgb(46, 204, 113)
                : (activeCount > 0 ? Color.FromArgb(244, 217, 122) : Color.FromArgb(158, 140, 102));
            this.btnRunNow.Enabled = !running && activeCount > 0;
            this.lblSummaryStats.Text = LocalizationManager.T(
                "aureum_voter.summary",
                activeCount,
                rouletteDone,
                activeCount,
                votesAvail,
                schedSummary);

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
            this.btnSubAuto.Text = LocalizationManager.T("aureum_voter.sub_auto");
            this.btnSubManual.Text = LocalizationManager.T("aureum_voter.sub_manual");

            this.btnOpenWebUi.Text = LocalizationManager.T("aureum_voter.open_web");
            this.btnRunNow.Text = LocalizationManager.T("aureum_voter.run_now");
            this.btnQuickAdd.Text = LocalizationManager.T("aureum_voter.quick_add");
            this.lblSchedTitle.Text = LocalizationManager.T("aureum_voter.sched_title");
            this.chkHeadlessRun.Text = LocalizationManager.T("aureum_voter.headless");
            this.btnSaveSchedule.Text = LocalizationManager.T("aureum_voter.sched_enable");
            this.btnDeleteSchedule.Text = LocalizationManager.T("aureum_voter.sched_disable");

            this.btnOpenVotePage.Text = LocalizationManager.T("aureum.open_vote_page");
            this.btnMarkAllVoted.Text = LocalizationManager.T("aureum.mark_all_voted");
            this.btnRefreshTopsites.Text = LocalizationManager.T("aureum.sync_topsites");
            this.chkVoteReminder.Text = LocalizationManager.T("aureum.vote_reminder");
            this.chkVoteSound.Text = LocalizationManager.T("aureum.vote_sound");
            this.lblVoteStatusInfo.Text = LocalizationManager.T("aureum.vote_info");

            this.dgvAccounts.Columns["colAccount"].HeaderText = LocalizationManager.T("aureum_voter.col_account");
            this.dgvAccounts.Columns["colRoulette"].HeaderText = LocalizationManager.T("aureum_voter.col_roulette");
            this.dgvAccounts.Columns["colVotes"].HeaderText = LocalizationManager.T("aureum_voter.col_votes");
            this.dgvAccounts.Columns["colState"].HeaderText = LocalizationManager.T("aureum_voter.col_state");

            this.voterToolTip.SetToolTip(this.btnSubAuto, LocalizationManager.T("tooltip.aureum_voter_sub_auto"));
            this.voterToolTip.SetToolTip(this.btnSubManual, LocalizationManager.T("tooltip.aureum_sub_vote"));
            this.voterToolTip.SetToolTip(this.btnOpenWebUi, LocalizationManager.T("tooltip.aureum_voter_web"));
            this.voterToolTip.SetToolTip(this.btnRunNow, LocalizationManager.T("tooltip.aureum_voter_run"));
            this.voterToolTip.SetToolTip(this.dgvAccounts, LocalizationManager.T("tooltip.aureum_voter_grid"));
            this.voterToolTip.SetToolTip(this.btnSaveSchedule, LocalizationManager.T("tooltip.aureum_voter_sched"));
            this.voterToolTip.SetToolTip(this.btnOpenVotePage, LocalizationManager.T("tooltip.aureum_open_vote"));
            this.voterToolTip.SetToolTip(this.btnMarkAllVoted, LocalizationManager.T("tooltip.aureum_mark_all_voted"));
            this.voterToolTip.SetToolTip(this.btnRefreshTopsites, LocalizationManager.T("tooltip.aureum_sync_topsites"));
            this.voterToolTip.SetToolTip(this.chkVoteReminder, LocalizationManager.T("tooltip.aureum_vote_reminder"));
            this.voterToolTip.SetToolTip(this.chkVoteSound, LocalizationManager.T("tooltip.aureum_vote_sound"));

            RebuildVoteCards();
        }

        private void RebuildVoteCards()
        {
            this.panelTopsitesList.SuspendLayout();
            try
            {
                this.panelTopsitesList.Controls.Clear();
                this.voteCardControls.Clear();

                int y = 2;
                int cardWidth = this.activeTopsites.Count > 2 ? 582 : 598;

                for (int i = 0; i < this.activeTopsites.Count; i++)
                {
                    AureumVoteSite site = this.activeTopsites[i];

                    Panel card = new Panel
                    {
                        BorderStyle = BorderStyle.FixedSingle,
                        Location = new Point(2, y),
                        Name = "cardVoteSite_" + site.Code,
                        Size = new Size(cardWidth, 64),
                        Tag = ThemeManager.PRESERVE_COLORS_TAG
                    };

                    StatusDot dot = new StatusDot
                    {
                        Location = new Point(11, 14),
                        Name = "dotVote_" + site.Code
                    };

                    Label lblTitle = new Label
                    {
                        AutoSize = false,
                        Font = this.boldFont,
                        Location = new Point(26, 8),
                        Size = new Size(216, 18),
                        Text = site.Name,
                        UseMnemonic = false
                    };

                    Label lblSub = new Label
                    {
                        AutoEllipsis = true,
                        AutoSize = false,
                        Font = this.smallFont,
                        Location = new Point(26, 30),
                        Size = new Size(220, 28),
                        Text = LocalizationManager.T("aureum.vote_site_meta", site.Points, site.CooldownHours),
                        UseMnemonic = false
                    };

                    Label lblCountdown = new Label
                    {
                        AutoSize = false,
                        Font = this.boldFont,
                        Location = new Point(250, 18),
                        Size = new Size(124, 26),
                        TextAlign = ContentAlignment.MiddleCenter,
                        UseMnemonic = false,
                        Tag = ThemeManager.PRESERVE_COLORS_TAG
                    };

                    AureumVoteSite capturedSite = site;
                    Button btnVote = new Button
                    {
                        Cursor = Cursors.Hand,
                        Font = this.smallBoldFont,
                        Location = new Point(cardWidth - 196, 6),
                        Name = "btnVoteSite_" + site.Code,
                        Size = new Size(124, 24),
                        Text = LocalizationManager.T("aureum.vote_now", site.CooldownHours),
                        UseMnemonic = false,
                        UseVisualStyleBackColor = true
                    };
                    btnVote.Click += (s, e) => OnVoteSiteClicked(capturedSite);

                    Button btnReset = new Button
                    {
                        Cursor = Cursors.Hand,
                        Font = this.smallFont,
                        Location = new Point(cardWidth - 66, 6),
                        Name = "btnResetVote_" + site.Code,
                        Size = new Size(58, 24),
                        Text = LocalizationManager.T("aureum.vote_reset"),
                        UseMnemonic = false,
                        UseVisualStyleBackColor = true
                    };
                    btnReset.Click += (s, e) =>
                    {
                        AureumProgressStore.ResetVote(this.progress, capturedSite.Code);
                        RefreshVoteCountdowns(false);
                    };

                    Label lblLastVote = new Label
                    {
                        AutoSize = false,
                        Font = this.smallFont,
                        Location = new Point(cardWidth - 196, 37),
                        Size = new Size(80, 18),
                        Text = LocalizationManager.T("aureum.vote_last_time"),
                        TextAlign = ContentAlignment.MiddleRight,
                        UseMnemonic = false
                    };

                    DateTime? savedLocal = AureumProgressStore.GetLastVoteLocalTime(this.progress, site.Code);
                    TextBox txtLastVote = new TextBox
                    {
                        BorderStyle = BorderStyle.FixedSingle,
                        Font = this.smallFont,
                        Location = new Point(cardWidth - 112, 35),
                        MaxLength = 5,
                        Name = "txtLastVote_" + site.Code,
                        Size = new Size(46, 20),
                        Text = savedLocal.HasValue ? savedLocal.Value.ToString("HH:mm") : string.Empty,
                        TextAlign = HorizontalAlignment.Center,
                        Tag = ThemeManager.PRESERVE_COLORS_TAG
                    };
                    this.voterToolTip.SetToolTip(txtLastVote, LocalizationManager.T("aureum.vote_last_time_tip"));

                    Button btnApplyTime = new Button
                    {
                        Cursor = Cursors.Hand,
                        Font = this.smallFont,
                        Location = new Point(cardWidth - 62, 34),
                        Name = "btnApplyVoteTime_" + site.Code,
                        Size = new Size(54, 22),
                        Text = LocalizationManager.T("aureum.vote_apply_time"),
                        UseMnemonic = false,
                        UseVisualStyleBackColor = true
                    };
                    this.voterToolTip.SetToolTip(btnApplyTime, LocalizationManager.T("aureum.vote_last_time_tip"));

                    VoteSiteCardControls cardRef = new VoteSiteCardControls
                    {
                        Site = site,
                        CardPanel = card,
                        Dot = dot,
                        TitleLabel = lblTitle,
                        SubLabel = lblSub,
                        CountdownLabel = lblCountdown,
                        VoteButton = btnVote,
                        ResetButton = btnReset,
                        LastVoteLabel = lblLastVote,
                        LastVoteTimeBox = txtLastVote,
                        ApplyTimeButton = btnApplyTime
                    };

                    btnApplyTime.Click += (s, e) => ApplyManualLastVoteTime(cardRef);
                    txtLastVote.KeyDown += (s, e) =>
                    {
                        if (e.KeyCode == Keys.Enter)
                        {
                            e.SuppressKeyPress = true;
                            ApplyManualLastVoteTime(cardRef);
                        }
                    };

                    card.Controls.Add(dot);
                    card.Controls.Add(lblTitle);
                    card.Controls.Add(lblSub);
                    card.Controls.Add(lblCountdown);
                    card.Controls.Add(btnVote);
                    card.Controls.Add(btnReset);
                    card.Controls.Add(lblLastVote);
                    card.Controls.Add(txtLastVote);
                    card.Controls.Add(btnApplyTime);
                    this.panelTopsitesList.Controls.Add(card);

                    this.voteCardControls.Add(cardRef);

                    y += 70;
                }
            }
            finally
            {
                this.panelTopsitesList.ResumeLayout(true);
            }

            ApplyVoteCardsTheme();
            RefreshVoteCountdowns(false);
        }

        private void ApplyManualLastVoteTime(VoteSiteCardControls card)
        {
            if (card == null || card.Site == null || card.LastVoteTimeBox == null) return;

            DateTime resolvedUtc;
            if (!AureumProgressStore.TryParseLastVoteLocalTime(card.LastVoteTimeBox.Text, DateTime.Now, out resolvedUtc))
            {
                MessageBox.Show(
                    LocalizationManager.T("aureum.vote_invalid_time"),
                    LocalizationManager.T("title.warning"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                card.LastVoteTimeBox.Focus();
                card.LastVoteTimeBox.SelectAll();
                return;
            }

            AureumProgressStore.RecordVote(this.progress, card.Site.Code, resolvedUtc);
            card.LastVoteTimeBox.Text = resolvedUtc.ToLocalTime().ToString("HH:mm");
            RefreshVoteCountdowns(false);
        }

        private void OnVoteSiteClicked(AureumVoteSite site)
        {
            string url = !string.IsNullOrWhiteSpace(site.VoteUrl) ? site.VoteUrl : this.catalog.VotePageUrl;
            OpenExternalUrl(url);
            AureumProgressStore.RecordVote(this.progress, site.Code, DateTime.UtcNow);
            RefreshVoteCountdowns(false);
        }

        private void MarkAllSitesVoted()
        {
            DateTime now = DateTime.UtcNow;
            foreach (AureumVoteSite site in this.activeTopsites)
            {
                AureumProgressStore.RecordVote(this.progress, site.Code, now);
            }
            RefreshVoteCountdowns(false);
        }

        private void OnVoteReminderSettingChanged(object sender, EventArgs e)
        {
            if (this.isPopulatingUi) return;
            this.progress.VoteReminderEnabled = this.chkVoteReminder.Checked;
            this.progress.VoteReminderSound = this.chkVoteSound.Checked;
            AureumProgressStore.Save(this.progress);
        }

        private void RefreshVoteCountdowns(bool checkAlerts)
        {
            if (this.IsDisposed) return;

            DateTime now = DateTime.UtcNow;
            bool dark = ThemeManager.IsDarkMode;
            Color readyColor = dark ? Color.FromArgb(88, 224, 134) : Color.FromArgb(22, 138, 66);
            Color waitColor = dark ? Color.FromArgb(245, 190, 74) : Color.FromArgb(182, 108, 12);

            for (int i = 0; i < this.voteCardControls.Count; i++)
            {
                VoteSiteCardControls ctrl = this.voteCardControls[i];
                TimeSpan rem = AureumProgressStore.GetRemainingVoteCooldown(this.progress, ctrl.Site, now);
                DateTime? lastLocal = AureumProgressStore.GetLastVoteLocalTime(this.progress, ctrl.Site.Code);

                if (ctrl.LastVoteTimeBox != null && !ctrl.LastVoteTimeBox.Focused)
                {
                    string expectedText = lastLocal.HasValue ? lastLocal.Value.ToString("HH:mm") : string.Empty;
                    if (!string.Equals(ctrl.LastVoteTimeBox.Text, expectedText, StringComparison.Ordinal))
                    {
                        ctrl.LastVoteTimeBox.Text = expectedText;
                    }
                }

                if (rem <= TimeSpan.Zero)
                {
                    ctrl.Dot.CustomColor = readyColor;
                    ctrl.CountdownLabel.Text = LocalizationManager.T("aureum.vote_ready");
                    ctrl.CountdownLabel.ForeColor = readyColor;
                    ctrl.SubLabel.Text = LocalizationManager.T("aureum.vote_site_meta", ctrl.Site.Points, ctrl.Site.CooldownHours);
                }
                else
                {
                    ctrl.Dot.CustomColor = waitColor;
                    int totalHours = (int)rem.TotalHours;
                    ctrl.CountdownLabel.Text = string.Format("{0:00}h {1:00}m {2:00}s", totalHours, rem.Minutes, rem.Seconds);
                    ctrl.CountdownLabel.ForeColor = waitColor;
                    if (lastLocal.HasValue)
                    {
                        int cdHours = ctrl.Site.CooldownHours > 0 ? ctrl.Site.CooldownHours : 12;
                        DateTime nextLocal = lastLocal.Value.AddHours(cdHours);
                        ctrl.SubLabel.Text = LocalizationManager.T(
                            "aureum.vote_site_schedule",
                            lastLocal.Value.ToString("HH:mm"),
                            nextLocal.ToString("HH:mm"));
                    }
                }
            }

            if (checkAlerts && this.enableVoteAlertDispatch && this.progress.VoteReminderEnabled)
            {
                List<AureumVoteSite> newlyReady = AureumProgressStore.CheckNewlyReadyVoteSites(this.progress, this.activeTopsites, now);
                if (newlyReady.Count > 0)
                {
                    if (this.progress.VoteReminderSound)
                    {
                        try { SystemSounds.Exclamation.Play(); } catch { }
                    }

                    string names = string.Join(", ", newlyReady.Select(s => s.Name));
                    string alertMsg = LocalizationManager.T("aureum.vote_alert_body", names);
                    Action<string> notify = this.VoteNotificationRequested;
                    if (notify != null)
                    {
                        notify(alertMsg);
                    }
                }
            }
        }

        private void RefreshRemoteTopsitesAsync()
        {
            if (this.isRefreshingRemoteTopsites) return;
            this.isRefreshingRemoteTopsites = true;
            this.btnRefreshTopsites.Enabled = false;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<AureumVoteSite> fetched = AureumCatalog.TryFetchRemoteTopsites(this.catalog.TopsitesApiUrl, this.catalog.VotePageUrl);
                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    this.isRefreshingRemoteTopsites = false;
                    return;
                }

                this.BeginInvoke((MethodInvoker)delegate
                {
                    this.isRefreshingRemoteTopsites = false;
                    if (this.IsDisposed) return;

                    this.btnRefreshTopsites.Enabled = true;
                    if (fetched != null && fetched.Count > 0)
                    {
                        this.activeTopsites = fetched;
                        RebuildVoteCards();
                    }
                });
            });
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

                RefreshVoteCountdowns(false);
            };

            if (this.InvokeRequired)
            {
                this.BeginInvoke(reload);
            }
            else
            {
                reload();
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

        private void ApplyVoteCardsTheme()
        {
            bool dark = ThemeManager.IsDarkMode;
            Color cardBg = dark ? Color.FromArgb(30, 21, 7) : Color.FromArgb(255, 252, 243);
            Color titleColor = dark ? Color.FromArgb(250, 240, 212) : Color.FromArgb(46, 33, 12);
            Color subColor = dark ? Color.FromArgb(182, 165, 128) : Color.FromArgb(115, 96, 68);
            Color btnBg = dark ? Color.FromArgb(52, 38, 14) : Color.FromArgb(248, 240, 218);
            Color btnBorder = dark ? Color.FromArgb(112, 84, 28) : Color.FromArgb(196, 172, 124);
            Color inputBg = dark ? Color.FromArgb(20, 14, 4) : Color.White;

            foreach (VoteSiteCardControls ctrl in this.voteCardControls)
            {
                ctrl.CardPanel.BackColor = cardBg;
                ctrl.TitleLabel.ForeColor = titleColor;
                ctrl.SubLabel.ForeColor = subColor;

                ctrl.VoteButton.FlatStyle = FlatStyle.Flat;
                ctrl.VoteButton.BackColor = btnBg;
                ctrl.VoteButton.ForeColor = titleColor;
                ctrl.VoteButton.FlatAppearance.BorderColor = btnBorder;

                ctrl.ResetButton.FlatStyle = FlatStyle.Flat;
                ctrl.ResetButton.BackColor = btnBg;
                ctrl.ResetButton.ForeColor = subColor;
                ctrl.ResetButton.FlatAppearance.BorderColor = btnBorder;

                if (ctrl.LastVoteLabel != null)
                {
                    ctrl.LastVoteLabel.ForeColor = subColor;
                }
                if (ctrl.LastVoteTimeBox != null)
                {
                    ctrl.LastVoteTimeBox.BackColor = inputBg;
                    ctrl.LastVoteTimeBox.ForeColor = titleColor;
                }
                if (ctrl.ApplyTimeButton != null)
                {
                    ctrl.ApplyTimeButton.FlatStyle = FlatStyle.Flat;
                    ctrl.ApplyTimeButton.BackColor = btnBg;
                    ctrl.ApplyTimeButton.ForeColor = titleColor;
                    ctrl.ApplyTimeButton.FlatAppearance.BorderColor = btnBorder;
                }
            }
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

                this.dgvAccounts.BackgroundColor = bg;
                this.dgvAccounts.GridColor = gridColor;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.BackColor = headerBg;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.ForeColor = headerFore;
                this.dgvAccounts.ColumnHeadersDefaultCellStyle.Font = this.smallBoldFont;
                this.dgvAccounts.DefaultCellStyle.BackColor = bg;
                this.dgvAccounts.DefaultCellStyle.ForeColor = textFore;
                this.dgvAccounts.DefaultCellStyle.Font = this.smallFont;
                this.dgvAccounts.DefaultCellStyle.SelectionBackColor = selBg;
                this.dgvAccounts.DefaultCellStyle.SelectionForeColor = textFore;
            }

            if (this.txtConsole != null)
            {
                this.txtConsole.BackColor = dark ? Color.FromArgb(16, 11, 3) : Color.FromArgb(250, 244, 226);
                this.txtConsole.ForeColor = dark ? Color.FromArgb(228, 216, 185) : Color.FromArgb(42, 30, 14);
            }

            ApplyVoteCardsTheme();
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                AureumProgressStore.ProgressChanged -= OnExternalProgressChanged;
                AureumVoterService.Instance.StateChanged -= OnVoterStateChanged;
                AureumVoterService.Instance.LogPublished -= OnVoterLogPublished;
                if (this.voteTickTimer != null)
                {
                    this.voteTickTimer.Stop();
                    this.voteTickTimer.Dispose();
                    this.voteTickTimer = null;
                }
                if (this.voterToolTip != null) this.voterToolTip.Dispose();
                if (this.monoFont != null) this.monoFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using _4RTools.Model.AureumVoter;
using _4RTools.Utils;

namespace _4RTools.Forms
{
    public sealed class AureumVoterForm : Form, IObserver
    {
        private readonly Subject subject;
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

        private bool isPopulatingUi;

        public AureumVoterForm(Subject subject)
        {
            this.subject = subject;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(616, 289);
            this.DoubleBuffered = true;

            this.regularFont = FontManager.Get(8.5F, FontStyle.Regular);
            this.boldFont = FontManager.Get(8.5F, FontStyle.Bold);
            this.smallFont = FontManager.Get(7.8F, FontStyle.Regular);
            this.smallBoldFont = FontManager.Get(7.8F, FontStyle.Bold);
            this.monoFont = new Font("Consolas", 7.8F, FontStyle.Regular);

            this.voterToolTip = FormUtils.CreateHelpToolTip();

            BuildUi();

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
            // Top bar: 6, 4, 604 x 58
            this.cardTop = new ModernCardPanel
            {
                Location = new Point(6, 4),
                Name = "cardVoterTop",
                Size = new Size(604, 58),
                CornerRadius = 8
            };

            this.runDot = new StatusDot
            {
                Location = new Point(12, 13),
                Name = "voterRunDot"
            };

            this.lblSummaryStats = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(26, 8),
                Name = "lblVoterSummaryStats",
                Size = new Size(274, 42),
                Text = ""
            };

            this.btnOpenWebUi = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(304, 13),
                Name = "btnVoterOpenWeb",
                Size = new Size(124, 32),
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
                Location = new Point(434, 13),
                Name = "btnVoterRunNow",
                Size = new Size(92, 32),
                Text = "Rodar Agora",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnRunNow.Click += OnRunNowClicked;

            this.btnQuickAdd = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(532, 13),
                Name = "btnVoterQuickAdd",
                Size = new Size(62, 32),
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

            // Middle Left: Accounts Grid (6, 66, 398 x 128)
            this.dgvAccounts = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeight = 24,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                Location = new Point(6, 66),
                MultiSelect = false,
                Name = "dgvVoterAccounts",
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(398, 128)
            };
            this.dgvAccounts.RowTemplate.Height = 21;
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colAccount", HeaderText = "Conta", Width = 126 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRoulette", HeaderText = "Roleta", Width = 72 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colVotes", HeaderText = "Votos", Width = 120 });
            this.dgvAccounts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colState", HeaderText = "Estado", Width = 62 });
            this.dgvAccounts.CellDoubleClick += OnAccountDoubleClick;

            // Middle Right: 12h Scheduler Card (410, 66, 200 x 128)
            this.cardSchedule = new ModernCardPanel
            {
                Location = new Point(410, 66),
                Name = "cardVoterSchedule",
                Size = new Size(200, 128),
                CornerRadius = 8
            };

            this.lblSchedTitle = new Label
            {
                AutoSize = true,
                Font = this.smallBoldFont,
                Location = new Point(10, 8),
                Name = "lblVoterSchedTitle",
                Text = "Agenda 12h"
            };

            this.lblSchedBadge = new Label
            {
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(116, 8),
                Name = "lblVoterSchedBadge",
                Size = new Size(74, 16),
                Text = "Inativo",
                TextAlign = ContentAlignment.MiddleRight
            };

            this.txtSchedTime = new TextBox
            {
                Font = this.regularFont,
                Location = new Point(10, 30),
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
                Location = new Point(72, 33),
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
                Location = new Point(10, 60),
                Name = "chkVoterHeadless",
                Text = "Modo oculto (Headless)",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };

            this.btnSaveSchedule = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(10, 90),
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
                Location = new Point(108, 90),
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

            // Bottom Console Card (6, 198, 604 x 86)
            this.cardConsole = new ModernCardPanel
            {
                Location = new Point(6, 198),
                Name = "cardVoterConsole",
                Size = new Size(604, 86),
                CornerRadius = 8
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
                Size = new Size(588, 74),
                WordWrap = false
            };

            this.cardConsole.Controls.Add(this.txtConsole);

            this.Controls.Add(this.cardTop);
            this.Controls.Add(this.dgvAccounts);
            this.Controls.Add(this.cardSchedule);
            this.Controls.Add(this.cardConsole);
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
            this.btnOpenWebUi.Text = LocalizationManager.T("aureum_voter.open_web");
            this.btnRunNow.Text = LocalizationManager.T("aureum_voter.run_now");
            this.btnQuickAdd.Text = LocalizationManager.T("aureum_voter.quick_add");
            this.lblSchedTitle.Text = LocalizationManager.T("aureum_voter.sched_title");
            this.chkHeadlessRun.Text = LocalizationManager.T("aureum_voter.headless");
            this.btnSaveSchedule.Text = LocalizationManager.T("aureum_voter.sched_enable");
            this.btnDeleteSchedule.Text = LocalizationManager.T("aureum_voter.sched_disable");

            this.dgvAccounts.Columns["colAccount"].HeaderText = LocalizationManager.T("aureum_voter.col_account");
            this.dgvAccounts.Columns["colRoulette"].HeaderText = LocalizationManager.T("aureum_voter.col_roulette");
            this.dgvAccounts.Columns["colVotes"].HeaderText = LocalizationManager.T("aureum_voter.col_votes");
            this.dgvAccounts.Columns["colState"].HeaderText = LocalizationManager.T("aureum_voter.col_state");

            this.voterToolTip.SetToolTip(this.btnOpenWebUi, LocalizationManager.T("tooltip.aureum_voter_web"));
            this.voterToolTip.SetToolTip(this.btnRunNow, LocalizationManager.T("tooltip.aureum_voter_run"));
            this.voterToolTip.SetToolTip(this.dgvAccounts, LocalizationManager.T("tooltip.aureum_voter_grid"));
            this.voterToolTip.SetToolTip(this.btnSaveSchedule, LocalizationManager.T("tooltip.aureum_voter_sched"));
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
                AureumVoterService.Instance.StateChanged -= OnVoterStateChanged;
                AureumVoterService.Instance.LogPublished -= OnVoterLogPublished;
                if (this.voterToolTip != null) this.voterToolTip.Dispose();
                if (this.monoFont != null) this.monoFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

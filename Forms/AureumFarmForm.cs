using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using _4RTools.Model;
using _4RTools.Model.AureumFarm;
using _4RTools.Utils;

namespace _4RTools.Forms
{
    public sealed class AureumFarmForm : Form, IObserver
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        private readonly Subject subject;
        private readonly SessionContext session;
        private readonly ToolTip farmToolTip;
        private readonly FarmSessionTracker tracker;
        private FarmCaptureConfig captureConfig;
        private List<FarmSessionRecord> savedSessions = new List<FarmSessionRecord>();

        private readonly Font regularFont;
        private readonly Font boldFont;
        private readonly Font smallFont;
        private readonly Font smallBoldFont;
        private readonly Font bigRateFont;

        // Top tabs & header buttons
        private SegmentedTabButton btnSubMonitor;
        private SegmentedTabButton btnSubHistory;
        private Button btnToggleHud;
        private Button btnSaveSession;

        private Panel panelMonitor;
        private Panel panelHistory;

        // Monitor Stats Card
        private ModernCardPanel cardStats;
        private Label lblZphBig;
        private Label lblZphShort;
        private Label lblStateBadge;
        private Label lblTimerBig;
        private Label lblSubStats;

        // Monitor Toolbar
        private Button btnSelectRegion;
        private Button btnStartStop;
        private Button btnPauseResume;
        private Button btnResetFarm;
        private Button btnAddLoot;
        private Button btnManualZeny;
        private Button btnPreset1080p;

        // Capture Config Card
        private ModernCardPanel cardCaptureConfig;
        private RadioButton rbModeMemory;
        private RadioButton rbModeOcr;

        private Panel pnlMemoryConfig;
        private Label lblMemAddr;
        private TextBox txtMemAddr;
        private Button btnApplyMemAddr;
        private Button btnCopyMemAddr;
        private Label lblMemNote;

        private Panel pnlOcrConfig;
        private CheckBox chkRelativeClient;
        private Label lblCoordX;
        private NumericUpDown numX;
        private Label lblCoordY;
        private NumericUpDown numY;
        private Label lblCoordW;
        private NumericUpDown numW;
        private Label lblCoordH;
        private NumericUpDown numH;
        private Label lblThreshold;
        private NumericUpDown numThreshold;
        private CheckBox chkAutoThreshold;
        private CheckBox chkInvertOcr;

        private Label lblInterval;
        private NumericUpDown numIntervalSec;
        private CheckBox chkPauseInTown;
        private Label lblOcrStatus;

        // Preview / Telemetry Card
        private ModernCardPanel cardPreview;
        private Label lblPreviewHeader;
        private Label lblLastRead;
        private Panel pnlMemoryTelemetry;
        private Label lblMemClientState;
        private Label lblMemAddressDetail;
        private Label lblMemLiveValue;
        private PictureBox pbPreview;
        private Button btnTestCapture;
        private Label lblClientAttachInfo;

        // History Panel
        private Label lblHistorySummary;
        private Button btnExportCsv;
        private Button btnDeleteSession;
        private Button btnClearHistory;
        private DataGridView dgvHistory;

        private FarmMiniHudForm miniHud;
        private System.Windows.Forms.Timer uiTickTimer;
        private System.Windows.Forms.Timer captureTimer;

        private string activeSubTab = "monitor"; // "monitor" | "history"
        private string activeSourceMode = "memory"; // "memory" | "ocr"
        private string liveMapCode = string.Empty;
        private string liveCharacterName = string.Empty;
        private bool liveInTown;
        private int isOcrBusy;
        private bool isPopulatingUi;

        public string ActiveSubTab { get { return this.activeSubTab; } }
        public string ActiveSourceMode { get { return this.activeSourceMode; } }
        public FarmSessionTracker Tracker { get { return this.tracker; } }
        public FarmCaptureConfig CaptureConfig { get { return this.captureConfig; } }

        public AureumFarmForm(Subject subject, SessionContext session = null)
        {
            this.subject = subject;
            this.session = session;
            this.tracker = new FarmSessionTracker();
            this.captureConfig = FarmStore.LoadConfig();
            this.savedSessions = FarmStore.LoadSessions();

            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(616, 289);
            this.DoubleBuffered = true;

            this.regularFont = FontManager.Get(8.5F, FontStyle.Regular);
            this.boldFont = FontManager.Get(8.5F, FontStyle.Bold);
            this.smallFont = FontManager.Get(8F, FontStyle.Regular);
            this.smallBoldFont = FontManager.Get(8F, FontStyle.Bold);
            this.bigRateFont = FontManager.Get(12.5F, FontStyle.Bold);

            this.farmToolTip = FormUtils.CreateHelpToolTip();

            BuildUi();
            LoadConfigToControls();

            this.uiTickTimer = new System.Windows.Forms.Timer { Interval = 500 };
            this.uiTickTimer.Tick += delegate { RefreshStatsDisplay(); };
            this.uiTickTimer.Start();

            this.captureTimer = new System.Windows.Forms.Timer
            {
                Interval = Math.Max(1, this.captureConfig.PollIntervalSeconds) * 1000
            };
            this.captureTimer.Tick += delegate
            {
                if (this.tracker.IsRunning && !this.tracker.IsEffectivelyPaused)
                {
                    RunSingleReadAsync();
                }
            };
            this.captureTimer.Start();

            if (this.subject != null)
            {
                this.subject.Attach(this);
            }

            SetSourceMode(this.captureConfig.SourceMode, false);
            ApplyLocalizedTexts();
            SelectSubTab("monitor");
            RefreshHistoryGrid();
            RefreshStatsDisplay();
            ApplyCustomThemeStyling();
        }

        private void BuildUi()
        {
            this.btnSubMonitor = new SegmentedTabButton("Monitor Ao Vivo")
            {
                Location = new Point(6, 4),
                Name = "btnFarmSubMonitor",
                Size = new Size(148, 25),
                IsActive = true
            };
            this.btnSubMonitor.Click += (s, e) => SelectSubTab("monitor");

            this.btnSubHistory = new SegmentedTabButton("Histórico (0)")
            {
                Location = new Point(160, 4),
                Name = "btnFarmSubHistory",
                Size = new Size(148, 25),
                IsActive = false
            };
            this.btnSubHistory.Click += (s, e) => SelectSubTab("history");

            this.btnToggleHud = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(406, 4),
                Name = "btnFarmToggleHud",
                Size = new Size(92, 25),
                Text = "Mini-HUD",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnToggleHud.Click += (s, e) => ToggleMiniHud();

            this.btnSaveSession = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(504, 4),
                Name = "btnFarmSaveSession",
                Size = new Size(106, 25),
                Text = "Salvar Sessão",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnSaveSession.Click += OnSaveSessionClicked;

            this.Controls.Add(this.btnSubMonitor);
            this.Controls.Add(this.btnSubHistory);
            this.Controls.Add(this.btnToggleHud);
            this.Controls.Add(this.btnSaveSession);

            BuildMonitorPanel();
            BuildHistoryPanel();
        }

        private void BuildMonitorPanel()
        {
            this.panelMonitor = new Panel
            {
                Location = new Point(0, 32),
                Name = "panelFarmMonitor",
                Size = new Size(616, 257),
                Visible = true
            };

            // 1. Live Stats Card (6, 2, 604 x 58)
            this.cardStats = new ModernCardPanel
            {
                Location = new Point(6, 2),
                Name = "cardFarmStats",
                Size = new Size(604, 58),
                CornerRadius = 8
            };

            this.lblZphBig = new Label
            {
                AutoSize = false,
                Font = this.bigRateFont,
                Location = new Point(10, 6),
                Name = "lblFarmZphBig",
                Size = new Size(210, 24),
                Text = "0 z/h",
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false
            };

            this.lblZphShort = new Label
            {
                AutoSize = false,
                Font = this.boldFont,
                Location = new Point(222, 10),
                Name = "lblFarmZphShort",
                Size = new Size(106, 18),
                Text = "(0/h)",
                Tag = ThemeManager.TAG_MUTED_TEXT,
                UseMnemonic = false
            };

            this.lblStateBadge = new Label
            {
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(352, 9),
                Name = "lblFarmStateBadge",
                Size = new Size(124, 18),
                Text = "PARADO",
                TextAlign = ContentAlignment.MiddleRight,
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false
            };

            this.lblTimerBig = new Label
            {
                AutoSize = false,
                Font = this.bigRateFont,
                Location = new Point(482, 6),
                Name = "lblFarmTimerBig",
                Size = new Size(112, 24),
                Text = "00:00:00",
                TextAlign = ContentAlignment.MiddleRight,
                UseMnemonic = false
            };

            this.lblSubStats = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(10, 34),
                Name = "lblFarmSubStats",
                Size = new Size(584, 18),
                Text = "",
                UseMnemonic = false
            };

            this.cardStats.Controls.Add(this.lblZphBig);
            this.cardStats.Controls.Add(this.lblZphShort);
            this.cardStats.Controls.Add(this.lblStateBadge);
            this.cardStats.Controls.Add(this.lblTimerBig);
            this.cardStats.Controls.Add(this.lblSubStats);

            // 2. Action Toolbar (6..610, y = 64, height = 26)
            this.btnSelectRegion = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(6, 64),
                Name = "btnFarmSelectRegion",
                Size = new Size(116, 26),
                Text = "Detectar Zeny",
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                UseMnemonic = false,
                UseVisualStyleBackColor = false
            };
            this.btnSelectRegion.Click += OnPrimaryActionClicked;

            this.btnStartStop = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(126, 64),
                Name = "btnFarmStartStop",
                Size = new Size(76, 26),
                Text = "Iniciar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnStartStop.Click += OnStartStopClicked;

            this.btnPauseResume = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(206, 64),
                Name = "btnFarmPauseResume",
                Size = new Size(74, 26),
                Text = "Pausar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnPauseResume.Click += OnPauseResumeClicked;

            this.btnResetFarm = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(284, 64),
                Name = "btnFarmReset",
                Size = new Size(66, 26),
                Text = "Resetar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnResetFarm.Click += OnResetClicked;

            this.btnAddLoot = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(354, 64),
                Name = "btnFarmAddLoot",
                Size = new Size(78, 26),
                Text = "+ Loot (z)",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnAddLoot.Click += OnAddLootClicked;

            this.btnManualZeny = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(436, 64),
                Name = "btnFarmManualZeny",
                Size = new Size(88, 26),
                Text = "Zeny Manual",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnManualZeny.Click += OnManualZenyClicked;

            this.btnPreset1080p = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(528, 64),
                Name = "btnFarmPreset1080p",
                Size = new Size(82, 26),
                Text = "Padrão 1080p",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnPreset1080p.Click += OnPreset1080pClicked;

            // 3. Bottom Left: Source & Config Card (6, 94, 316 x 159)
            this.cardCaptureConfig = new ModernCardPanel
            {
                Location = new Point(6, 94),
                Name = "cardFarmCaptureConfig",
                Size = new Size(316, 159),
                CornerRadius = 8
            };

            this.rbModeMemory = new RadioButton
            {
                AutoSize = true,
                Checked = true,
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(10, 6),
                Name = "rbFarmModeMemory",
                Text = "Memória (Auto)",
                UseMnemonic = false
            };
            this.rbModeMemory.CheckedChanged += delegate
            {
                if (!this.isPopulatingUi && this.rbModeMemory.Checked)
                {
                    SetSourceMode("memory", true);
                }
            };

            this.rbModeOcr = new RadioButton
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(146, 6),
                Name = "rbFarmModeOcr",
                Text = "OCR (Tela)",
                UseMnemonic = false
            };
            this.rbModeOcr.CheckedChanged += delegate
            {
                if (!this.isPopulatingUi && this.rbModeOcr.Checked)
                {
                    SetSourceMode("ocr", true);
                }
            };

            // Memory Sub-Panel
            this.pnlMemoryConfig = new Panel
            {
                Location = new Point(0, 26),
                Name = "pnlFarmMemoryConfig",
                Size = new Size(316, 62),
                Visible = true
            };

            this.lblMemAddr = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(10, 7), Text = "Endereço:", UseMnemonic = false };
            this.txtMemAddr = new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Font = this.smallBoldFont,
                Location = new Point(72, 4),
                MaxLength = 12,
                Name = "txtFarmMemAddr",
                Size = new Size(92, 21)
            };
            this.txtMemAddr.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ApplyManualHexAddress();
                }
            };

            this.btnApplyMemAddr = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(168, 3),
                Name = "btnFarmApplyAddr",
                Size = new Size(68, 22),
                Text = "Aplicar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnApplyMemAddr.Click += (s, e) => ApplyManualHexAddress();

            this.btnCopyMemAddr = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(240, 3),
                Name = "btnFarmCopyAddr",
                Size = new Size(66, 22),
                Text = "Copiar",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnCopyMemAddr.Click += OnCopyHexAddressClicked;

            this.lblMemNote = new Label
            {
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(10, 30),
                Name = "lblFarmMemNote",
                Size = new Size(296, 30),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = "",
                UseMnemonic = false
            };

            this.pnlMemoryConfig.Controls.Add(this.lblMemAddr);
            this.pnlMemoryConfig.Controls.Add(this.txtMemAddr);
            this.pnlMemoryConfig.Controls.Add(this.btnApplyMemAddr);
            this.pnlMemoryConfig.Controls.Add(this.btnCopyMemAddr);
            this.pnlMemoryConfig.Controls.Add(this.lblMemNote);

            // OCR Sub-Panel
            this.pnlOcrConfig = new Panel
            {
                Location = new Point(0, 26),
                Name = "pnlFarmOcrConfig",
                Size = new Size(316, 62),
                Visible = false
            };

            this.chkRelativeClient = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(10, 0),
                Name = "chkFarmRelativeClient",
                Text = "Relativo à janela do RO",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkRelativeClient.CheckedChanged += OnCaptureControlChanged;

            this.lblCoordX = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(10, 22), Text = "X:" };
            this.numX = CreateNumeric(26, 19, 52, 0, 4000);
            this.lblCoordY = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(84, 22), Text = "Y:" };
            this.numY = CreateNumeric(100, 19, 52, 0, 4000);
            this.lblCoordW = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(158, 22), Text = "L:" };
            this.numW = CreateNumeric(174, 19, 48, 8, 800);
            this.lblCoordH = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(228, 22), Text = "A:" };
            this.numH = CreateNumeric(244, 19, 48, 6, 200);

            this.lblThreshold = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(10, 44), Text = "Contraste:" };
            this.numThreshold = CreateNumeric(70, 41, 48, 10, 245);
            this.chkAutoThreshold = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(126, 42),
                Name = "chkFarmAutoThreshold",
                Text = "Auto",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkAutoThreshold.CheckedChanged += OnCaptureControlChanged;

            this.chkInvertOcr = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(194, 42),
                Name = "chkFarmInvertOcr",
                Text = "Texto claro",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkInvertOcr.CheckedChanged += OnCaptureControlChanged;

            this.pnlOcrConfig.Controls.Add(this.chkRelativeClient);
            this.pnlOcrConfig.Controls.Add(this.lblCoordX);
            this.pnlOcrConfig.Controls.Add(this.numX);
            this.pnlOcrConfig.Controls.Add(this.lblCoordY);
            this.pnlOcrConfig.Controls.Add(this.numY);
            this.pnlOcrConfig.Controls.Add(this.lblCoordW);
            this.pnlOcrConfig.Controls.Add(this.numW);
            this.pnlOcrConfig.Controls.Add(this.lblCoordH);
            this.pnlOcrConfig.Controls.Add(this.numH);
            this.pnlOcrConfig.Controls.Add(this.lblThreshold);
            this.pnlOcrConfig.Controls.Add(this.numThreshold);
            this.pnlOcrConfig.Controls.Add(this.chkAutoThreshold);
            this.pnlOcrConfig.Controls.Add(this.chkInvertOcr);

            this.lblInterval = new Label { AutoSize = true, Font = this.smallFont, Location = new Point(10, 93), Text = "Intervalo (s):", UseMnemonic = false };
            this.numIntervalSec = CreateNumeric(84, 90, 44, 1, 30);

            this.chkPauseInTown = new CheckBox
            {
                AutoSize = true,
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(136, 92),
                Name = "chkFarmPauseInTown",
                Text = "Pausar na cidade",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.chkPauseInTown.CheckedChanged += OnCaptureControlChanged;

            this.lblOcrStatus = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(10, 116),
                Name = "lblFarmOcrStatus",
                Size = new Size(296, 36),
                Tag = ThemeManager.TAG_MUTED_TEXT,
                Text = "Pronto.",
                UseMnemonic = false
            };

            this.cardCaptureConfig.Controls.Add(this.rbModeMemory);
            this.cardCaptureConfig.Controls.Add(this.rbModeOcr);
            this.cardCaptureConfig.Controls.Add(this.pnlMemoryConfig);
            this.cardCaptureConfig.Controls.Add(this.pnlOcrConfig);
            this.cardCaptureConfig.Controls.Add(this.lblInterval);
            this.cardCaptureConfig.Controls.Add(this.numIntervalSec);
            this.cardCaptureConfig.Controls.Add(this.chkPauseInTown);
            this.cardCaptureConfig.Controls.Add(this.lblOcrStatus);

            // 4. Bottom Right: Telemetry / Preview Card (328, 94, 282 x 159)
            this.cardPreview = new ModernCardPanel
            {
                Location = new Point(328, 94),
                Name = "cardFarmPreview",
                Size = new Size(282, 159),
                CornerRadius = 8
            };

            this.lblPreviewHeader = new Label
            {
                AutoSize = true,
                Font = this.smallBoldFont,
                Location = new Point(10, 8),
                Name = "lblFarmPreviewHeader",
                Text = "Leitura Direta (Memória)",
                UseMnemonic = false
            };

            this.lblLastRead = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(144, 8),
                Name = "lblFarmLastRead",
                Size = new Size(128, 16),
                Text = "-",
                TextAlign = ContentAlignment.MiddleRight,
                Tag = ThemeManager.TAG_MUTED_TEXT,
                UseMnemonic = false
            };

            this.pnlMemoryTelemetry = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(10, 28),
                Name = "pnlFarmMemoryTelemetry",
                Size = new Size(262, 92),
                Tag = ThemeManager.PRESERVE_COLORS_TAG
            };

            this.lblMemClientState = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(8, 8),
                Name = "lblFarmMemClientState",
                Size = new Size(244, 18),
                Text = "",
                UseMnemonic = false
            };

            this.lblMemAddressDetail = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(8, 28),
                Name = "lblFarmMemAddrDetail",
                Size = new Size(244, 18),
                Text = "",
                UseMnemonic = false
            };

            this.lblMemLiveValue = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.bigRateFont,
                Location = new Point(8, 52),
                Name = "lblFarmMemLiveValue",
                Size = new Size(244, 28),
                Text = "- z",
                UseMnemonic = false
            };

            this.pnlMemoryTelemetry.Controls.Add(this.lblMemClientState);
            this.pnlMemoryTelemetry.Controls.Add(this.lblMemAddressDetail);
            this.pnlMemoryTelemetry.Controls.Add(this.lblMemLiveValue);

            this.pbPreview = new PictureBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(10, 28),
                Name = "pbFarmPreview",
                Size = new Size(262, 92),
                SizeMode = PictureBoxSizeMode.Zoom,
                Tag = ThemeManager.PRESERVE_COLORS_TAG,
                Visible = false
            };

            this.btnTestCapture = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallBoldFont,
                Location = new Point(10, 126),
                Name = "btnFarmTestCapture",
                Size = new Size(92, 24),
                Text = "Ler Agora",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnTestCapture.Click += (s, e) => RunSingleReadAsync();

            this.lblClientAttachInfo = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallFont,
                Location = new Point(108, 129),
                Name = "lblFarmClientInfo",
                Size = new Size(164, 18),
                Text = "",
                TextAlign = ContentAlignment.MiddleRight,
                Tag = ThemeManager.TAG_MUTED_TEXT,
                UseMnemonic = false
            };

            this.cardPreview.Controls.Add(this.lblPreviewHeader);
            this.cardPreview.Controls.Add(this.lblLastRead);
            this.cardPreview.Controls.Add(this.pnlMemoryTelemetry);
            this.cardPreview.Controls.Add(this.pbPreview);
            this.cardPreview.Controls.Add(this.btnTestCapture);
            this.cardPreview.Controls.Add(this.lblClientAttachInfo);

            this.panelMonitor.Controls.Add(this.cardStats);
            this.panelMonitor.Controls.Add(this.btnSelectRegion);
            this.panelMonitor.Controls.Add(this.btnStartStop);
            this.panelMonitor.Controls.Add(this.btnPauseResume);
            this.panelMonitor.Controls.Add(this.btnResetFarm);
            this.panelMonitor.Controls.Add(this.btnAddLoot);
            this.panelMonitor.Controls.Add(this.btnManualZeny);
            this.panelMonitor.Controls.Add(this.btnPreset1080p);
            this.panelMonitor.Controls.Add(this.cardCaptureConfig);
            this.panelMonitor.Controls.Add(this.cardPreview);
            this.Controls.Add(this.panelMonitor);
        }

        private void BuildHistoryPanel()
        {
            this.panelHistory = new Panel
            {
                Location = new Point(0, 32),
                Name = "panelFarmHistory",
                Size = new Size(616, 257),
                Visible = false
            };

            this.lblHistorySummary = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                Font = this.smallBoldFont,
                Location = new Point(8, 6),
                Name = "lblFarmHistorySummary",
                Size = new Size(320, 18),
                Text = "Sessões salvas: 0",
                UseMnemonic = false
            };

            this.btnExportCsv = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(334, 2),
                Name = "btnFarmExportCsv",
                Size = new Size(92, 24),
                Text = "Exportar CSV",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnExportCsv.Click += OnExportCsvClicked;

            this.btnDeleteSession = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(432, 2),
                Name = "btnFarmDeleteSession",
                Size = new Size(88, 24),
                Text = "Excluir",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnDeleteSession.Click += OnDeleteSessionClicked;

            this.btnClearHistory = new Button
            {
                Cursor = Cursors.Hand,
                Font = this.smallFont,
                Location = new Point(526, 2),
                Name = "btnFarmClearHistory",
                Size = new Size(84, 24),
                Text = "Limpar Tudo",
                UseMnemonic = false,
                UseVisualStyleBackColor = true
            };
            this.btnClearHistory.Click += OnClearHistoryClicked;

            this.dgvHistory = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeight = 23,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                Location = new Point(6, 30),
                MultiSelect = false,
                Name = "dgvFarmHistory",
                ReadOnly = true,
                RowHeadersVisible = false,
                ScrollBars = ScrollBars.Vertical,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(604, 222)
            };
            this.dgvHistory.RowTemplate.Height = 21;
            this.dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDate", HeaderText = "Data", FillWeight = 22F });
            this.dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPlace", HeaderText = "Mapa / Char", FillWeight = 24F });
            this.dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDuration", HeaderText = "Tempo", FillWeight = 14F });
            this.dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colProfit", HeaderText = "Lucro Total", FillWeight = 22F });
            this.dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRate", HeaderText = "Zeny / Hora", FillWeight = 18F });

            this.panelHistory.Controls.Add(this.lblHistorySummary);
            this.panelHistory.Controls.Add(this.btnExportCsv);
            this.panelHistory.Controls.Add(this.btnDeleteSession);
            this.panelHistory.Controls.Add(this.btnClearHistory);
            this.panelHistory.Controls.Add(this.dgvHistory);
            this.Controls.Add(this.panelHistory);
        }

        private NumericUpDown CreateNumeric(int x, int y, int width, int min, int max)
        {
            NumericUpDown nud = new NumericUpDown
            {
                Font = this.smallFont,
                Location = new Point(x, y),
                Minimum = min,
                Maximum = max,
                Size = new Size(width, 20)
            };
            nud.ValueChanged += OnCaptureControlChanged;
            return nud;
        }

        private void LoadConfigToControls()
        {
            this.isPopulatingUi = true;
            try
            {
                bool isOcr = string.Equals(this.captureConfig.SourceMode, "ocr", StringComparison.OrdinalIgnoreCase);
                this.activeSourceMode = isOcr ? "ocr" : "memory";
                this.rbModeMemory.Checked = !isOcr;
                this.rbModeOcr.Checked = isOcr;
                this.txtMemAddr.Text = this.captureConfig.ZenyAddressHex ?? string.Empty;

                this.chkRelativeClient.Checked = this.captureConfig.RelativeToClientWindow;
                SetNudValue(this.numX, this.captureConfig.CropX);
                SetNudValue(this.numY, this.captureConfig.CropY);
                SetNudValue(this.numW, this.captureConfig.CropW);
                SetNudValue(this.numH, this.captureConfig.CropH);
                SetNudValue(this.numThreshold, this.captureConfig.Threshold);
                this.chkAutoThreshold.Checked = this.captureConfig.AutoThreshold;
                this.chkInvertOcr.Checked = this.captureConfig.InvertColors;
                SetNudValue(this.numIntervalSec, Math.Max(1, this.captureConfig.PollIntervalSeconds));
                this.chkPauseInTown.Checked = this.captureConfig.PauseInTown;
                UpdateThresholdControlsEnabled();
            }
            finally
            {
                this.isPopulatingUi = false;
            }
        }

        private static void SetNudValue(NumericUpDown nud, int val)
        {
            if (nud == null) return;
            decimal clamped = Math.Max(nud.Minimum, Math.Min(nud.Maximum, val));
            nud.Value = clamped;
        }

        public void SetSourceMode(string mode, bool persist = true)
        {
            bool isOcr = string.Equals(mode, "ocr", StringComparison.OrdinalIgnoreCase);
            this.activeSourceMode = isOcr ? "ocr" : "memory";
            this.captureConfig.SourceMode = this.activeSourceMode;

            this.isPopulatingUi = true;
            try
            {
                this.rbModeMemory.Checked = !isOcr;
                this.rbModeOcr.Checked = isOcr;
            }
            finally
            {
                this.isPopulatingUi = false;
            }

            this.pnlMemoryConfig.Visible = !isOcr;
            this.pnlOcrConfig.Visible = isOcr;
            this.pnlMemoryTelemetry.Visible = !isOcr;
            this.pbPreview.Visible = isOcr;
            this.btnPreset1080p.Enabled = isOcr;

            UpdateModeDependentTexts();

            if (persist)
            {
                FarmStore.SaveConfig(this.captureConfig);
            }

            RefreshStatsDisplay();
        }

        private void UpdateModeDependentTexts()
        {
            bool isOcr = string.Equals(this.activeSourceMode, "ocr", StringComparison.OrdinalIgnoreCase);
            this.btnSelectRegion.Text = LocalizationManager.T(isOcr ? "aureum_farm.select_region" : "aureum_farm.detect_memory");
            this.lblPreviewHeader.Text = LocalizationManager.T(isOcr ? "aureum_farm.preview_header" : "aureum_farm.memory_header");
            this.btnTestCapture.Text = LocalizationManager.T(isOcr ? "aureum_farm.test_capture" : "aureum_farm.read_memory_now");
            this.farmToolTip.SetToolTip(
                this.btnSelectRegion,
                LocalizationManager.T(isOcr ? "tooltip.aureum_farm_select" : "tooltip.aureum_farm_detect"));
        }

        private void OnCaptureControlChanged(object sender, EventArgs e)
        {
            if (this.isPopulatingUi) return;

            this.captureConfig.RelativeToClientWindow = this.chkRelativeClient.Checked;
            this.captureConfig.CropX = (int)this.numX.Value;
            this.captureConfig.CropY = (int)this.numY.Value;
            this.captureConfig.CropW = (int)this.numW.Value;
            this.captureConfig.CropH = (int)this.numH.Value;
            this.captureConfig.Threshold = (int)this.numThreshold.Value;
            this.captureConfig.AutoThreshold = this.chkAutoThreshold.Checked;
            this.captureConfig.InvertColors = this.chkInvertOcr.Checked;
            this.captureConfig.PollIntervalSeconds = (int)this.numIntervalSec.Value;
            this.captureConfig.PauseInTown = this.chkPauseInTown.Checked;

            UpdateThresholdControlsEnabled();
            if (this.captureTimer != null)
            {
                this.captureTimer.Interval = Math.Max(1, this.captureConfig.PollIntervalSeconds) * 1000;
            }

            ApplyTownAutoPauseIfNeeded();
            FarmStore.SaveConfig(this.captureConfig);
        }

        private void UpdateThresholdControlsEnabled()
        {
            bool manual = !this.chkAutoThreshold.Checked;
            this.numThreshold.Enabled = manual;
            this.chkInvertOcr.Enabled = manual;
        }

        public void SelectSubTab(string subTab)
        {
            bool isHistory = string.Equals(subTab, "history", StringComparison.OrdinalIgnoreCase);
            this.activeSubTab = isHistory ? "history" : "monitor";
            this.btnSubMonitor.IsActive = !isHistory;
            this.btnSubHistory.IsActive = isHistory;
            this.panelMonitor.Visible = !isHistory;
            this.panelHistory.Visible = isHistory;

            if (isHistory)
            {
                RefreshHistoryGrid();
            }
        }

        public void UpdateLiveContext(string mapCode, string charName, bool inTown)
        {
            this.liveMapCode = mapCode ?? string.Empty;
            this.liveCharacterName = charName ?? string.Empty;
            this.liveInTown = inTown;
            ApplyTownAutoPauseIfNeeded();
            RefreshStatsDisplay();
        }

        private void ApplyTownAutoPauseIfNeeded()
        {
            bool pauseNow = this.captureConfig.PauseInTown && this.liveInTown && this.tracker.IsRunning;
            this.tracker.SetTownAutoPause(pauseNow, DateTime.UtcNow);
        }

        private Client GetActiveClient()
        {
            return this.session != null ? this.session.Client : null;
        }

        private IntPtr GetAttachedClientHandle()
        {
            try
            {
                Client c = GetActiveClient();
                if (c != null && c.process != null && !c.process.HasExited)
                {
                    return c.process.MainWindowHandle;
                }
            }
            catch
            {
            }
            return IntPtr.Zero;
        }

        private int ResolveEffectiveZenyAddress(Client client)
        {
            if (client != null && client.CurrentZenyAddress != 0)
            {
                return client.CurrentZenyAddress;
            }

            int cfgAddr;
            if (FarmCaptureConfig.TryParseHexAddress(this.captureConfig.ZenyAddressHex, out cfgAddr))
            {
                if (client != null)
                {
                    client.SetZenyAddress(cfgAddr);
                }
                return cfgAddr;
            }

            return 0;
        }

        private void ApplyManualHexAddress()
        {
            int addr;
            if (!FarmCaptureConfig.TryParseHexAddress(this.txtMemAddr.Text, out addr))
            {
                MessageBox.Show(this, LocalizationManager.T("aureum_farm.invalid_hex"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string hex = "0x" + addr.ToString("X8");
            this.txtMemAddr.Text = hex;
            this.captureConfig.ZenyAddressHex = hex;
            FarmStore.SaveConfig(this.captureConfig);

            Client c = GetActiveClient();
            if (c != null)
            {
                c.SetZenyAddress(addr);
            }

            RunSingleReadAsync();
        }

        private void OnCopyHexAddressClicked(object sender, EventArgs e)
        {
            string txt = this.txtMemAddr.Text != null ? this.txtMemAddr.Text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(txt)) return;
            try
            {
                Clipboard.SetText(txt);
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.addr_copied", txt);
            }
            catch
            {
            }
        }

        private void OnPrimaryActionClicked(object sender, EventArgs e)
        {
            if (string.Equals(this.activeSourceMode, "ocr", StringComparison.OrdinalIgnoreCase))
            {
                OnSelectRegionClicked();
            }
            else
            {
                OpenMemoryDetectorDialog();
            }
        }

        private void OpenMemoryDetectorDialog()
        {
            Client client = GetActiveClient();
            if (client == null || !client.HasMemorySupport || !client.IsProcessAlive())
            {
                MessageBox.Show(
                    this,
                    LocalizationManager.T("aureum_farm.detect_need_client"),
                    LocalizationManager.T("title.warning"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = LocalizationManager.T("aureum_farm.detect_title");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(416, 304);

                Label lblStep1 = new Label
                {
                    Text = LocalizationManager.T("aureum_farm.detect_step1"),
                    Location = new Point(12, 10),
                    AutoSize = true,
                    Font = this.boldFont,
                    UseMnemonic = false
                };
                TextBox txtVal1 = new TextBox
                {
                    Location = new Point(12, 30),
                    Size = new Size(254, 23),
                    Font = this.regularFont
                };
                Button btnScan1 = new Button
                {
                    Text = LocalizationManager.T("aureum_farm.detect_btn_scan"),
                    Location = new Point(274, 29),
                    Size = new Size(130, 25),
                    Font = this.boldFont
                };

                Label lblStep2 = new Label
                {
                    Text = LocalizationManager.T("aureum_farm.detect_step2"),
                    Location = new Point(12, 62),
                    AutoSize = true,
                    Font = this.smallFont,
                    UseMnemonic = false
                };
                TextBox txtVal2 = new TextBox
                {
                    Location = new Point(12, 80),
                    Size = new Size(254, 23),
                    Font = this.regularFont,
                    Enabled = false
                };
                Button btnScan2 = new Button
                {
                    Text = LocalizationManager.T("aureum_farm.detect_btn_refine"),
                    Location = new Point(274, 79),
                    Size = new Size(130, 25),
                    Font = this.smallBoldFont,
                    Enabled = false
                };

                Label lblStatus = new Label
                {
                    Text = LocalizationManager.T("aureum_farm.detect_hint_initial"),
                    Location = new Point(12, 110),
                    Size = new Size(392, 18),
                    Font = this.smallFont,
                    UseMnemonic = false
                };

                ListBox lstCandidates = new ListBox
                {
                    Location = new Point(12, 132),
                    Size = new Size(392, 124),
                    Font = new Font("Consolas", 8.5F, FontStyle.Regular)
                };

                Button btnRefreshVals = new Button
                {
                    Text = LocalizationManager.T("aureum_farm.detect_refresh"),
                    Location = new Point(12, 266),
                    Size = new Size(124, 26),
                    Font = this.smallFont,
                    Enabled = false
                };
                Button btnUse = new Button
                {
                    Text = LocalizationManager.T("aureum_farm.detect_use"),
                    Location = new Point(204, 266),
                    Size = new Size(116, 26),
                    Font = this.boldFont,
                    Enabled = false
                };
                Button btnCancel = new Button
                {
                    Text = LocalizationManager.T("title.no"),
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(326, 266),
                    Size = new Size(78, 26),
                    Font = this.regularFont
                };

                List<int> currentCandidates = new List<int>();
                int hpAddr = client.CurrentHpAddress;

                System.Action populateCandidates = delegate
                {
                    lstCandidates.Items.Clear();
                    int limit = Math.Min(120, currentCandidates.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        int addr = currentCandidates[i];
                        int liveVal;
                        bool readOk = client.TryReadInt32At(addr, out liveVal);
                        long offset = hpAddr > 0 ? ((long)addr - hpAddr) : 0;
                        string offsetTag = hpAddr > 0
                            ? (offset >= 0 ? ("HP +0x" + offset.ToString("X")) : ("HP -0x" + Math.Abs(offset).ToString("X")))
                            : "-";
                        string valStr = readOk ? FarmSessionTracker.FormatZeny(liveVal) + " z" : "?";
                        lstCandidates.Items.Add(string.Format(CultureInfo.InvariantCulture, "0x{0:X8}  ({1,-11})  =  {2}", addr, offsetTag, valStr));
                    }

                    if (lstCandidates.Items.Count > 0)
                    {
                        lstCandidates.SelectedIndex = 0;
                        btnUse.Enabled = true;
                        btnRefreshVals.Enabled = true;
                    }
                    else
                    {
                        btnUse.Enabled = false;
                        btnRefreshVals.Enabled = false;
                    }
                };

                btnScan1.Click += delegate
                {
                    long parsed;
                    if (!FarmDigitOcr.TryParseZenyText(txtVal1.Text, out parsed) || parsed < 0 || parsed > int.MaxValue)
                    {
                        MessageBox.Show(dlg, LocalizationManager.T("aureum_farm.invalid_zeny"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    btnScan1.Enabled = false;
                    dlg.Cursor = Cursors.WaitCursor;
                    try
                    {
                        currentCandidates = client.ScanMemoryForZenyCandidates((int)parsed);
                        populateCandidates();
                        txtVal2.Enabled = currentCandidates.Count > 0;
                        btnScan2.Enabled = currentCandidates.Count > 0;
                        lblStatus.Text = LocalizationManager.T("aureum_farm.detect_found_count", currentCandidates.Count);
                        if (currentCandidates.Count == 1)
                        {
                            lblStatus.Text = LocalizationManager.T("aureum_farm.detect_found_exact");
                        }
                    }
                    finally
                    {
                        dlg.Cursor = Cursors.Default;
                        btnScan1.Enabled = true;
                    }
                };

                btnScan2.Click += delegate
                {
                    long parsed2;
                    if (!FarmDigitOcr.TryParseZenyText(txtVal2.Text, out parsed2) || parsed2 < 0 || parsed2 > int.MaxValue)
                    {
                        MessageBox.Show(dlg, LocalizationManager.T("aureum_farm.invalid_zeny"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    currentCandidates = client.FilterZenyCandidates(currentCandidates, (int)parsed2);
                    populateCandidates();
                    lblStatus.Text = currentCandidates.Count == 1
                        ? LocalizationManager.T("aureum_farm.detect_found_exact")
                        : LocalizationManager.T("aureum_farm.detect_found_count", currentCandidates.Count);
                };

                btnRefreshVals.Click += delegate { populateCandidates(); };

                System.Action applyChosen = delegate
                {
                    int idx = lstCandidates.SelectedIndex;
                    if (idx < 0 || idx >= currentCandidates.Count) return;

                    int chosenAddr = currentCandidates[idx];
                    string hex = "0x" + chosenAddr.ToString("X8");
                    client.SetZenyAddress(chosenAddr);
                    this.captureConfig.ZenyAddressHex = hex;
                    this.txtMemAddr.Text = hex;
                    SetSourceMode("memory", true);
                    RunSingleReadAsync();

                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                btnUse.Click += delegate { applyChosen(); };
                lstCandidates.DoubleClick += delegate { applyChosen(); };

                dlg.Controls.Add(lblStep1);
                dlg.Controls.Add(txtVal1);
                dlg.Controls.Add(btnScan1);
                dlg.Controls.Add(lblStep2);
                dlg.Controls.Add(txtVal2);
                dlg.Controls.Add(btnScan2);
                dlg.Controls.Add(lblStatus);
                dlg.Controls.Add(lstCandidates);
                dlg.Controls.Add(btnRefreshVals);
                dlg.Controls.Add(btnUse);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnScan1;
                dlg.CancelButton = btnCancel;

                dlg.ShowDialog(this);
            }
        }

        private bool TryResolveCaptureScreenRect(out Rectangle screenRect, out bool attachedToClient)
        {
            attachedToClient = false;
            int w = Math.Max(8, this.captureConfig.CropW);
            int h = Math.Max(6, this.captureConfig.CropH);
            int x = this.captureConfig.CropX;
            int y = this.captureConfig.CropY;

            if (this.captureConfig.RelativeToClientWindow)
            {
                IntPtr hwnd = GetAttachedClientHandle();
                if (hwnd != IntPtr.Zero && !IsIconic(hwnd))
                {
                    POINT pt = new POINT { X = 0, Y = 0 };
                    RECT cr;
                    if (GetClientRect(hwnd, out cr) && ClientToScreen(hwnd, ref pt) && (cr.Right - cr.Left) > 0)
                    {
                        attachedToClient = true;
                        screenRect = new Rectangle(pt.X + x, pt.Y + y, w, h);
                        return true;
                    }
                }
            }

            screenRect = new Rectangle(x, y, w, h);
            return true;
        }

        private void OnSelectRegionClicked()
        {
            Form topHost = this.FindForm();
            try
            {
                using (ScreenRegionSelectorForm selector = new ScreenRegionSelectorForm(LocalizationManager.T("aureum_farm.selector_hint")))
                {
                    if (selector.ShowDialog(topHost) == DialogResult.OK && !selector.SelectedScreenRectangle.IsEmpty)
                    {
                        Rectangle sel = selector.SelectedScreenRectangle;
                        int saveX = sel.X;
                        int saveY = sel.Y;

                        if (this.captureConfig.RelativeToClientWindow)
                        {
                            IntPtr hwnd = GetAttachedClientHandle();
                            POINT pt = new POINT { X = 0, Y = 0 };
                            if (hwnd != IntPtr.Zero && !IsIconic(hwnd) && ClientToScreen(hwnd, ref pt))
                            {
                                saveX = sel.X - pt.X;
                                saveY = sel.Y - pt.Y;
                            }
                            else
                            {
                                this.isPopulatingUi = true;
                                this.chkRelativeClient.Checked = false;
                                this.captureConfig.RelativeToClientWindow = false;
                                this.isPopulatingUi = false;
                            }
                        }

                        this.isPopulatingUi = true;
                        SetNudValue(this.numX, Math.Max(0, saveX));
                        SetNudValue(this.numY, Math.Max(0, saveY));
                        SetNudValue(this.numW, sel.Width);
                        SetNudValue(this.numH, sel.Height);
                        this.isPopulatingUi = false;
                        OnCaptureControlChanged(this, EventArgs.Empty);

                        RunSingleReadAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("AureumFarmForm", "Region selector error", ex);
            }
        }

        private void OnStartStopClicked(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            if (this.tracker.IsRunning)
            {
                this.tracker.Stop(now);
            }
            else
            {
                this.tracker.Start(now);
                ApplyTownAutoPauseIfNeeded();
                RunSingleReadAsync();
            }
            RefreshStatsDisplay();
        }

        private void OnPauseResumeClicked(object sender, EventArgs e)
        {
            this.tracker.TogglePause(DateTime.UtcNow);
            RefreshStatsDisplay();
        }

        private void OnResetClicked(object sender, EventArgs e)
        {
            this.tracker.Reset(DateTime.UtcNow, true);
            this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_reset");
            RefreshStatsDisplay();
        }

        private void OnAddLootClicked(object sender, EventArgs e)
        {
            string input;
            if (!ShowZenyInputDialog(
                LocalizationManager.T("aureum_farm.add_loot_title"),
                LocalizationManager.T("aureum_farm.add_loot_prompt"),
                "",
                out input))
            {
                return;
            }

            long val;
            if (!FarmDigitOcr.TryParseZenyText(input, out val) || val == 0)
            {
                MessageBox.Show(this, LocalizationManager.T("aureum_farm.invalid_zeny"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.tracker.AddExtraLoot(val);
            RefreshStatsDisplay();
        }

        private void OnManualZenyClicked(object sender, EventArgs e)
        {
            string input;
            if (!ShowZenyInputDialog(
                LocalizationManager.T("aureum_farm.manual_zeny_title"),
                LocalizationManager.T("aureum_farm.manual_zeny_prompt"),
                this.tracker.CurrentZeny > 0 ? this.tracker.CurrentZeny.ToString(CultureInfo.InvariantCulture) : "",
                out input))
            {
                return;
            }

            long val;
            if (!FarmDigitOcr.TryParseZenyText(input, out val) || val < 0)
            {
                MessageBox.Show(this, LocalizationManager.T("aureum_farm.invalid_zeny"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.tracker.SetManualCurrentZeny(val, DateTime.UtcNow);
            this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_manual", FarmSessionTracker.FormatZeny(val));
            RefreshStatsDisplay();
        }

        private void OnPreset1080pClicked(object sender, EventArgs e)
        {
            this.captureConfig.Apply1080pPreset();
            LoadConfigToControls();
            SetSourceMode("ocr", true);
            RunSingleReadAsync();
        }

        private void OnSaveSessionClicked(object sender, EventArgs e)
        {
            FarmSessionRecord rec = this.tracker.BuildSessionRecord(this.liveCharacterName, this.liveMapCode, DateTime.UtcNow);
            if (rec.ElapsedSeconds < 1 && rec.ZenyGained == 0 && rec.ExtraLootZeny == 0)
            {
                MessageBox.Show(this, LocalizationManager.T("aureum_farm.nothing_to_save"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            FarmStore.AddSession(rec);
            this.savedSessions = FarmStore.LoadSessions();
            RefreshHistoryGrid();
            this.btnSubHistory.Text = LocalizationManager.T("aureum_farm.sub_history", this.savedSessions.Count);
            this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_saved");
        }

        private void RunSingleReadAsync()
        {
            if (string.Equals(this.activeSourceMode, "memory", StringComparison.OrdinalIgnoreCase))
            {
                ReadMemoryZenyNow();
            }
            else
            {
                RunSingleOcrCaptureAsync();
            }
        }

        private void ReadMemoryZenyNow()
        {
            Client client = GetActiveClient();
            if (client == null || !client.HasMemorySupport || !client.IsProcessAlive())
            {
                this.lblLastRead.Text = LocalizationManager.T("aureum_farm.no_digits");
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.mem_wait_client");
                RefreshStatsDisplay();
                return;
            }

            int effAddr = ResolveEffectiveZenyAddress(client);
            if (effAddr == 0)
            {
                this.lblLastRead.Text = LocalizationManager.T("aureum_farm.mem_no_addr_short");
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.mem_need_detect");
                RefreshStatsDisplay();
                return;
            }

            long zeny;
            if (client.TryReadZeny(out zeny))
            {
                bool glitch;
                if (!this.tracker.IsEffectivelyPaused)
                {
                    this.tracker.FeedReading(zeny, 1.0, DateTime.UtcNow, out glitch, true);
                }
                string zStr = FarmSessionTracker.FormatZeny(zeny) + " z";
                this.lblLastRead.Text = zStr + " (100%)";
                this.lblMemLiveValue.Text = zStr;
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.mem_read_ok", FarmSessionTracker.FormatZeny(zeny), "0x" + effAddr.ToString("X8"));
            }
            else
            {
                this.lblLastRead.Text = LocalizationManager.T("aureum_farm.no_digits");
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.mem_read_fail", "0x" + effAddr.ToString("X8"));
            }

            RefreshStatsDisplay();
        }

        private void RunSingleOcrCaptureAsync()
        {
            if (Interlocked.CompareExchange(ref this.isOcrBusy, 1, 0) != 0)
            {
                return;
            }

            Rectangle rect;
            bool attached;
            if (!TryResolveCaptureScreenRect(out rect, out attached))
            {
                Interlocked.Exchange(ref this.isOcrBusy, 0);
                return;
            }

            FarmOcrOptions opts = new FarmOcrOptions
            {
                Threshold = this.captureConfig.Threshold,
                AutoThreshold = this.captureConfig.AutoThreshold,
                InvertColors = this.captureConfig.InvertColors,
                ScaleFactor = 3
            };

            ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap crop = null;
                FarmOcrResult ocrRes = null;
                string errMsg = null;

                try
                {
                    crop = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(crop))
                    {
                        g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
                    }
                    ocrRes = FarmDigitOcr.RecognizeZeny(crop, opts);
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                }
                finally
                {
                    if (crop != null) crop.Dispose();
                }

                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    if (ocrRes != null) ocrRes.Dispose();
                    Interlocked.Exchange(ref this.isOcrBusy, 0);
                    return;
                }

                try
                {
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        try
                        {
                            if (!this.IsDisposed)
                            {
                                ApplyOcrResultOnUi(ocrRes, errMsg, attached);
                            }
                            else if (ocrRes != null)
                            {
                                ocrRes.Dispose();
                            }
                        }
                        finally
                        {
                            Interlocked.Exchange(ref this.isOcrBusy, 0);
                        }
                    });
                }
                catch
                {
                    if (ocrRes != null) ocrRes.Dispose();
                    Interlocked.Exchange(ref this.isOcrBusy, 0);
                }
            });
        }

        private void ApplyOcrResultOnUi(FarmOcrResult ocrRes, string errMsg, bool attached)
        {
            if (ocrRes != null && ocrRes.PreviewBitmap != null)
            {
                Image old = this.pbPreview.Image;
                this.pbPreview.Image = ocrRes.PreviewBitmap;
                ocrRes.PreviewBitmap = null;
                if (old != null) old.Dispose();
            }

            if (errMsg != null)
            {
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_error", errMsg);
                if (ocrRes != null) ocrRes.Dispose();
                return;
            }

            if (ocrRes != null && ocrRes.Success)
            {
                bool glitch = false;
                if (!this.tracker.IsEffectivelyPaused)
                {
                    this.tracker.FeedReading(ocrRes.ParsedZeny, ocrRes.AverageConfidence, DateTime.UtcNow, out glitch, false);
                }

                this.lblLastRead.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} ({1:0}%)",
                    FarmSessionTracker.FormatZeny(ocrRes.ParsedZeny),
                    ocrRes.AverageConfidence * 100.0);

                if (glitch)
                {
                    this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_glitch", FarmSessionTracker.FormatZeny(ocrRes.ParsedZeny));
                }
                else
                {
                    this.lblOcrStatus.Text = LocalizationManager.T(
                        "aureum_farm.status_ok",
                        FarmSessionTracker.FormatZeny(ocrRes.ParsedZeny),
                        ocrRes.EffectiveThreshold);
                }
            }
            else
            {
                this.lblLastRead.Text = LocalizationManager.T("aureum_farm.no_digits");
                this.lblOcrStatus.Text = LocalizationManager.T("aureum_farm.status_no_digits");
            }

            if (ocrRes != null) ocrRes.Dispose();
            RefreshStatsDisplay(attached);
        }

        private void RefreshStatsDisplay(bool? attachedOverride = null)
        {
            if (this.IsDisposed) return;

            DateTime now = DateTime.UtcNow;
            double totalPerHr = this.tracker.GetTotalProfitPerHour(now);
            long totalProfit = this.tracker.TotalProfit;
            TimeSpan elapsed = this.tracker.GetElapsed(now);

            string rateStr = FarmSessionTracker.FormatZeny((long)Math.Round(totalPerHr)) + " z/h";
            string shortStr = "(" + FarmSessionTracker.FormatShortPerHour(totalPerHr) + ")";
            string timeStr = FarmSessionTracker.FormatDuration(elapsed);

            this.lblZphBig.Text = rateStr;
            this.lblZphShort.Text = shortStr;
            this.lblTimerBig.Text = timeStr;

            string mapStr = string.IsNullOrEmpty(this.liveMapCode) ? "-" : this.liveMapCode;
            this.lblSubStats.Text = LocalizationManager.T(
                "aureum_farm.sub_stats",
                FarmSessionTracker.FormatZeny(this.tracker.ZenyGained),
                FarmSessionTracker.FormatZeny(this.tracker.ExtraLootZeny),
                FarmSessionTracker.FormatZeny(this.tracker.CurrentZeny),
                mapStr);

            bool dark = ThemeManager.IsDarkMode;
            Color green = dark ? Color.FromArgb(88, 224, 134) : Color.FromArgb(22, 138, 66);
            Color amber = dark ? Color.FromArgb(245, 190, 74) : Color.FromArgb(182, 108, 12);
            Color muted = dark ? Color.FromArgb(158, 144, 112) : Color.FromArgb(118, 102, 74);

            if (!this.tracker.IsRunning)
            {
                this.lblStateBadge.Text = LocalizationManager.T("aureum_farm.badge_stopped");
                this.lblStateBadge.ForeColor = muted;
                this.lblZphBig.ForeColor = muted;
            }
            else if (this.tracker.AutoPausedInTown)
            {
                this.lblStateBadge.Text = LocalizationManager.T("aureum_farm.badge_town");
                this.lblStateBadge.ForeColor = amber;
                this.lblZphBig.ForeColor = amber;
            }
            else if (this.tracker.IsPaused)
            {
                this.lblStateBadge.Text = LocalizationManager.T("aureum_farm.badge_paused");
                this.lblStateBadge.ForeColor = amber;
                this.lblZphBig.ForeColor = amber;
            }
            else
            {
                this.lblStateBadge.Text = LocalizationManager.T("aureum_farm.badge_running");
                this.lblStateBadge.ForeColor = green;
                this.lblZphBig.ForeColor = green;
            }

            this.btnStartStop.Text = this.tracker.IsRunning
                ? LocalizationManager.T("aureum_farm.stop")
                : LocalizationManager.T("aureum_farm.start");
            this.btnPauseResume.Enabled = this.tracker.IsRunning;
            this.btnPauseResume.Text = this.tracker.IsPaused
                ? LocalizationManager.T("aureum_farm.resume")
                : LocalizationManager.T("aureum_farm.pause");

            Client client = GetActiveClient();
            bool memConnected = client != null && client.HasMemorySupport && client.IsProcessAlive();
            int effAddr = ResolveEffectiveZenyAddress(client);

            if (string.Equals(this.activeSourceMode, "memory", StringComparison.OrdinalIgnoreCase))
            {
                this.lblClientAttachInfo.Text = memConnected
                    ? LocalizationManager.T("aureum_farm.client_mem_ready")
                    : LocalizationManager.T("aureum_farm.client_mem_none");
                this.lblMemClientState.Text = memConnected
                    ? LocalizationManager.T("aureum_farm.mem_client_connected", string.IsNullOrEmpty(this.liveCharacterName) ? client.processName : this.liveCharacterName)
                    : LocalizationManager.T("aureum_farm.mem_client_disconnected");
                this.lblMemClientState.ForeColor = memConnected ? green : amber;

                if (effAddr != 0)
                {
                    int hpAddr = client != null ? client.CurrentHpAddress : 0;
                    long diff = hpAddr > 0 ? ((long)effAddr - hpAddr) : 0;
                    string offsetStr = hpAddr > 0
                        ? (diff >= 0 ? ("HP +0x" + diff.ToString("X")) : ("HP -0x" + Math.Abs(diff).ToString("X")))
                        : "-";
                    this.lblMemAddressDetail.Text = string.Format(CultureInfo.InvariantCulture, "0x{0:X8}  ({1})", effAddr, offsetStr);
                }
                else
                {
                    this.lblMemAddressDetail.Text = LocalizationManager.T("aureum_farm.mem_no_addr_detail");
                }

                this.lblMemLiveValue.Text = this.tracker.CurrentZeny > 0
                    ? (FarmSessionTracker.FormatZeny(this.tracker.CurrentZeny) + " z")
                    : "- z";
                this.lblMemLiveValue.ForeColor = this.tracker.CurrentZeny > 0 ? green : muted;
            }
            else
            {
                bool attached = attachedOverride.HasValue ? attachedOverride.Value : (GetAttachedClientHandle() != IntPtr.Zero);
                this.lblClientAttachInfo.Text = attached
                    ? LocalizationManager.T("aureum_farm.client_attached")
                    : LocalizationManager.T("aureum_farm.client_desktop");
            }

            if (this.miniHud != null && !this.miniHud.IsDisposed && this.miniHud.Visible)
            {
                string hudDetails = LocalizationManager.T(
                    "aureum_farm.hud_details",
                    FarmSessionTracker.FormatZeny(totalProfit),
                    timeStr);
                this.miniHud.UpdateMetrics(rateStr, shortStr, hudDetails, this.tracker.IsRunning, this.tracker.IsEffectivelyPaused);
            }
        }

        public void ToggleMiniHud()
        {
            if (this.miniHud == null || this.miniHud.IsDisposed)
            {
                this.miniHud = new FarmMiniHudForm();
                this.miniHud.PauseToggleRequested += delegate
                {
                    if (!this.tracker.IsRunning)
                    {
                        this.tracker.Start(DateTime.UtcNow);
                    }
                    else
                    {
                        this.tracker.TogglePause(DateTime.UtcNow);
                    }
                    RefreshStatsDisplay();
                };
                this.miniHud.CloseRequested += delegate { RefreshStatsDisplay(); };
                this.miniHud.PositionChanged += delegate
                {
                    if (this.miniHud != null && !this.miniHud.IsDisposed)
                    {
                        this.captureConfig.HudX = this.miniHud.Location.X;
                        this.captureConfig.HudY = this.miniHud.Location.Y;
                        FarmStore.SaveConfig(this.captureConfig);
                    }
                };

                if (this.captureConfig.HudX >= 0 && this.captureConfig.HudY >= 0)
                {
                    this.miniHud.Location = new Point(this.captureConfig.HudX, this.captureConfig.HudY);
                }
                else
                {
                    Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                    this.miniHud.Location = new Point(wa.Right - this.miniHud.Width - 24, wa.Top + 24);
                }
            }

            if (this.miniHud.Visible)
            {
                this.miniHud.Hide();
            }
            else
            {
                this.miniHud.ApplyTheme(ThemeManager.IsDarkMode);
                this.miniHud.Show();
                RefreshStatsDisplay();
            }
        }

        private void RefreshHistoryGrid()
        {
            this.dgvHistory.Rows.Clear();
            long sumProfit = 0;
            double maxRate = 0;

            for (int i = 0; i < this.savedSessions.Count; i++)
            {
                FarmSessionRecord r = this.savedSessions[i];
                if (r == null) continue;
                long total = r.ZenyGained + r.ExtraLootZeny;
                sumProfit += total;
                if (r.TotalZenyPerHour > maxRate) maxRate = r.TotalZenyPerHour;

                string place = (!string.IsNullOrEmpty(r.MapName) && r.MapName != "-")
                    ? (r.MapName + " (" + r.CharacterName + ")")
                    : r.CharacterName;
                string dur = FarmSessionTracker.FormatDuration(TimeSpan.FromSeconds(Math.Max(0, r.ElapsedSeconds)));
                string profit = FarmSessionTracker.FormatZeny(total) + " z";
                string rate = FarmSessionTracker.FormatZeny((long)Math.Round(r.TotalZenyPerHour)) + " z/h";

                int idx = this.dgvHistory.Rows.Add(r.TimestampIso, place, dur, profit, rate);
                this.dgvHistory.Rows[idx].Tag = r.Id;
            }

            this.btnSubHistory.Text = LocalizationManager.T("aureum_farm.sub_history", this.savedSessions.Count);
            this.lblHistorySummary.Text = LocalizationManager.T(
                "aureum_farm.history_summary",
                this.savedSessions.Count,
                FarmSessionTracker.FormatZeny(sumProfit),
                FarmSessionTracker.FormatShortPerHour(maxRate));

            bool hasRows = this.savedSessions.Count > 0;
            this.btnExportCsv.Enabled = hasRows;
            this.btnDeleteSession.Enabled = hasRows;
            this.btnClearHistory.Enabled = hasRows;
        }

        private void OnExportCsvClicked(object sender, EventArgs e)
        {
            if (this.savedSessions.Count == 0) return;
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = "AureumFarm_" + DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + ".csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    FarmStore.ExportSessionsCsv(sfd.FileName, this.savedSessions);
                    MessageBox.Show(this, LocalizationManager.T("aureum_farm.export_ok", Path.GetFileName(sfd.FileName)), "AureumFarm", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, LocalizationManager.T("title.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnDeleteSessionClicked(object sender, EventArgs e)
        {
            if (this.dgvHistory.SelectedRows.Count == 0) return;
            string id = this.dgvHistory.SelectedRows[0].Tag as string;
            if (string.IsNullOrEmpty(id)) return;

            if (FarmStore.DeleteSession(id))
            {
                this.savedSessions = FarmStore.LoadSessions();
                RefreshHistoryGrid();
            }
        }

        private void OnClearHistoryClicked(object sender, EventArgs e)
        {
            if (this.savedSessions.Count == 0) return;
            if (MessageBox.Show(this, LocalizationManager.T("aureum_farm.confirm_clear"), LocalizationManager.T("title.warning"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }
            FarmStore.ClearSessions();
            this.savedSessions = new List<FarmSessionRecord>();
            RefreshHistoryGrid();
        }

        private bool ShowZenyInputDialog(string title, string prompt, string initialValue, out string resultText)
        {
            resultText = null;
            using (Form dlg = new Form())
            {
                dlg.Text = title;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(310, 122);

                Label lbl = new Label { Text = prompt, Location = new Point(14, 14), AutoSize = true, Font = this.regularFont, UseMnemonic = false };
                TextBox txt = new TextBox { Text = initialValue ?? "", Location = new Point(14, 38), Size = new Size(282, 23), Font = this.regularFont };
                Button btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(140, 78), Size = new Size(74, 26), Font = this.boldFont };
                Button btnCancel = new Button { Text = LocalizationManager.T("title.no"), DialogResult = DialogResult.Cancel, Location = new Point(222, 78), Size = new Size(74, 26), Font = this.regularFont };

                dlg.Controls.Add(lbl);
                dlg.Controls.Add(txt);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                resultText = txt.Text != null ? txt.Text.Trim() : "";
                return true;
            }
        }

        public void ApplyLocalizedTexts()
        {
            this.btnSubMonitor.Text = LocalizationManager.T("aureum_farm.sub_monitor");
            this.btnSubHistory.Text = LocalizationManager.T("aureum_farm.sub_history", this.savedSessions.Count);
            this.btnToggleHud.Text = LocalizationManager.T("aureum_farm.mini_hud");
            this.btnSaveSession.Text = LocalizationManager.T("aureum_farm.save_session");

            this.rbModeMemory.Text = LocalizationManager.T("aureum_farm.mode_memory");
            this.rbModeOcr.Text = LocalizationManager.T("aureum_farm.mode_ocr");
            this.lblMemAddr.Text = LocalizationManager.T("aureum_farm.mem_addr_label");
            this.btnApplyMemAddr.Text = LocalizationManager.T("aureum_farm.mem_apply");
            this.btnCopyMemAddr.Text = LocalizationManager.T("aureum_farm.mem_copy");
            this.lblMemNote.Text = LocalizationManager.T("aureum_farm.mem_note");

            this.btnResetFarm.Text = LocalizationManager.T("aureum_farm.reset");
            this.btnAddLoot.Text = LocalizationManager.T("aureum_farm.add_loot");
            this.btnManualZeny.Text = LocalizationManager.T("aureum_farm.manual_zeny");
            this.btnPreset1080p.Text = LocalizationManager.T("aureum_farm.preset_1080p");

            this.chkRelativeClient.Text = LocalizationManager.T("aureum_farm.relative_client");
            this.lblThreshold.Text = LocalizationManager.T("aureum_farm.threshold");
            this.chkAutoThreshold.Text = LocalizationManager.T("aureum_farm.auto_threshold");
            this.chkInvertOcr.Text = LocalizationManager.T("aureum_farm.invert_ocr");
            this.lblInterval.Text = LocalizationManager.T("aureum_farm.interval_s");
            this.chkPauseInTown.Text = LocalizationManager.T("aureum_farm.pause_in_town");

            this.btnExportCsv.Text = LocalizationManager.T("aureum_farm.export_csv");
            this.btnDeleteSession.Text = LocalizationManager.T("aureum_farm.delete_session");
            this.btnClearHistory.Text = LocalizationManager.T("aureum_farm.clear_history");

            this.dgvHistory.Columns["colDate"].HeaderText = LocalizationManager.T("aureum_farm.col_date");
            this.dgvHistory.Columns["colPlace"].HeaderText = LocalizationManager.T("aureum_farm.col_place");
            this.dgvHistory.Columns["colDuration"].HeaderText = LocalizationManager.T("aureum_farm.col_duration");
            this.dgvHistory.Columns["colProfit"].HeaderText = LocalizationManager.T("aureum_farm.col_profit");
            this.dgvHistory.Columns["colRate"].HeaderText = LocalizationManager.T("aureum_farm.col_rate");

            UpdateModeDependentTexts();

            this.farmToolTip.SetToolTip(this.btnStartStop, LocalizationManager.T("tooltip.aureum_farm_start"));
            this.farmToolTip.SetToolTip(this.btnAddLoot, LocalizationManager.T("tooltip.aureum_farm_loot"));
            this.farmToolTip.SetToolTip(this.btnManualZeny, LocalizationManager.T("tooltip.aureum_farm_manual"));
            this.farmToolTip.SetToolTip(this.btnToggleHud, LocalizationManager.T("tooltip.aureum_farm_hud"));
            this.farmToolTip.SetToolTip(this.chkPauseInTown, LocalizationManager.T("tooltip.aureum_farm_town"));

            RefreshStatsDisplay();
            RefreshHistoryGrid();
        }

        public void ApplyCustomThemeStyling()
        {
            bool dark = ThemeManager.IsDarkMode;
            Color cardBg = dark ? Color.FromArgb(30, 21, 7) : Color.FromArgb(255, 252, 243);
            Color border = dark ? Color.FromArgb(89, 66, 20) : Color.FromArgb(212, 192, 152);
            Color goldBtnBg = dark ? Color.FromArgb(212, 175, 55) : Color.FromArgb(184, 138, 28);
            Color goldBtnFore = dark ? Color.FromArgb(18, 12, 3) : Color.White;
            Color goldBtnBorder = dark ? Color.FromArgb(244, 217, 122) : Color.FromArgb(148, 108, 16);

            ModernCardPanel[] cards = new ModernCardPanel[] { this.cardStats, this.cardCaptureConfig, this.cardPreview };
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].BackColor = cardBg;
                    cards[i].BorderColor = border;
                }
            }

            if (this.btnSelectRegion != null)
            {
                this.btnSelectRegion.FlatStyle = FlatStyle.Flat;
                this.btnSelectRegion.BackColor = goldBtnBg;
                this.btnSelectRegion.ForeColor = goldBtnFore;
                this.btnSelectRegion.FlatAppearance.BorderColor = goldBtnBorder;
                this.btnSelectRegion.FlatAppearance.BorderSize = 1;
            }

            if (this.pnlMemoryTelemetry != null)
            {
                this.pnlMemoryTelemetry.BackColor = dark ? Color.FromArgb(20, 14, 4) : Color.FromArgb(250, 244, 226);
                this.lblMemAddressDetail.ForeColor = dark ? Color.FromArgb(196, 178, 136) : Color.FromArgb(92, 74, 40);
            }

            if (this.pbPreview != null)
            {
                this.pbPreview.BackColor = dark ? Color.FromArgb(16, 11, 3) : Color.FromArgb(250, 244, 226);
            }

            if (this.dgvHistory != null)
            {
                Color bg = dark ? Color.FromArgb(26, 18, 6) : Color.FromArgb(255, 253, 246);
                Color gridColor = dark ? Color.FromArgb(72, 52, 18) : Color.FromArgb(218, 200, 162);
                Color headerBg = dark ? Color.FromArgb(46, 33, 10) : Color.FromArgb(242, 229, 194);
                Color headerFore = dark ? Color.FromArgb(244, 217, 122) : Color.FromArgb(62, 44, 16);
                Color textFore = dark ? Color.FromArgb(236, 224, 192) : Color.FromArgb(42, 30, 14);
                Color selBg = dark ? Color.FromArgb(74, 54, 16) : Color.FromArgb(236, 216, 162);

                this.dgvHistory.BackgroundColor = bg;
                this.dgvHistory.GridColor = gridColor;
                this.dgvHistory.ColumnHeadersDefaultCellStyle.BackColor = headerBg;
                this.dgvHistory.ColumnHeadersDefaultCellStyle.ForeColor = headerFore;
                this.dgvHistory.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerBg;
                this.dgvHistory.ColumnHeadersDefaultCellStyle.SelectionForeColor = headerFore;
                this.dgvHistory.ColumnHeadersDefaultCellStyle.Font = this.smallBoldFont;
                this.dgvHistory.DefaultCellStyle.BackColor = bg;
                this.dgvHistory.DefaultCellStyle.ForeColor = textFore;
                this.dgvHistory.DefaultCellStyle.Font = this.smallFont;
                this.dgvHistory.DefaultCellStyle.SelectionBackColor = selBg;
                this.dgvHistory.DefaultCellStyle.SelectionForeColor = textFore;
            }

            if (this.miniHud != null && !this.miniHud.IsDisposed)
            {
                this.miniHud.ApplyTheme(dark);
            }

            RefreshStatsDisplay();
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

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            ApplyCustomThemeStyling();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.uiTickTimer != null)
                {
                    this.uiTickTimer.Stop();
                    this.uiTickTimer.Dispose();
                    this.uiTickTimer = null;
                }
                if (this.captureTimer != null)
                {
                    this.captureTimer.Stop();
                    this.captureTimer.Dispose();
                    this.captureTimer = null;
                }
                if (this.miniHud != null && !this.miniHud.IsDisposed)
                {
                    this.miniHud.Dispose();
                    this.miniHud = null;
                }
                if (this.pbPreview != null && this.pbPreview.Image != null)
                {
                    this.pbPreview.Image.Dispose();
                    this.pbPreview.Image = null;
                }
                if (this.farmToolTip != null)
                {
                    this.farmToolTip.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}

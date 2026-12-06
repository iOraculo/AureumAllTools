using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using _4RTools.Forms;
using _4RTools.Model;
using _4RTools.Model.AureumAI;
using _4RTools.Model.AureumFarm;
using _4RTools.Model.AureumVoter;
using _4RTools.Utils;
using Xunit;

namespace _4RTools.Tests
{
    [Collection("StaticStateTests")]
    public class UnifiedSuiteTests : IDisposable
    {
        private readonly string tempDir;
        private readonly string originalProfileFolder;
        private readonly string originalSettingsFile;
        private readonly string originalAureumProgressFile;
        private readonly string originalFarmDataDir;
        private readonly bool originalDarkMode;
        private readonly string originalLanguage;

        public UnifiedSuiteTests()
        {
            this.tempDir = Path.Combine(Path.GetTempPath(), "AureumAllToolsTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.tempDir);

            this.originalProfileFolder = AppConfig.ProfileFolder;
            this.originalSettingsFile = AppSettings.SettingsFilePath;
            this.originalAureumProgressFile = AureumProgressStore.ProgressFilePath;
            this.originalFarmDataDir = FarmStore.DataDirectory;
            this.originalDarkMode = ThemeManager.IsDarkMode;
            this.originalLanguage = LocalizationManager.CurrentLanguage;

            AppConfig.ProfileFolder = Path.Combine(this.tempDir, "Profile") + Path.DirectorySeparatorChar;
            AppSettings.SettingsFilePath = Path.Combine(this.tempDir, "settings.json");
            AureumProgressStore.ProgressFilePath = Path.Combine(this.tempDir, "aureum_progress.json");
            FarmStore.DataDirectory = Path.Combine(this.tempDir, "AureumFarm");
            LocalizationManager.SetLanguage(LocalizationManager.LANG_PT_BR);
        }

        public void Dispose()
        {
            ThemeManager.ApplyTheme(null, this.originalDarkMode);
            LocalizationManager.SetLanguage(this.originalLanguage);
            AppConfig.ProfileFolder = this.originalProfileFolder;
            AppSettings.SettingsFilePath = this.originalSettingsFile;
            AureumProgressStore.ProgressFilePath = this.originalAureumProgressFile;
            FarmStore.DataDirectory = this.originalFarmDataDir;

            try
            {
                if (Directory.Exists(this.tempDir))
                {
                    Directory.Delete(this.tempDir, true);
                }
            }
            catch
            {
            }
        }

        [Fact]
        public void EmbeddedBundleReader_LoadsAllAureumAiAndVoterAssets()
        {
            List<string> aiLua = EmbeddedBundleReader.ListFiles("AureumAI/USER_AI/");
            Assert.True(aiLua.Count >= 7);
            Assert.Contains(aiLua, p => p.EndsWith("AI_main.lua", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(aiLua, p => p.EndsWith("H_Extra.lua", StringComparison.OrdinalIgnoreCase));

            List<string> tactics = EmbeddedBundleReader.ListFiles("AureumAI/presets/taticas/");
            Assert.True(tactics.Count >= 5);
            Assert.Contains(tactics, p => p.EndsWith("Placas_Eden_Tactics.lua", StringComparison.OrdinalIgnoreCase));

            string aiHtml = EmbeddedBundleReader.ReadText("AureumAI/ui/index.html");
            Assert.False(string.IsNullOrEmpty(aiHtml));
            Assert.Contains("AureumAI", aiHtml);

            byte[] emblem = EmbeddedBundleReader.ReadBytes("AureumAI/ui/assets/emblem.webp");
            Assert.NotNull(emblem);
            Assert.True(emblem.Length > 100);

            string voterHtml = EmbeddedBundleReader.ReadText("AureumVoter/ui/index.html");
            string voterJs = EmbeddedBundleReader.ReadText("AureumVoter/ui/app.js");
            string voterCss = EmbeddedBundleReader.ReadText("AureumVoter/ui/styles.css");
            Assert.False(string.IsNullOrEmpty(voterHtml));
            Assert.False(string.IsNullOrEmpty(voterJs));
            Assert.False(string.IsNullOrEmpty(voterCss));
            Assert.Contains("AureumVoter", voterHtml);
            Assert.Equal("image/webp", EmbeddedBundleReader.GetMimeType("emblem.webp"));
        }

        [Fact]
        public void AureumAiService_InstallsEngineCreatesBackupAndServesHttpApi()
        {
            string dataDir = Path.Combine(this.tempDir, "ai_data");
            string roDir = Path.Combine(this.tempDir, "AureumRO");
            string userAiDir = Path.Combine(roDir, "AI", "USER_AI");
            Directory.CreateDirectory(userAiDir);

            // Base AzzyAI files absent initially
            AureumAiService svc = new AureumAiService(dataDir, Path.Combine(this.tempDir, "AureumTools.exe"));
            svc.SelectRoFolder(roDir);
            AureumAiStatusSnapshot before = svc.GetStatusSnapshot();
            Assert.False(before.AzzyOk);
            Assert.False(before.Installed);
            Assert.True(before.MissingBase.Count >= 5);

            // Create fake AzzyAI base + custom H_Config.lua
            string[] azzyFiles = new string[] { "AI.lua", "Const_.lua", "AzzyUtil.lua", "Defaults.lua", "H_SkillList.lua" };
            for (int i = 0; i < azzyFiles.Length; i++)
            {
                File.WriteAllText(Path.Combine(userAiDir, azzyFiles[i]), "-- base", Encoding.UTF8);
            }
            File.WriteAllText(Path.Combine(userAiDir, "H_Config.lua"), "-- USER_CUSTOM_CONFIG", Encoding.UTF8);

            // First install preserves existing H_Config.lua and creates backup
            AureumAiInstallResult res1 = svc.InstallEngine(false);
            Assert.True(res1.Ok);
            Assert.True(File.Exists(Path.Combine(userAiDir, "AI_main.lua")));
            Assert.True(File.Exists(Path.Combine(userAiDir, "taticas", "Placas_Eden_Tactics.lua")));
            Assert.False(string.IsNullOrEmpty(res1.BackupDir));
            Assert.True(Directory.Exists(res1.BackupDir));
            Assert.Equal("-- USER_CUSTOM_CONFIG", File.ReadAllText(Path.Combine(userAiDir, "H_Config.lua"), Encoding.UTF8));
            Assert.True(res1.Status.AzzyOk);
            Assert.True(res1.Status.Installed);
            Assert.Equal(AureumAiService.EngineVersion, res1.Status.InstalledEngineVersion);

            // Overwrite install replaces H_Config.lua
            AureumAiInstallResult res2 = svc.InstallEngine(true);
            Assert.True(res2.Ok);
            Assert.NotEqual("-- USER_CUSTOM_CONFIG", File.ReadAllText(Path.Combine(userAiDir, "H_Config.lua"), Encoding.UTF8));

            // HTTP API test
            string baseUrl = svc.EnsureServerStarted();
            try
            {
                using (WebClient wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    string html = wc.DownloadString(baseUrl);
                    Assert.Contains("AureumAI", html);

                    string infoJson = wc.DownloadString(baseUrl + "api/info");
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> info = js.Deserialize<Dictionary<string, object>>(infoJson);
                    Assert.True(Convert.ToBoolean(info["ok"]));
                    Assert.True(Convert.ToBoolean(info["installed"]));

                    wc.Headers[HttpRequestHeader.ContentType] = "text/plain; charset=utf-8";
                    string saveResp = wc.UploadString(baseUrl + "api/save-file?name=H_Config.lua", "POST", "-- SAVED_VIA_HTTP");
                    Assert.Contains("\"ok\":true", saveResp);
                    Assert.Equal("-- SAVED_VIA_HTTP", File.ReadAllText(Path.Combine(userAiDir, "H_Config.lua"), Encoding.UTF8));
                }
            }
            finally
            {
                svc.StopServer();
            }
        }

        [Fact]
        public void VoterConfigAndScheduler_HandleAccountsCooldownsAndTaskXml()
        {
            string cfgPath = Path.Combine(this.tempDir, "voter", "config.json");
            string statusPath = Path.Combine(this.tempDir, "voter", "status_contas.json");

            Dictionary<string, object> cfg = VoterConfig.CreateDefaultConfig();
            cfg["prefixo_usuario"] = "acc";
            cfg["total_numericas"] = 2;
            cfg["senha_padrao"] = "secret123";
            cfg["contas_pausadas"] = new string[] { "acc1" };
            VoterConfig.SaveJsonAtomic(cfgPath, cfg);

            Dictionary<string, object> loaded = VoterConfig.LoadEffectiveConfig(cfgPath);
            List<VoterAccount> active = VoterConfig.BuildAccounts(loaded, false);
            Assert.Equal(2, active.Count);
            Assert.Equal("acc", active[0].Usuario);
            Assert.Equal("acc2", active[1].Usuario);

            // Cooldown & roulette checks
            DateTimeOffset now = new DateTimeOffset(2026, 12, 6, 14, 0, 0, TimeSpan.FromHours(-3));
            Dictionary<string, object> rec = new Dictionary<string, object>();
            rec["roleta"] = true;
            rec["roleta_em"] = "2026-12-06T09:00:00";
            rec["votos_cooldown"] = 2;
            rec["votos_em"] = "2026-12-06T10:00:00";
            Assert.True(VoterConfig.IsRouletteDoneToday(rec, now));

            TimeSpan? rem = VoterConfig.GetRemainingVoteCooldown(rec, now, 11.0, 2);
            Assert.True(rem.HasValue);
            Assert.Equal(7, (int)rem.Value.TotalHours);

            List<int> extracted = VoterConfig.ExtractCooldownSeconds("Site 1: 11:45:10 | Site 2: 02:10:05");
            Assert.Equal(2, extracted.Count);
            Assert.Equal(42310, extracted[0]);
            Assert.Equal(7805, extracted[1]);

            // Scheduler 12h + XML 1.2
            string h1, h2;
            VoterScheduler.Calculate12hTimes("08:30", out h1, out h2);
            Assert.Equal("08:30", h1);
            Assert.Equal("20:30", h2);
            Assert.Throws<ArgumentException>(() => VoterScheduler.Calculate12hTimes("25:99", out h1, out h2));

            string exePath = Path.Combine(this.tempDir, "AureumTools.exe");
            string xml = VoterScheduler.GenerateTaskXml("08:30", exePath, cfgPath, statusPath, new DateTime(2026, 12, 6, 7, 0, 0));
            Assert.Contains("<Task version=\"1.2\"", xml);
            Assert.Contains("2026-12-06T08:30:00", xml);
            Assert.Contains("2026-12-06T20:30:00", xml);
            Assert.Contains("--voter --headless --sem-pausa", xml);
        }

        [Fact]
        public void AureumVoterService_ManagesCrudSettingsAndServesWebUiOverHttp()
        {
            string voterDir = Path.Combine(this.tempDir, "voter_svc");
            string cfgPath = Path.Combine(voterDir, "config.json");
            string statusPath = Path.Combine(voterDir, "status_contas.json");
            string logsDir = Path.Combine(voterDir, "logs");
            string shotsDir = Path.Combine(voterDir, "screenshots");

            AureumVoterService svc = new AureumVoterService(cfgPath, statusPath, logsDir, shotsDir, Path.Combine(this.tempDir, "AureumTools.exe"));
            string baseUrl = svc.EnsureServerStarted(0);
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                using (WebClient wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    string indexHtml = wc.DownloadString(baseUrl);
                    Assert.Contains("AureumVoter", indexHtml);
                    Assert.Contains("/api/accounts", wc.DownloadString(baseUrl + "app.js"));

                    // Add single + batch accounts
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                    string addSingle = wc.UploadString(baseUrl + "api/accounts", "POST", "{\"modo\":\"unica\",\"usuario\":\"teste1\",\"usar_senha_padrao\":true}");
                    Assert.Contains("teste1", addSingle);

                    wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                    string addBatch = wc.UploadString(baseUrl + "api/accounts", "POST", "{\"modo\":\"lote\",\"prefixo\":\"bot\",\"inicio\":1,\"fim\":2,\"incluir_base\":false,\"usar_senha_padrao\":true}");
                    Assert.Contains("bot1", addBatch);
                    Assert.Contains("bot2", addBatch);

                    // Pause account
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                    wc.UploadString(baseUrl + "api/accounts/bot1", "PUT", "{\"pausada\":true}");

                    // Update settings
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                    wc.UploadString(baseUrl + "api/settings", "PUT", "{\"paralelo\":2,\"headless\":true,\"senha_padrao\":\"pass123\"}");

                    string stateRaw = wc.DownloadString(baseUrl + "api/state");
                    Dictionary<string, object> state = js.Deserialize<Dictionary<string, object>>(stateRaw);
                    ArrayList contas = state["contas"] as ArrayList;
                    Assert.NotNull(contas);
                    Assert.Equal(3, contas.Count);

                    // Delete account
                    string delResp = wc.UploadString(baseUrl + "api/accounts/bot2", "DELETE", "");
                    Assert.Contains("\"removida\":true", delResp);
                }
            }
            finally
            {
                svc.StopServer();
            }
        }

        [Fact]
        public void CdpBrowserController_FindsSystemBrowserOrHandlesMissingGracefully()
        {
            string friendlyName;
            string exePath = CdpBrowser.FindBrowserExecutable("auto", out friendlyName);
            if (!string.IsNullOrEmpty(exePath))
            {
                Assert.True(File.Exists(exePath));
                Assert.False(string.IsNullOrEmpty(friendlyName));
            }
            Assert.Throws<ArgumentException>(() => CdpBrowser.FindBrowserExecutable("invalid_browser", out friendlyName));
        }

        [Fact]
        public void AureumForms_AndMultiAccountShell_InstantiateAndSwitchSectionsAndThemes()
        {
            Subject subject = new Subject();
            using (AureumAiForm aiForm = new AureumAiForm(subject))
            using (AureumVoterForm voterForm = new AureumVoterForm(subject))
            using (AureumFarmForm farmForm = new AureumFarmForm(subject))
            {
                aiForm.ApplyCustomThemeStyling();
                voterForm.ApplyCustomThemeStyling();
                farmForm.ApplyCustomThemeStyling();

                Assert.Equal("monitor", farmForm.ActiveSubTab);
                Assert.Equal("memory", farmForm.ActiveSourceMode);
                Assert.Single(farmForm.Controls.Find("btnFarmStartStop", true));
                Assert.Single(farmForm.Controls.Find("btnFarmPauseResume", true));
                Assert.Single(farmForm.Controls.Find("btnFarmReset", true));
                Assert.Single(farmForm.Controls.Find("btnFarmToggleHud", true));
                Assert.Single(farmForm.Controls.Find("btnFarmSettings", true));
                Assert.Empty(farmForm.Controls.Find("btnFarmPreset1080p", true));
                farmForm.SelectSubTab("history");
                Assert.Equal("history", farmForm.ActiveSubTab);
                farmForm.SelectSubTab("monitor");
                Assert.Equal("monitor", farmForm.ActiveSubTab);

                Assert.Empty(voterForm.Controls.Find("btnVoterSubAuto", true));
                Assert.Empty(voterForm.Controls.Find("btnVoterSubManual", true));
                Assert.Single(voterForm.Controls.Find("btnVoterSyncSite", true));
                Assert.Single(voterForm.Controls.Find("btnVoterRemoveAccount", true));
                Assert.Single(voterForm.Controls.Find("btnVoterManualTime", true));
                Assert.Single(voterForm.Controls.Find("btnVoterOpenSite", true));
                Assert.Single(voterForm.Controls.Find("btnVoterToggleSidePanel", true));
                Assert.Single(voterForm.Controls.Find("cardVoterSchedule", true));
                Assert.Single(voterForm.Controls.Find("chkVoteReminder", true));
                Assert.Single(voterForm.Controls.Find("chkVoteSound", true));

                voterForm.Show();
                DataGridView grid = Assert.IsType<DataGridView>(Assert.Single(voterForm.Controls.Find("dgvVoterAccounts", true)));
                Control sideCard = Assert.Single(voterForm.Controls.Find("cardVoterSchedule", true));
                Assert.Equal(ScrollBars.Vertical, grid.ScrollBars);
                Assert.Equal(DataGridViewAutoSizeColumnsMode.Fill, grid.AutoSizeColumnsMode);
                Assert.True(voterForm.IsSidePanelVisible);
                Assert.True(sideCard.Visible);
                Assert.Equal(404, grid.Width);

                voterForm.SetSidePanelVisible(false, false);
                Assert.False(voterForm.IsSidePanelVisible);
                Assert.False(sideCard.Visible);
                Assert.Equal(604, grid.Width);

                voterForm.SetSidePanelVisible(true, false);
                Assert.True(voterForm.IsSidePanelVisible);
                Assert.True(sideCard.Visible);
                Assert.Equal(404, grid.Width);

                LocalizationManager.SetLanguage(LocalizationManager.LANG_EN_US);
                subject.Notify(new _4RTools.Utils.Message(MessageCode.LANGUAGE_CHANGED, LocalizationManager.LANG_EN_US));
                Assert.Contains("AureumRO", aiForm.Controls.Find("lblAureumAiRoFolder", true)[0].Text);
                Assert.Contains("Web Panel", voterForm.Controls.Find("btnVoterOpenWeb", true)[0].Text);
                Assert.Contains("Sync Site", voterForm.Controls.Find("btnVoterSyncSite", true)[0].Text);
                Assert.Contains("Start", farmForm.Controls.Find("btnFarmStartStop", true)[0].Text);
                Assert.Contains("Reading Settings", farmForm.Controls.Find("btnFarmOpenConfig", true)[0].Text);

                farmForm.SetSourceMode("ocr", false);
                Assert.Equal("ocr", farmForm.ActiveSourceMode);
                Assert.Contains("Screen OCR", farmForm.Controls.Find("lblFarmSimpleStatus", true)[0].Text);

                farmForm.SetSourceMode("memory", false);
                Assert.Equal("memory", farmForm.ActiveSourceMode);
            }

            using (MultiAccountShellForm shell = new MultiAccountShellForm())
            {
                Container c = shell.GetAccountContainer(0);
                Assert.NotNull(c);
                Assert.Single(c.Controls.Find("nav_aureum", true));
                Assert.Equal("AureumCollection", c.Controls.Find("nav_aureum", true)[0].Text);
                Assert.Single(c.Controls.Find("nav_aureum_farm", true));
                Assert.Equal("AureumFarm", c.Controls.Find("nav_aureum_farm", true)[0].Text);
                Assert.Single(c.Controls.Find("nav_aureum_ai", true));
                Assert.Single(c.Controls.Find("nav_aureum_voter", true));

                Control sectionHost = Assert.Single(c.Controls.Find("sectionHostPanel", true));
                Assert.True(sectionHost.Controls.Count >= 14);
                foreach (Control child in sectionHost.Controls)
                {
                    if (child is Form)
                    {
                        Assert.True(child.Width >= 616, child.GetType().Name + " width too narrow: " + child.Width);
                        Assert.True(child.Height >= 320, child.GetType().Name + " height too short: " + child.Height);
                    }
                }
            }
        }

        [Fact]
        public void VoterSyncStatusAndManualVote_PreserveExactCooldownsAndCleanPausedAccount()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 12, 6, 14, 0, 0, TimeSpan.FromHours(-3));
            var status = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);

            // Sync with full site cooldown 11h45m (42300s) must NOT get clipped to config cooldown (11.0h)
            VoterEngine.ApplySyncStatusRecord(
                status,
                "acc1",
                true,
                new VoteSiteSyncSnapshot { Cooldowns = 2, HasVoteNow = false, MinCooldownS = 42300 },
                2,
                11.0,
                now);

            Assert.True(VoterConfig.IsRouletteDoneToday(status["acc1"], now));
            TimeSpan? exactRem = VoterConfig.GetRemainingVoteCooldown(status["acc1"], now, 11.0, 2);
            Assert.True(exactRem.HasValue);
            Assert.InRange(exactRem.Value.TotalSeconds, 42295, 42305);

            // Sync when site says vote is available clears cooldowns and pending roulette
            VoterEngine.ApplySyncStatusRecord(
                status,
                "acc1",
                false,
                new VoteSiteSyncSnapshot { Cooldowns = 1, HasVoteNow = true, MinCooldownS = null },
                2,
                11.0,
                now);
            Assert.False(VoterConfig.IsRouletteDoneToday(status["acc1"], now));
            Assert.Null(VoterConfig.GetRemainingVoteCooldown(status["acc1"], now, 11.0, 2));

            // Manual status & RemoveAccount cleanup via AureumVoterService
            string voterDir = Path.Combine(this.tempDir, "voter_sync_manual");
            string cfgPath = Path.Combine(voterDir, "config.json");
            string statusPath = Path.Combine(voterDir, "status_contas.json");
            AureumVoterService svc = new AureumVoterService(
                cfgPath,
                statusPath,
                Path.Combine(voterDir, "logs"),
                Path.Combine(voterDir, "screenshots"),
                Path.Combine(this.tempDir, "AureumTools.exe"));

            var cfgUpd = new Dictionary<string, object>();
            cfgUpd["senha_padrao"] = "secret123";
            svc.UpdateConfig(cfgUpd);

            var acc = new Dictionary<string, object>();
            acc["modo"] = "unica";
            acc["usuario"] = "accTest";
            acc["usar_senha_padrao"] = true;
            svc.AddAccounts(acc);

            svc.SetManualVoteStatus("accTest", DateTimeOffset.Now.AddHours(-2), false);
            Dictionary<string, object> state = svc.GetStatePayload();
            var rows = state["contas"] as List<Dictionary<string, object>>;
            Assert.Single(rows);
            Assert.False(Convert.ToBoolean(rows[0]["votos_disponivel"]));
            Assert.InRange(Convert.ToInt32(rows[0]["votos_restante_s"]), 35000, 36500);

            svc.SetManualVoteStatus("accTest", null, true);
            Dictionary<string, object> stateReset = svc.GetStatePayload();
            var rowsReset = stateReset["contas"] as List<Dictionary<string, object>>;
            Assert.True(Convert.ToBoolean(rowsReset[0]["votos_disponivel"]));
            Assert.Equal(0, Convert.ToInt32(rowsReset[0]["votos_restante_s"]));

            var pauseUpd = new Dictionary<string, object>();
            pauseUpd["pausada"] = true;
            svc.UpdateAccount("accTest", pauseUpd);
            svc.RemoveAccount("accTest");

            Dictionary<string, object> rawAfter = VoterConfig.LoadRawConfig(cfgPath);
            Assert.DoesNotContain("accTest", VoterConfig.GetPausedSet(rawAfter));
        }

        [Fact]
        public void FarmDigitOcr_RecognizesLightDarkAndColonPrefixedZenyNumbers()
        {
            Assert.True(FarmDigitOcr.TryParseZenyText("Zeny: 1,234,567", out long p1));
            Assert.Equal(1234567L, p1);
            Assert.True(FarmDigitOcr.TryParseZenyText("2.5m", out long p2));
            Assert.Equal(2500000L, p2);
            Assert.True(FarmDigitOcr.TryParseZenyText("350k", out long p3));
            Assert.Equal(350000L, p3);

            var cases = new[]
            {
                new { Text = "1,234,567", Expected = 1234567L, Bg = Color.White, Fg = Color.Black },
                new { Text = "850,420", Expected = 850420L, Bg = Color.FromArgb(18, 18, 22), Fg = Color.FromArgb(245, 220, 90) },
                new { Text = "Zeny : 90,005", Expected = 90005L, Bg = Color.FromArgb(245, 240, 225), Fg = Color.Black }
            };

            foreach (var tc in cases)
            {
                using (Bitmap bmp = new Bitmap(160, 26, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    using (Font f = new Font("Tahoma", 11F, FontStyle.Regular, GraphicsUnit.Point))
                    using (Brush br = new SolidBrush(tc.Fg))
                    {
                        g.Clear(tc.Bg);
                        g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                        g.DrawString(tc.Text, f, br, new PointF(4F, 4F));
                    }

                    using (FarmOcrResult res = FarmDigitOcr.RecognizeZeny(bmp, new FarmOcrOptions { AutoThreshold = true }))
                    {
                        Assert.True(res.Success, "Failed OCR on '" + tc.Text + "' -> raw='" + res.RawDigits + "'");
                        Assert.Equal(tc.Expected, res.ParsedZeny);
                        Assert.NotNull(res.PreviewBitmap);
                    }
                }
            }
        }

        [Fact]
        public void FarmSessionTrackerAndStore_ComputeRatesFilterGlitchesAndPersistSessions()
        {
            DateTime t0 = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            FarmSessionTracker tracker = new FarmSessionTracker();
            tracker.Start(t0);

            bool glitch;
            Assert.True(tracker.FeedReading(1000000L, 0.95, t0, out glitch));
            Assert.False(glitch);

            // Normal farm gain after 30 minutes: +1,500,000 z => 3,000,000 z/h
            DateTime t30 = t0.AddMinutes(30);
            Assert.True(tracker.FeedReading(2500000L, 0.92, t30, out glitch));
            Assert.False(glitch);
            Assert.Equal(1500000L, tracker.ZenyGained);
            Assert.InRange(tracker.GetZenyPerHour(t30), 2999000, 3001000);

            // Single-frame OCR spike (+80M jump) is rejected by anti-glitch filter
            Assert.False(tracker.FeedReading(85000000L, 0.72, t30.AddSeconds(2), out glitch));
            Assert.True(glitch);
            Assert.Equal(2500000L, tracker.CurrentZeny);

            // Second consecutive identical reading confirms genuine windfall
            Assert.True(tracker.FeedReading(85000000L, 0.72, t30.AddSeconds(4), out glitch));
            Assert.False(glitch);
            Assert.Equal(85000000L, tracker.CurrentZeny);

            // Extra loot + town auto-pause
            tracker.AddExtraLoot(500000L);
            tracker.SetTownAutoPause(true, t30);
            Assert.True(tracker.IsEffectivelyPaused);
            Assert.Equal(TimeSpan.FromMinutes(30), tracker.GetElapsed(t30.AddMinutes(15)));

            tracker.SetTownAutoPause(false, t30.AddMinutes(15));
            FarmSessionRecord rec = tracker.BuildSessionRecord("OraculoSniper", "geffen_dun01", t30.AddMinutes(15));
            FarmStore.AddSession(rec);

            List<FarmSessionRecord> loaded = FarmStore.LoadSessions();
            Assert.Single(loaded);
            Assert.Equal("OraculoSniper", loaded[0].CharacterName);
            Assert.Equal("geffen_dun01", loaded[0].MapName);
            Assert.Equal(500000L, loaded[0].ExtraLootZeny);

            string csvPath = Path.Combine(this.tempDir, "farm_export.csv");
            FarmStore.ExportSessionsCsv(csvPath, loaded);
            string csv = File.ReadAllText(csvPath, Encoding.UTF8);
            Assert.Contains("OraculoSniper;geffen_dun01;", csv);

            Assert.True(FarmStore.DeleteSession(rec.Id));
            Assert.Empty(FarmStore.LoadSessions());

            // Memory mode: ClientDTO optional zenyAddress/zenyOffset, hex parsers, buffer scanner, and bypassGlitchFilter
            ClientDTO dtoWithZeny = new ClientDTO("AureumRO", "Test", "0x010E2A10", "0x010E2A20", "0x010E2A30", null, "0x010E2A40");
            Assert.Equal("0x010E2A40", dtoWithZeny.zenyAddress);
            Assert.Equal(0x010E2A40, dtoWithZeny.zenyAddressPointer);

            Assert.Equal(-0x3AFC, ClientDTO.TryParseSignedOptionalHex("-0x3AFC"));
            Assert.Equal(0x480, ClientDTO.TryParseSignedOptionalHex("+0x480"));
            Assert.Equal(0, ClientDTO.TryParseSignedOptionalHex("not_hex"));

            Client clientWithOffset = new Client(new ClientDTO("AureumRO", "Test", "0x01138DDC", "0x0113B000", null, "0x480", null, "-0x3AFC"));
            Assert.Equal(0x011352E0, clientWithOffset.CurrentZenyAddress);

            Client clientDefaultOffset = new Client(new ClientDTO("AureumRO", "Test", "0x015FF908", "0x01602568", null, "0x480"));
            Assert.Equal(0x015FF908 + Client.DEFAULT_ZENY_OFFSET, clientDefaultOffset.CurrentZenyAddress);

            Client clientExplicitOverride = new Client(new ClientDTO("AureumRO", "Test", "0x015FF908", "0x01602568", null, "0x480", "0x010E2A40", "-0x3AFC"));
            Assert.Equal(0x010E2A40, clientExplicitOverride.CurrentZenyAddress);

            int parsedHex;
            Assert.True(FarmCaptureConfig.TryParseHexAddress("0x010E2A40", out parsedHex));
            Assert.Equal(0x010E2A40, parsedHex);
            Assert.True(FarmCaptureConfig.TryParseHexAddress("10e2a40", out parsedHex));
            Assert.Equal(0x010E2A40, parsedHex);
            Assert.False(FarmCaptureConfig.TryParseHexAddress("invalid_hex", out parsedHex));

            byte[] scanBuffer = new byte[32];
            byte[] targetBytes = BitConverter.GetBytes(1234567);
            Buffer.BlockCopy(targetBytes, 0, scanBuffer, 4, 4);
            Buffer.BlockCopy(targetBytes, 0, scanBuffer, 20, 4);
            List<int> foundOffsets = Client.ScanBufferForInt32Offsets(scanBuffer, scanBuffer.Length, 1234567);
            Assert.Equal(new List<int> { 4, 20 }, foundOffsets);

            FarmSessionTracker memTracker = new FarmSessionTracker();
            memTracker.Start(t0);
            bool memGlitch;
            Assert.True(memTracker.FeedReading(1000000L, 1.0, t0, out memGlitch, true));
            Assert.False(memGlitch);
            Assert.True(memTracker.FeedReading(85000000L, 1.0, t0.AddSeconds(2), out memGlitch, true));
            Assert.False(memGlitch);
            Assert.Equal(85000000L, memTracker.CurrentZeny);
        }
    }
}

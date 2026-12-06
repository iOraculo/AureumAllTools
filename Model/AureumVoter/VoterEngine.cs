using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace _4RTools.Model.AureumVoter
{
    public sealed class VoterRunOptions
    {
        public bool Headless { get; set; }
        public bool OnlyRoulette { get; set; }
        public bool OnlyVotes { get; set; }
        public bool Force { get; set; }
        public bool SyncOnly { get; set; }
        public int Parallel { get; set; }
        public int MaxAttempts { get; set; }
        public string Browser { get; set; }
        public string ConfigPath { get; set; }
        public string StatusPath { get; set; }
        public string ScreenshotsDir { get; set; }

        public VoterRunOptions()
        {
            this.Parallel = 1;
            this.MaxAttempts = 2;
            this.Browser = "auto";
        }
    }

    public sealed class VoteSiteSyncSnapshot
    {
        public int Cooldowns { get; set; }
        public bool HasVoteNow { get; set; }
        public int? MinCooldownS { get; set; }
    }

    public sealed class VoterRateLimiter
    {
        private readonly int _maxLoginsPerWindow;
        private readonly double _windowSeconds;
        private readonly List<double> _recentLogins = new List<double>();
        private readonly object _lock = new object();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double _blockedUntil;

        public VoterRateLimiter(int maxLoginsPerWindow = 3, double windowSeconds = 65.0)
        {
            _maxLoginsPerWindow = maxLoginsPerWindow;
            _windowSeconds = windowSeconds;
        }

        public async Task WaitIfNeededAsync(string usuario, Action<string, string> log)
        {
            bool warnedBlock = false;
            bool warnedWindow = false;

            while (true)
            {
                double now = _clock.Elapsed.TotalSeconds;
                double waitSeconds = 0.0;
                string reason = null;

                lock (_lock)
                {
                    double remBlock = _blockedUntil - now;
                    if (remBlock > 0)
                    {
                        waitSeconds = remBlock;
                        reason = "block";
                    }
                    else
                    {
                        for (int i = _recentLogins.Count - 1; i >= 0; i--)
                        {
                            if ((now - _recentLogins[i]) >= _windowSeconds)
                            {
                                _recentLogins.RemoveAt(i);
                            }
                        }
                        if (_recentLogins.Count < _maxLoginsPerWindow)
                        {
                            _recentLogins.Add(now);
                            return;
                        }
                        waitSeconds = _windowSeconds - (now - _recentLogins[0]);
                        reason = "window";
                    }
                }

                if (reason == "block" && !warnedBlock && log != null)
                {
                    log("INFO", string.Format(CultureInfo.InvariantCulture,
                        "[{0}] Aguardando {1:0}s de pausa global apos limite de tentativas do site...",
                        usuario, waitSeconds));
                    warnedBlock = true;
                }
                else if (reason == "window" && !warnedWindow && log != null)
                {
                    log("INFO", string.Format(CultureInfo.InvariantCulture,
                        "[{0}] Ritmo seguro de login (max. {1} por minuto): aguardando {2:0}s...",
                        usuario, _maxLoginsPerWindow, waitSeconds));
                    warnedWindow = true;
                }

                int delayMs = (int)(Math.Min(Math.Max(waitSeconds, 0.5), 2.0) * 1000.0);
                await Task.Delay(delayMs).ConfigureAwait(false);
            }
        }

        public void RegisterBlock(double seconds)
        {
            lock (_lock)
            {
                double until = _clock.Elapsed.TotalSeconds + seconds;
                if (until > _blockedUntil)
                {
                    _blockedUntil = until;
                }
                _recentLogins.Clear();
            }
        }
    }

    public static class VoterEngine
    {
        private static readonly Regex RateLimitRegex = new Regex(@"muitas\s+tentativas|too\s+many\s+(attempts|requests)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex FatalLoginRegex = new Regex(@"usu[áa]rio\s+ou\s+senha\s+incorretos|conta\s+banida|banimento\s+tempor[áa]rio", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TempLoginRegex = new Regex(@"sem\s+conex[ãa]o\s+com\s+o\s+servidor|erro\s+no\s+servidor", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WaitMinutesRegex = new Regex(@"aguard[ae]\s+(\d+)\s*minuto", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private const string JsIsVisibleHelper = @"function _isVis(el) {
            if (!el) return false;
            var st = window.getComputedStyle(el);
            if (!st || st.display === 'none' || st.visibility === 'hidden' || st.opacity === '0') return false;
            var r = el.getBoundingClientRect();
            return r.width > 0 && r.height > 0;
        }";

        public static async Task<int> RunCycleAsync(
            List<VoterAccount> accounts,
            Dictionary<string, Dictionary<string, object>> status,
            string statusPath,
            Dictionary<string, object> config,
            VoterRunOptions options,
            Action<string, string> log,
            Action<string> onAccountUpdated = null)
        {
            Stopwatch totalSw = Stopwatch.StartNew();
            SemaphoreSlim statusLock = new SemaphoreSlim(1, 1);
            VoterRateLimiter rateLimiter = new VoterRateLimiter();
            double intervalBetweenAccounts = VoterConfig.GetDouble(config, "intervalo_entre_contas_s", 8.0);
            Dictionary<string, VoterAccountResult> resultsByUser = new Dictionary<string, VoterAccountResult>(StringComparer.Ordinal);

            using (CdpBrowser browser = await CdpBrowser.LaunchAsync(options.Headless, options.Browser, log).ConfigureAwait(false))
            {
                List<VoterAccount> pending = new List<VoterAccount>(accounts);
                int maxAttempts = Math.Max(1, options.MaxAttempts);
                int parallel = Math.Max(1, options.Parallel);

                for (int round = 1; round <= maxAttempts; round++)
                {
                    if (pending.Count == 0) break;

                    if (round > 1)
                    {
                        double waitRound = Math.Max(10.0, intervalBetweenAccounts);
                        string[] names = new string[pending.Count];
                        for (int i = 0; i < pending.Count; i++) names[i] = pending[i].Usuario;
                        if (log != null)
                        {
                            log("INFO", string.Format(CultureInfo.InvariantCulture,
                                "\n=== Rodada de retentativa {0}/{1} para {2} conta(s): {3} (aguardando {4:0}s) ===",
                                round, maxAttempts, pending.Count, string.Join(", ", names), waitRound));
                        }
                        await Task.Delay((int)(waitRound * 1000.0)).ConfigureAwait(false);
                    }

                    SemaphoreSlim sem = new SemaphoreSlim(parallel, parallel);
                    int totalRound = pending.Count;
                    List<Task<VoterAccountResult>> tasks = new List<Task<VoterAccountResult>>();

                    for (int idx = 0; idx < pending.Count; idx++)
                    {
                        int capturedIdx = idx;
                        VoterAccount capturedAcc = pending[idx];
                        int capturedRound = round;
                        tasks.Add(Task.Run(async delegate()
                        {
                            await sem.WaitAsync().ConfigureAwait(false);
                            try
                            {
                                VoterAccountResult res = await ProcessAccountAsync(
                                    browser,
                                    capturedAcc,
                                    status,
                                    statusPath,
                                    statusLock,
                                    config,
                                    options,
                                    log,
                                    capturedRound,
                                    rateLimiter,
                                    onAccountUpdated).ConfigureAwait(false);

                                if (res.Status != "PULADA" && intervalBetweenAccounts > 0 && capturedIdx < totalRound - 1)
                                {
                                    if (log != null)
                                    {
                                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                                            "Aguardando {0:0}s antes da proxima conta para evitar bloqueio do site...",
                                            intervalBetweenAccounts));
                                    }
                                    await Task.Delay((int)(intervalBetweenAccounts * 1000.0)).ConfigureAwait(false);
                                }
                                return res;
                            }
                            finally
                            {
                                sem.Release();
                            }
                        }));
                    }

                    VoterAccountResult[] roundResults = await Task.WhenAll(tasks).ConfigureAwait(false);
                    sem.Dispose();

                    Dictionary<string, VoterAccount> map = new Dictionary<string, VoterAccount>(StringComparer.Ordinal);
                    for (int i = 0; i < pending.Count; i++) map[pending[i].Usuario] = pending[i];

                    List<VoterAccount> nextPending = new List<VoterAccount>();
                    for (int i = 0; i < roundResults.Length; i++)
                    {
                        VoterAccountResult r = roundResults[i];
                        resultsByUser[r.Usuario] = r;
                        if (r.Status == "ERRO" || r.Status == "PARCIAL")
                        {
                            VoterAccount retryAcc;
                            if (map.TryGetValue(r.Usuario, out retryAcc))
                            {
                                nextPending.Add(retryAcc);
                            }
                        }
                    }
                    pending = nextPending;
                }
            }

            statusLock.Dispose();

            double durationSeconds = totalSw.Elapsed.TotalSeconds;
            List<VoterAccountResult> ordered = new List<VoterAccountResult>();
            for (int i = 0; i < accounts.Count; i++)
            {
                VoterAccountResult r;
                if (resultsByUser.TryGetValue(accounts[i].Usuario, out r))
                {
                    ordered.Add(r);
                }
            }

            PrintSummary(ordered, durationSeconds, log);
            if (!options.SyncOnly)
            {
                await SendDiscordWebhookAsync(config, ordered, durationSeconds, log).ConfigureAwait(false);
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].Status == "ERRO" || ordered[i].Status == "PARCIAL")
                {
                    return 1;
                }
            }
            return 0;
        }

        private static async Task<VoterAccountResult> ProcessAccountAsync(
            CdpBrowser browser,
            VoterAccount account,
            Dictionary<string, Dictionary<string, object>> status,
            string statusPath,
            SemaphoreSlim statusLock,
            Dictionary<string, object> config,
            VoterRunOptions options,
            Action<string, string> log,
            int attemptNum,
            VoterRateLimiter rateLimiter,
            Action<string> onAccountUpdated = null)
        {
            DateTimeOffset now = VoterConfig.GetNow(config);
            double cooldownH = VoterConfig.GetDouble(config, "cooldown_votos_horas", 11.0);
            int expectedVotes = VoterConfig.GetInt(config, "votos_esperados", 2);
            double shortCooldownWait = VoterConfig.GetDouble(config, "espera_max_cooldown_curto_s", 180.0);

            if (options.SyncOnly)
            {
                return await SyncAccountOnSiteAsync(
                    browser,
                    account,
                    status,
                    statusPath,
                    statusLock,
                    config,
                    options,
                    log,
                    attemptNum,
                    rateLimiter,
                    cooldownH,
                    expectedVotes,
                    onAccountUpdated).ConfigureAwait(false);
            }

            Dictionary<string, object> currentRec = null;
            await statusLock.WaitAsync().ConfigureAwait(false);
            try
            {
                status.TryGetValue(account.Usuario, out currentRec);
            }
            finally
            {
                statusLock.Release();
            }

            bool needsRoulette = !options.OnlyVotes && (options.Force || !VoterConfig.IsRouletteDoneToday(currentRec, now));
            TimeSpan? remVotes = VoterConfig.GetRemainingVoteCooldown(currentRec, now, cooldownH, expectedVotes);
            bool votesReadyOrImminent = !remVotes.HasValue || (shortCooldownWait > 0 && remVotes.Value.TotalSeconds <= shortCooldownWait);
            bool needsVotes = !options.OnlyRoulette && (options.Force || votesReadyOrImminent);

            if (!needsRoulette && !needsVotes)
            {
                string skipDetail = "Ja concluida neste turno";
                if (remVotes.HasValue)
                {
                    string hms = VoterConfig.FormatSecondsHms((int)remVotes.Value.TotalSeconds);
                    if (log != null)
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Pulando: roleta de hoje concluida e proximo voto em {1}.",
                            account.Usuario, hms));
                    }
                    skipDetail = "Proximo voto em " + hms;
                }
                else if (log != null)
                {
                    log("INFO", "[" + account.Usuario + "] Pulando: roleta de hoje e cooldown de votos ja concluidos.");
                }

                VoterAccountResult skipRes = new VoterAccountResult();
                skipRes.Usuario = account.Usuario;
                skipRes.Status = "PULADA";
                skipRes.RoletaOk = true;
                skipRes.VotosOk = true;
                skipRes.RoletaIgnorada = options.OnlyVotes;
                skipRes.VotosIgnorados = options.OnlyRoulette;
                skipRes.Tentativas = 0;
                skipRes.Detalhe = skipDetail;
                return skipRes;
            }

            if (log != null)
            {
                log("INFO", string.Format(CultureInfo.InvariantCulture,
                    "--- [{0}] Iniciando (tentativa {1}) | Roleta: {2} | Votos: {3} ---",
                    account.Usuario,
                    attemptNum,
                    options.OnlyVotes ? "Ignorada" : (needsRoulette ? "Fazer" : "OK"),
                    options.OnlyRoulette ? "Ignorados" : (needsVotes ? "Fazer" : "OK")));
            }

            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            bool optimizeHeadless = VoterConfig.GetBool(config, "otimizar_headless", true);
            CdpPage page = await browser.CreateIsolatedPageAsync(options.Headless, optimizeHeadless, timeoutMs).ConfigureAwait(false);

            bool rouletteOk = !needsRoulette;
            bool votesOk = !needsVotes;
            VoteActionResult voteRes = null;
            List<string> errors = new List<string>();
            VoterAccountResult resultToReturn = null;

            string loginErrMsg = null;
            try
            {
                await LoginAsync(page, account, config, log, rateLimiter).ConfigureAwait(false);
            }
            catch (Exception exLogin)
            {
                loginErrMsg = exLogin.Message;
            }

            if (loginErrMsg != null)
            {
                if (log != null) log("ERROR", "[" + account.Usuario + "] Erro no login: " + loginErrMsg);
                await SaveErrorScreenshotAsync(page, options.ScreenshotsDir, account.Usuario, "login", log).ConfigureAwait(false);
                resultToReturn = new VoterAccountResult();
                resultToReturn.Usuario = account.Usuario;
                resultToReturn.Status = "ERRO";
                resultToReturn.RoletaOk = rouletteOk;
                resultToReturn.VotosOk = votesOk;
                resultToReturn.RoletaIgnorada = options.OnlyVotes;
                resultToReturn.VotosIgnorados = options.OnlyRoulette;
                resultToReturn.Tentativas = attemptNum;
                resultToReturn.Detalhe = "Login: " + loginErrMsg;
            }
            else
            {
                if (needsRoulette)
                {
                    string rouletteErrMsg = null;
                    try
                    {
                        rouletteOk = await RunRouletteAsync(page, account.Usuario, config, log).ConfigureAwait(false);
                        if (rouletteOk)
                        {
                            await UpdateStatusRecordAsync(
                                status, statusPath, statusLock, account.Usuario,
                                true, null, null, null, null,
                                VoterConfig.GetNow(config)).ConfigureAwait(false);
                            if (onAccountUpdated != null) onAccountUpdated(account.Usuario);
                        }
                    }
                    catch (Exception exRoulette)
                    {
                        rouletteErrMsg = exRoulette.Message;
                    }

                    if (rouletteErrMsg != null)
                    {
                        if (log != null) log("ERROR", "[" + account.Usuario + "] Erro na roleta: " + rouletteErrMsg);
                        await SaveErrorScreenshotAsync(page, options.ScreenshotsDir, account.Usuario, "roleta", log).ConfigureAwait(false);
                        errors.Add("Roleta: " + rouletteErrMsg);
                    }
                }

                if (needsVotes)
                {
                    string voteErrMsg = null;
                    try
                    {
                        voteRes = await RunVotingAsync(browser, page, account.Usuario, config, log).ConfigureAwait(false);
                        votesOk = voteRes.Ok;
                        if (votesOk)
                        {
                            await UpdateStatusRecordAsync(
                                status, statusPath, statusLock, account.Usuario,
                                null, true, voteRes.Cooldowns, voteRes.MenorCooldownS, cooldownH,
                                VoterConfig.GetNow(config)).ConfigureAwait(false);
                            if (onAccountUpdated != null) onAccountUpdated(account.Usuario);
                        }
                        else
                        {
                            await SaveErrorScreenshotAsync(page, options.ScreenshotsDir, account.Usuario, "votos", log).ConfigureAwait(false);
                            errors.Add(string.Format(CultureInfo.InvariantCulture,
                                "Votos incompletos ({0}/{1} cooldowns)", voteRes.Cooldowns, expectedVotes));
                        }
                    }
                    catch (Exception exVote)
                    {
                        voteErrMsg = exVote.Message;
                    }

                    if (voteErrMsg != null)
                    {
                        if (log != null) log("ERROR", "[" + account.Usuario + "] Erro na votacao: " + voteErrMsg);
                        await SaveErrorScreenshotAsync(page, options.ScreenshotsDir, account.Usuario, "votos", log).ConfigureAwait(false);
                        errors.Add("Votos: " + voteErrMsg);
                    }
                }

                if (rouletteOk && votesOk)
                {
                    string detailOk = "Concluida";
                    if (needsVotes && voteRes != null)
                    {
                        if (voteRes.Cliques == 0 && voteRes.MenorCooldownS.HasValue)
                        {
                            detailOk = "Ja em cooldown no site (" + VoterConfig.FormatSecondsHms(voteRes.MenorCooldownS.Value) + ")";
                        }
                        else if (voteRes.MenorCooldownS.HasValue && voteRes.MenorCooldownS.Value < (cooldownH * 3600.0 - 60.0))
                        {
                            detailOk = "Concluida (proximo voto em " + VoterConfig.FormatSecondsHms(voteRes.MenorCooldownS.Value) + ")";
                        }
                    }
                    if (log != null) log("INFO", "[" + account.Usuario + "] Conta concluida e salva com sucesso!");

                    resultToReturn = new VoterAccountResult();
                    resultToReturn.Usuario = account.Usuario;
                    resultToReturn.Status = "OK";
                    resultToReturn.RoletaOk = true;
                    resultToReturn.VotosOk = true;
                    resultToReturn.RoletaIgnorada = options.OnlyVotes;
                    resultToReturn.VotosIgnorados = options.OnlyRoulette;
                    resultToReturn.Tentativas = attemptNum;
                    resultToReturn.Detalhe = detailOk;
                }
                else
                {
                    bool anySuccess = (needsRoulette && rouletteOk) || (needsVotes && votesOk);
                    resultToReturn = new VoterAccountResult();
                    resultToReturn.Usuario = account.Usuario;
                    resultToReturn.Status = anySuccess ? "PARCIAL" : "ERRO";
                    resultToReturn.RoletaOk = rouletteOk;
                    resultToReturn.VotosOk = votesOk;
                    resultToReturn.RoletaIgnorada = options.OnlyVotes;
                    resultToReturn.VotosIgnorados = options.OnlyRoulette;
                    resultToReturn.Tentativas = attemptNum;
                    resultToReturn.Detalhe = errors.Count > 0 ? string.Join(" | ", errors.ToArray()) : "Pendencia nao confirmada";
                }
            }

            await browser.CloseExtraTargetsAsync(page.BrowserContextId, page.TargetId).ConfigureAwait(false);
            await browser.DisposeBrowserContextAsync(page.BrowserContextId).ConfigureAwait(false);
            return resultToReturn;
        }

        private static async Task<VoterAccountResult> SyncAccountOnSiteAsync(
            CdpBrowser browser,
            VoterAccount account,
            Dictionary<string, Dictionary<string, object>> status,
            string statusPath,
            SemaphoreSlim statusLock,
            Dictionary<string, object> config,
            VoterRunOptions options,
            Action<string, string> log,
            int attemptNum,
            VoterRateLimiter rateLimiter,
            double cooldownH,
            int expectedVotes,
            Action<string> onAccountUpdated)
        {
            if (log != null)
            {
                log("INFO", string.Format(CultureInfo.InvariantCulture,
                    "--- [{0}] Sincronizando estado no site (tentativa {1}) ---",
                    account.Usuario, attemptNum));
            }

            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            bool optimizeHeadless = VoterConfig.GetBool(config, "otimizar_headless", true);
            CdpPage page = await browser.CreateIsolatedPageAsync(options.Headless, optimizeHeadless, timeoutMs).ConfigureAwait(false);

            VoterAccountResult res = new VoterAccountResult();
            res.Usuario = account.Usuario;
            res.Tentativas = attemptNum;

            string errMsg = null;
            bool rouletteDoneToday = false;
            VoteSiteSyncSnapshot voteSync = null;

            try
            {
                await LoginAsync(page, account, config, log, rateLimiter).ConfigureAwait(false);
                rouletteDoneToday = await SyncRouletteStatusAsync(page, account.Usuario, config, log).ConfigureAwait(false);
                voteSync = await SyncVotingStatusAsync(page, account.Usuario, config, log).ConfigureAwait(false);

                await statusLock.WaitAsync().ConfigureAwait(false);
                try
                {
                    ApplySyncStatusRecord(
                        status,
                        account.Usuario,
                        rouletteDoneToday,
                        voteSync,
                        expectedVotes,
                        cooldownH,
                        VoterConfig.GetNow(config));
                    VoterConfig.SaveStatusAtomic(statusPath, status);
                }
                finally
                {
                    statusLock.Release();
                }

                if (onAccountUpdated != null) onAccountUpdated(account.Usuario);

                string vDetail = (!voteSync.HasVoteNow && voteSync.Cooldowns >= expectedVotes && voteSync.MinCooldownS.HasValue)
                    ? VoterConfig.FormatSecondsHms(voteSync.MinCooldownS.Value)
                    : "Disponivel";

                res.Status = "OK";
                res.RoletaOk = true;
                res.VotosOk = true;
                res.Detalhe = string.Format(CultureInfo.InvariantCulture,
                    "Sincronizado | Roleta: {0} | Votos: {1}",
                    rouletteDoneToday ? "Feita" : "Pendente",
                    vDetail);

                if (log != null) log("INFO", "[" + account.Usuario + "] " + res.Detalhe);
            }
            catch (Exception exSync)
            {
                errMsg = exSync.Message;
            }

            if (errMsg != null)
            {
                if (log != null) log("ERROR", "[" + account.Usuario + "] Erro ao sincronizar: " + errMsg);
                await SaveErrorScreenshotAsync(page, options.ScreenshotsDir, account.Usuario, "sync", log).ConfigureAwait(false);
                res.Status = "ERRO";
                res.RoletaOk = false;
                res.VotosOk = false;
                res.Detalhe = "Sync: " + errMsg;
            }

            await browser.CloseExtraTargetsAsync(page.BrowserContextId, page.TargetId).ConfigureAwait(false);
            await browser.DisposeBrowserContextAsync(page.BrowserContextId).ConfigureAwait(false);
            return res;
        }

        private static async Task<bool> SyncRouletteStatusAsync(
            CdpPage page,
            string usuario,
            Dictionary<string, object> config,
            Action<string, string> log)
        {
            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            string urlBase = VoterConfig.GetString(config, "url_base", "https://aureumro.com").TrimEnd('/');
            string urlRoleta = urlBase + "/roleta/";

            await page.NavigateAsync(urlRoleta, timeoutMs).ConfigureAwait(false);
            await page.WaitForJsConditionAsync(
                "(function(){" + JsIsVisibleHelper + " return _isVis(document.querySelector('#state-rou')); })()",
                timeoutMs,
                250).ConfigureAwait(false);
            await Task.Delay(800).ConfigureAwait(false);

            object canSpinObj = await page.EvaluateRawAsync(
                "(function(){" + JsIsVisibleHelper + " var b = document.querySelector('#btn-spin'); return Boolean(b && _isVis(b) && !b.disabled); })()",
                5000).ConfigureAwait(false);
            bool canSpin = canSpinObj is bool && (bool)canSpinObj;
            bool done = !canSpin;
            if (log != null) log("INFO", "[" + usuario + "] Roleta no site: " + (done ? "Feita hoje" : "Pendente"));
            return done;
        }

        private static async Task<VoteSiteSyncSnapshot> SyncVotingStatusAsync(
            CdpPage page,
            string usuario,
            Dictionary<string, object> config,
            Action<string, string> log)
        {
            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            int expectedVotes = VoterConfig.GetInt(config, "votos_esperados", 2);
            string urlBase = VoterConfig.GetString(config, "url_base", "https://aureumro.com").TrimEnd('/');
            string urlVotar = urlBase + "/votar/";

            await page.NavigateAsync(urlVotar, timeoutMs).ConfigureAwait(false);
            await page.WaitForDomContentLoadedAsync(timeoutMs).ConfigureAwait(false);
            await page.WaitForLoadCompleteAsync(8000).ConfigureAwait(false);
            try
            {
                string jsCardsReady = @"(function(){
                    var t = (document.body ? document.body.innerText : '').toUpperCase();
                    var votar = (t.match(/VOTAR\s+AGORA/g) || []).length;
                    var cd = (t.match(/AGUARDANDO\s+COOLDOWN/g) || []).length;
                    var andam = (t.match(/AGUARDANDO\s+VOTA[ÇC][ÃA]O|VOTO\s+CONTABILIZADO/g) || []).length;
                    return (votar + cd + andam) >= " + expectedVotes.ToString(CultureInfo.InvariantCulture) + @";
                })()";
                await page.WaitForJsConditionAsync(jsCardsReady, 10000, 300).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
            }
            await Task.Delay(1200).ConfigureAwait(false);

            string bodyUpper = (await page.GetBodyTextAsync().ConfigureAwait(false)).ToUpperInvariant();
            int cooldownsOnScreen = CountSubstring(bodyUpper, "AGUARDANDO COOLDOWN");
            bool hasVoteNow = bodyUpper.Contains("VOTAR AGORA");
            List<int> timers = VoterConfig.ExtractCooldownSeconds(bodyUpper);
            int? minCd = null;
            if (timers.Count > 0)
            {
                int m = timers[0];
                for (int i = 1; i < timers.Count; i++) if (timers[i] < m) m = timers[i];
                minCd = m;
            }

            if (log != null)
            {
                log("INFO", string.Format(CultureInfo.InvariantCulture,
                    "[{0}] Votos no site: cooldowns={1}/{2}, votarAgora={3}, menor={4}",
                    usuario, cooldownsOnScreen, expectedVotes, hasVoteNow, minCd.HasValue ? VoterConfig.FormatSecondsHms(minCd.Value) : "-"));
            }

            return new VoteSiteSyncSnapshot
            {
                Cooldowns = cooldownsOnScreen,
                HasVoteNow = hasVoteNow,
                MinCooldownS = minCd
            };
        }

        public static void ApplySyncStatusRecord(
            Dictionary<string, Dictionary<string, object>> status,
            string usuario,
            bool rouletteDoneToday,
            VoteSiteSyncSnapshot voteSync,
            int expectedVotes,
            double cooldownVotosHoras,
            DateTimeOffset now)
        {
            if (status == null || string.IsNullOrEmpty(usuario)) return;
            VoteSiteSyncSnapshot sync = voteSync ?? new VoteSiteSyncSnapshot();
            string nowIso = now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

            Dictionary<string, object> existing;
            Dictionary<string, object> reg = status.TryGetValue(usuario, out existing) && existing != null
                ? new Dictionary<string, object>(existing, StringComparer.Ordinal)
                : new Dictionary<string, object>(StringComparer.Ordinal);

            if (rouletteDoneToday)
            {
                reg["roleta"] = true;
                if (!VoterConfig.IsRouletteDoneToday(reg, now))
                {
                    reg["roleta_em"] = nowIso;
                }
            }
            else
            {
                reg["roleta"] = false;
                reg.Remove("roleta_em");
            }

            bool allOnCooldown = !sync.HasVoteNow && sync.Cooldowns >= expectedVotes;
            if (allOnCooldown)
            {
                reg["votos_cooldown"] = sync.Cooldowns;
                DateTimeOffset nextDt = (sync.MinCooldownS.HasValue && sync.MinCooldownS.Value > 0)
                    ? now.AddSeconds(sync.MinCooldownS.Value)
                    : now.AddHours(cooldownVotosHoras);
                reg["votos_proximo_em"] = nextDt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                reg["votos_em"] = nextDt.AddHours(-cooldownVotosHoras).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            }
            else
            {
                reg["votos_cooldown"] = sync.Cooldowns;
                reg.Remove("votos_em");
                reg.Remove("votos_proximo_em");
            }

            if (rouletteDoneToday && allOnCooldown)
            {
                reg["concluida_em"] = nowIso;
            }

            status[usuario] = reg;
        }

        private static async Task LoginAsync(
            CdpPage page,
            VoterAccount account,
            Dictionary<string, object> config,
            Action<string, string> log,
            VoterRateLimiter rateLimiter)
        {
            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            double waitRateLimit = VoterConfig.GetDouble(config, "espera_rate_limit_s", 65.0);
            const int maxRateLimitRetries = 2;

            string urlBase = VoterConfig.GetString(config, "url_base", "https://aureumro.com").TrimEnd('/');
            string urlLogin = urlBase.EndsWith("/entrar", StringComparison.OrdinalIgnoreCase)
                ? urlBase
                : (urlBase + "/entrar/");

            for (int rlAttempt = 0; rlAttempt <= maxRateLimitRetries; rlAttempt++)
            {
                if (rateLimiter != null)
                {
                    await rateLimiter.WaitIfNeededAsync(account.Usuario, log).ConfigureAwait(false);
                }

                if (rlAttempt == 0)
                {
                    int? statusHttp = await page.NavigateAsync(urlLogin, timeoutMs).ConfigureAwait(false);
                    if (statusHttp.HasValue && statusHttp.Value >= 400 && !string.Equals(urlLogin, urlBase, StringComparison.OrdinalIgnoreCase))
                    {
                        await page.NavigateAsync(urlBase, timeoutMs).ConfigureAwait(false);
                    }
                }

                string jsWaitInitial = "(function(){" + JsIsVisibleHelper + @"
                    var pw = document.querySelector(""input[type='password']"");
                    if (_isVis(pw)) return true;
                    var els = document.querySelectorAll('a, button');
                    for (var i = 0; i < els.length; i++) {
                        if (_isVis(els[i]) && (els[i].innerText || '').toLowerCase().indexOf('entrar') >= 0) return true;
                    }
                    return false;
                })()";
                await page.WaitForJsConditionAsync(jsWaitInitial, timeoutMs, 250).ConfigureAwait(false);

                object pwVisibleObj = await page.EvaluateRawAsync("(function(){" + JsIsVisibleHelper + " return _isVis(document.querySelector(\"input[type='password']\")); })()", 5000).ConfigureAwait(false);
                bool pwVisible = pwVisibleObj is bool && (bool)pwVisibleObj;
                if (!pwVisible)
                {
                    string jsFindTopEntrar = "(function(){" + JsIsVisibleHelper + @"
                        var els = document.querySelectorAll('a, button');
                        for (var i = 0; i < els.length; i++) {
                            if (_isVis(els[i]) && (els[i].innerText || '').toLowerCase().indexOf('entrar') >= 0) return els[i];
                        }
                        return null;
                    })()";
                    await page.TrustedClickByJsAsync(jsFindTopEntrar).ConfigureAwait(false);
                    await page.WaitForJsConditionAsync("(function(){" + JsIsVisibleHelper + " return _isVis(document.querySelector(\"input[type='password']\")); })()", timeoutMs, 200).ConfigureAwait(false);
                }

                string jsFindUserInput = "(function(){" + JsIsVisibleHelper + @"
                    var els = document.querySelectorAll(""input[type='text'], input:not([type])"");
                    for (var i = 0; i < els.length; i++) {
                        if (_isVis(els[i])) return els[i];
                    }
                    return null;
                })()";
                await page.WaitForJsConditionAsync("Boolean(" + jsFindUserInput + ")", timeoutMs, 200).ConfigureAwait(false);
                await page.SetInputValueAsync(jsFindUserInput, account.Usuario).ConfigureAwait(false);
                await page.SetInputValueAsync("document.querySelector(\"input[type='password']\")", account.Senha).ConfigureAwait(false);
                await Task.Delay(600).ConfigureAwait(false);

                string jsFindSubmit = @"(function(){
                    var els = document.querySelectorAll(""button[type='submit'], button"");
                    var candidate = null;
                    for (var i = 0; i < els.length; i++) {
                        var el = els[i];
                        var t = (el.getAttribute('type') || '').toLowerCase();
                        var txt = (el.innerText || '').toUpperCase();
                        if (t === 'submit' || txt.indexOf('ENTRAR') >= 0) {
                            candidate = el;
                        }
                    }
                    return candidate;
                })()";
                await page.TrustedClickByJsAsync(jsFindSubmit).ConfigureAwait(false);

                Stopwatch sw = Stopwatch.StartNew();
                bool rateLimited = false;
                bool loggedIn = false;

                while (sw.ElapsedMilliseconds < timeoutMs)
                {
                    object visCheck = await page.EvaluateRawAsync("(function(){" + JsIsVisibleHelper + " return _isVis(document.querySelector(\"input[type='password']\")); })()", 5000).ConfigureAwait(false);
                    if (!(visCheck is bool && (bool)visCheck))
                    {
                        loggedIn = true;
                        break;
                    }

                    string screenText = string.Empty;
                    try { screenText = await page.GetBodyTextAsync().ConfigureAwait(false); } catch { }

                    if (RateLimitRegex.IsMatch(screenText))
                    {
                        double waitS = waitRateLimit;
                        Match mMin = WaitMinutesRegex.Match(screenText);
                        if (mMin.Success)
                        {
                            int mins = int.Parse(mMin.Groups[1].Value, CultureInfo.InvariantCulture);
                            waitS = Math.Max(waitS, mins * 60.0 + 5.0);
                        }

                        if (rlAttempt >= maxRateLimitRetries)
                        {
                            throw new InvalidOperationException("Limite de tentativas no login persistiu mesmo apos aguardar.");
                        }

                        if (log != null)
                        {
                            log("WARNING", string.Format(CultureInfo.InvariantCulture,
                                "[{0}] Site exibiu 'Muitas tentativas'. Aguardando {1:0}s antes de tentar novamente...",
                                account.Usuario, waitS));
                        }
                        if (rateLimiter != null)
                        {
                            rateLimiter.RegisterBlock(waitS);
                        }
                        await Task.Delay((int)(waitS * 1000.0)).ConfigureAwait(false);
                        rateLimited = true;
                        break;
                    }

                    Match mFatal = FatalLoginRegex.Match(screenText);
                    if (mFatal.Success)
                    {
                        throw new InvalidOperationException("Site recusou login: " + mFatal.Value + ".");
                    }

                    Match mTemp = TempLoginRegex.Match(screenText);
                    if (mTemp.Success)
                    {
                        throw new InvalidOperationException("Erro temporario no site: " + mTemp.Value + ".");
                    }

                    await Task.Delay(500).ConfigureAwait(false);
                }

                if (loggedIn)
                {
                    await page.WaitForLoadCompleteAsync(5000).ConfigureAwait(false);
                    if (log != null) log("INFO", "[" + account.Usuario + "] Login confirmado.");
                    return;
                }

                if (rateLimited)
                {
                    continue;
                }

                throw new InvalidOperationException("Falha no login (formulario continuou aberto; verifique usuario/senha ou conexao).");
            }
        }

        private static async Task<bool> RunRouletteAsync(
            CdpPage page,
            string usuario,
            Dictionary<string, object> config,
            Action<string, string> log)
        {
            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            string urlBase = VoterConfig.GetString(config, "url_base", "https://aureumro.com").TrimEnd('/');
            string urlRoleta = urlBase + "/roleta/";

            string curUrl = (await page.GetUrlAsync().ConfigureAwait(false)).ToLowerInvariant();
            if (!curUrl.Contains("/roleta"))
            {
                await page.NavigateAsync(urlRoleta, timeoutMs).ConfigureAwait(false);
            }

            await page.WaitForJsConditionAsync(
                "(function(){" + JsIsVisibleHelper + " return _isVis(document.querySelector('#state-rou')); })()",
                timeoutMs,
                250).ConfigureAwait(false);
            await Task.Delay(1000).ConfigureAwait(false);

            object canSpinObj = await page.EvaluateRawAsync(
                "(function(){" + JsIsVisibleHelper + " var b = document.querySelector('#btn-spin'); return Boolean(b && _isVis(b) && !b.disabled); })()",
                5000).ConfigureAwait(false);
            bool canSpin = canSpinObj is bool && (bool)canSpinObj;

            if (canSpin)
            {
                await Task.Delay(400).ConfigureAwait(false);
                await page.TrustedClickByJsAsync("document.querySelector('#btn-spin')").ConfigureAwait(false);
                if (log != null) log("INFO", "[" + usuario + "] Roleta girada com sucesso!");
                await Task.Delay(4000).ConfigureAwait(false);
                return true;
            }

            if (log != null) log("INFO", "[" + usuario + "] Roleta ja estava girada hoje.");
            return true;
        }

        private static bool IsVoteInProgress(string upperText)
        {
            return upperText.Contains("AGUARDANDO VOTAÇÃO")
                || upperText.Contains("AGUARDANDO VOTACAO")
                || upperText.Contains("VOTO CONTABILIZADO");
        }

        private static int CountSubstring(string text, string pattern)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(pattern)) return 0;
            int count = 0;
            int idx = 0;
            while ((idx = text.IndexOf(pattern, idx, StringComparison.Ordinal)) >= 0)
            {
                count++;
                idx += pattern.Length;
            }
            return count;
        }

        private static async Task<VoteActionResult> RunVotingAsync(
            CdpBrowser browser,
            CdpPage page,
            string usuario,
            Dictionary<string, object> config,
            Action<string, string> log)
        {
            int timeoutMs = VoterConfig.GetInt(config, "timeout_ms", 15000);
            int expectedVotes = VoterConfig.GetInt(config, "votos_esperados", 2);
            double confirmWaitS = VoterConfig.GetDouble(config, "espera_confirmacao_voto_s", 4.0);
            double confirmTimeoutS = VoterConfig.GetDouble(config, "timeout_confirmacao_voto_s", 60.0);
            double shortCooldownMaxS = VoterConfig.GetDouble(config, "espera_max_cooldown_curto_s", 180.0);

            Func<Task> waitCardsAsync = async delegate()
            {
                await page.WaitForDomContentLoadedAsync(timeoutMs).ConfigureAwait(false);
                await page.WaitForLoadCompleteAsync(8000).ConfigureAwait(false);
                try
                {
                    string jsCardsReady = @"(function(){
                        var t = (document.body ? document.body.innerText : '').toUpperCase();
                        var votar = (t.match(/VOTAR\s+AGORA/g) || []).length;
                        var cd = (t.match(/AGUARDANDO\s+COOLDOWN/g) || []).length;
                        var andam = (t.match(/AGUARDANDO\s+VOTA[ÇC][ÃA]O|VOTO\s+CONTABILIZADO/g) || []).length;
                        return (votar + cd + andam) >= " + expectedVotes.ToString(CultureInfo.InvariantCulture) + @";
                    })()";
                    await page.WaitForJsConditionAsync(jsCardsReady, 10000, 300).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                }
                await Task.Delay(1500).ConfigureAwait(false);
                await page.ScrollByAsync(400).ConfigureAwait(false);
                await Task.Delay(800).ConfigureAwait(false);
            };

            string urlBase = VoterConfig.GetString(config, "url_base", "https://aureumro.com").TrimEnd('/');
            string urlVotar = urlBase + "/votar/";
            string curUrl = (await page.GetUrlAsync().ConfigureAwait(false)).ToLowerInvariant();
            if (!curUrl.Contains("/votar"))
            {
                await page.NavigateAsync(urlVotar, timeoutMs).ConfigureAwait(false);
            }
            await waitCardsAsync().ConfigureAwait(false);

            int maxClicks = Math.Max(4, expectedVotes * 2);
            int clicks = 0;

            Func<Task<int>> clickAvailableVotesAsync = async delegate()
            {
                int clicksBefore = clicks;
                while (clicks < maxClicks)
                {
                    await page.BringToFrontAsync().ConfigureAwait(false);
                    string jsFindVoteBtn = "(function(){" + JsIsVisibleHelper + @"
                        var els = document.querySelectorAll('button, a');
                        for (var i = 0; i < els.length; i++) {
                            var txt = (els[i].innerText || '');
                            if (/votar\s+agora/i.test(txt) && _isVis(els[i])) return els[i];
                        }
                        return null;
                    })()";
                    bool clicked = await page.TrustedClickByJsAsync(jsFindVoteBtn).ConfigureAwait(false);
                    if (!clicked) break;

                    clicks++;
                    if (log != null)
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Clique disparado no voto disponivel ({1})!", usuario, clicks));
                    }
                    await Task.Delay(2500).ConfigureAwait(false);
                    await page.BringToFrontAsync().ConfigureAwait(false);
                }
                return clicks - clicksBefore;
            };

            await clickAvailableVotesAsync().ConfigureAwait(false);
            await page.BringToFrontAsync().ConfigureAwait(false);

            if (log != null)
            {
                log("INFO", string.Format(CultureInfo.InvariantCulture,
                    "[{0}] Aguardando tempo de cooldown aparecer na tela (ate {1:0}s)...",
                    usuario, confirmTimeoutS));
            }

            Stopwatch confirmSw = Stopwatch.StartNew();
            double confirmLimitMs = confirmTimeoutS * 1000.0;
            string lastLogState = null;
            int cooldownsOnScreen = 0;
            int? minCooldownS = null;
            int shortWaits = 0;
            bool confirmed = false;

            while (true)
            {
                await page.BringToFrontAsync().ConfigureAwait(false);
                string bodyUpper = (await page.GetBodyTextAsync().ConfigureAwait(false)).ToUpperInvariant();
                cooldownsOnScreen = CountSubstring(bodyUpper, "AGUARDANDO COOLDOWN");
                bool hasVoteNow = bodyUpper.Contains("VOTAR AGORA");
                bool inProgress = IsVoteInProgress(bodyUpper);

                if (!hasVoteNow && !inProgress && cooldownsOnScreen >= expectedVotes)
                {
                    List<int> timers = VoterConfig.ExtractCooldownSeconds(bodyUpper);
                    int? minCd = null;
                    if (timers.Count > 0)
                    {
                        int m = timers[0];
                        for (int i = 1; i < timers.Count; i++) if (timers[i] < m) m = timers[i];
                        minCd = m;
                    }

                    if (minCd.HasValue
                        && shortCooldownMaxS > 0
                        && minCd.Value >= 0
                        && minCd.Value <= shortCooldownMaxS
                        && shortWaits < expectedVotes
                        && clicks < maxClicks)
                    {
                        shortWaits++;
                        if (log != null)
                        {
                            log("INFO", string.Format(CultureInfo.InvariantCulture,
                                "[{0}] Cooldown prestes a expirar ({1}). Aguardando liberar para votar...",
                                usuario, VoterConfig.FormatSecondsHms(minCd.Value)));
                        }

                        Stopwatch waitSw = Stopwatch.StartNew();
                        double waitTargetMs = (minCd.Value + 3.0) * 1000.0;
                        bool released = false;
                        while (waitSw.ElapsedMilliseconds < waitTargetMs)
                        {
                            int stepMs = (int)Math.Min(2000.0, Math.Max(500.0, waitTargetMs - waitSw.ElapsedMilliseconds));
                            await Task.Delay(stepMs).ConfigureAwait(false);
                            await page.BringToFrontAsync().ConfigureAwait(false);
                            string checkUpper = (await page.GetBodyTextAsync().ConfigureAwait(false)).ToUpperInvariant();
                            if (checkUpper.Contains("VOTAR AGORA"))
                            {
                                released = true;
                                break;
                            }
                        }

                        if (!released)
                        {
                            if (log != null)
                            {
                                log("INFO", "[" + usuario + "] Recarregando pagina de votacao apos zerar cooldown curto...");
                            }
                            try
                            {
                                await page.ReloadAsync(timeoutMs).ConfigureAwait(false);
                                await waitCardsAsync().ConfigureAwait(false);
                            }
                            catch (Exception exReload)
                            {
                                if (log != null)
                                {
                                    log("WARNING", "[" + usuario + "] Aviso ao recarregar pagina de votacao: " + exReload.Message);
                                }
                            }
                        }

                        int newClicks = await clickAvailableVotesAsync().ConfigureAwait(false);
                        if (newClicks > 0)
                        {
                            confirmSw.Restart();
                            lastLogState = null;
                        }
                        continue;
                    }

                    minCooldownS = minCd;
                    confirmed = true;
                    break;
                }

                if (confirmSw.ElapsedMilliseconds >= confirmLimitMs)
                {
                    List<int> timers = VoterConfig.ExtractCooldownSeconds(bodyUpper);
                    if (timers.Count > 0)
                    {
                        int m = timers[0];
                        for (int i = 1; i < timers.Count; i++) if (timers[i] < m) m = timers[i];
                        minCooldownS = m;
                    }
                    break;
                }

                if (hasVoteNow && clicks < maxClicks)
                {
                    await clickAvailableVotesAsync().ConfigureAwait(false);
                    continue;
                }

                string stateKey = cooldownsOnScreen.ToString(CultureInfo.InvariantCulture) + "|" + hasVoteNow + "|" + inProgress;
                if (!string.Equals(stateKey, lastLogState, StringComparison.Ordinal))
                {
                    string progressSuffix = inProgress ? " | contabilizando voto..." : "";
                    if (log != null)
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Aguardando cooldown dos votos ({1}/{2} confirmados{3})...",
                            usuario, cooldownsOnScreen, expectedVotes, progressSuffix));
                    }
                    lastLogState = stateKey;
                }

                await Task.Delay(1500).ConfigureAwait(false);
            }

            if (confirmed && clicks > 0 && confirmWaitS > 0)
            {
                if (log != null)
                {
                    log("INFO", string.Format(CultureInfo.InvariantCulture,
                        "[{0}] Cooldowns exibidos ({1}/{2}). Aguardando {3:0}s finais antes de fechar...",
                        usuario, cooldownsOnScreen, expectedVotes, confirmWaitS));
                }
                await Task.Delay((int)(confirmWaitS * 1000.0)).ConfigureAwait(false);
            }

            await browser.CloseExtraTargetsAsync(page.BrowserContextId, page.TargetId).ConfigureAwait(false);

            if (confirmed)
            {
                if (log != null)
                {
                    if (clicks == 0 && minCooldownS.HasValue)
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Todos os {1} votos ja estavam em cooldown no site (menor restante: {2}).",
                            usuario, cooldownsOnScreen, VoterConfig.FormatSecondsHms(minCooldownS.Value)));
                    }
                    else if (minCooldownS.HasValue)
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Confirmado: {1} cooldowns ativos na tela (menor restante: {2})!",
                            usuario, cooldownsOnScreen, VoterConfig.FormatSecondsHms(minCooldownS.Value)));
                    }
                    else
                    {
                        log("INFO", string.Format(CultureInfo.InvariantCulture,
                            "[{0}] Confirmado: {1} cooldowns ativos na tela!", usuario, cooldownsOnScreen));
                    }
                }
                return new VoteActionResult(true, cooldownsOnScreen, clicks, minCooldownS);
            }

            if (log != null)
            {
                log("WARNING", string.Format(CultureInfo.InvariantCulture,
                    "[{0}] Tempo limite de {1:0}s atingido: cooldowns confirmados = {2} (esperado >= {3}).",
                    usuario, confirmTimeoutS, cooldownsOnScreen, expectedVotes));
            }
            return new VoteActionResult(false, cooldownsOnScreen, clicks, minCooldownS);
        }

        private static async Task UpdateStatusRecordAsync(
            Dictionary<string, Dictionary<string, object>> status,
            string statusPath,
            SemaphoreSlim statusLock,
            string usuario,
            bool? roletaOk,
            bool? votosOk,
            int? votosCooldown,
            int? menorCooldownS,
            double? cooldownVotosHoras,
            DateTimeOffset now)
        {
            await statusLock.WaitAsync().ConfigureAwait(false);
            try
            {
                string nowIso = now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                Dictionary<string, object> existing;
                Dictionary<string, object> reg = status.TryGetValue(usuario, out existing) && existing != null
                    ? new Dictionary<string, object>(existing, StringComparer.Ordinal)
                    : new Dictionary<string, object>(StringComparer.Ordinal);

                if (roletaOk.HasValue && roletaOk.Value)
                {
                    reg["roleta"] = true;
                    reg["roleta_em"] = nowIso;
                }
                if (votosOk.HasValue && votosOk.Value)
                {
                    reg["votos_cooldown"] = votosCooldown.HasValue ? votosCooldown.Value : 2;
                    reg["votos_em"] = nowIso;
                    if (menorCooldownS.HasValue && menorCooldownS.Value >= 0)
                    {
                        DateTimeOffset siteLimit = now.AddSeconds(menorCooldownS.Value);
                        DateTimeOffset nextDt = cooldownVotosHoras.HasValue
                            ? (now.AddHours(cooldownVotosHoras.Value) < siteLimit ? now.AddHours(cooldownVotosHoras.Value) : siteLimit)
                            : siteLimit;
                        reg["votos_proximo_em"] = nextDt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        reg.Remove("votos_proximo_em");
                    }
                }
                if (VoterConfig.GetBool(reg, "roleta", false) && ((votosOk.HasValue && votosOk.Value) || reg.ContainsKey("votos_em")))
                {
                    reg["concluida_em"] = nowIso;
                }

                status[usuario] = reg;
                VoterConfig.SaveStatusAtomic(statusPath, status);
            }
            finally
            {
                statusLock.Release();
            }
        }

        private static async Task SaveErrorScreenshotAsync(
            CdpPage page,
            string screenshotsDir,
            string usuario,
            string stage,
            Action<string, string> log)
        {
            if (page == null || string.IsNullOrEmpty(screenshotsDir)) return;
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string fileName = "erro_" + usuario + "_" + stage + "_" + ts + ".png";
            string fullPath = Path.Combine(screenshotsDir, fileName);
            string saved = await page.CaptureScreenshotAsync(fullPath).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(saved) && log != null)
            {
                log("INFO", "[" + usuario + "] Screenshot salva em: " + Path.GetFileName(saved));
            }
        }

        private static void PrintSummary(List<VoterAccountResult> results, double durationS, Action<string, string> log)
        {
            if (log == null) return;

            int okCount = 0;
            int skipCount = 0;
            int partialCount = 0;
            int errCount = 0;

            List<string> lines = new List<string>();
            lines.Add("");
            lines.Add("==================================================================================");
            lines.Add(string.Format(CultureInfo.InvariantCulture, " RESUMO FINAL DA EXECUCAO ({0:0.0}s)", durationS));
            lines.Add("==================================================================================");
            lines.Add(string.Format(CultureInfo.InvariantCulture, "{0,-18} {1,-10} {2,-8} {3,-8} {4,-6} {5}", "CONTA", "STATUS", "ROLETA", "VOTOS", "TENT.", "DETALHE"));
            lines.Add("----------------------------------------------------------------------------------");

            for (int i = 0; i < results.Count; i++)
            {
                VoterAccountResult r = results[i];
                if (r.Status == "OK") okCount++;
                else if (r.Status == "PULADA") skipCount++;
                else if (r.Status == "PARCIAL") partialCount++;
                else errCount++;

                string rStr = r.RoletaIgnorada ? "-" : (r.RoletaOk ? "OK" : "FALHA");
                string vStr = r.VotosIgnorados ? "-" : (r.VotosOk ? "OK" : "FALHA");
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0,-18} {1,-10} {2,-8} {3,-8} {4,-6} {5}",
                    r.Usuario, r.Status, rStr, vStr, r.Tentativas, r.Detalhe));
            }

            lines.Add("----------------------------------------------------------------------------------");
            lines.Add(string.Format(CultureInfo.InvariantCulture,
                " Totais -> OK: {0} | Puladas: {1} | Parciais: {2} | Erros: {3}",
                okCount, skipCount, partialCount, errCount));
            lines.Add("==================================================================================");

            for (int i = 0; i < lines.Count; i++)
            {
                log("INFO", lines[i]);
            }
        }

        private static async Task SendDiscordWebhookAsync(
            Dictionary<string, object> config,
            List<VoterAccountResult> results,
            double durationS,
            Action<string, string> log)
        {
            string webhookUrl = VoterConfig.GetString(config, "webhook_discord", "").Trim();
            if (string.IsNullOrEmpty(webhookUrl)) return;

            int okCount = 0;
            int skipCount = 0;
            int partialCount = 0;
            int errCount = 0;
            List<string> failures = new List<string>();

            for (int i = 0; i < results.Count; i++)
            {
                VoterAccountResult r = results[i];
                if (r.Status == "OK") okCount++;
                else if (r.Status == "PULADA") skipCount++;
                else if (r.Status == "PARCIAL")
                {
                    partialCount++;
                    failures.Add("- `" + r.Usuario + "` (" + r.Status + "): " + r.Detalhe);
                }
                else
                {
                    errCount++;
                    failures.Add("- `" + r.Usuario + "` (" + r.Status + "): " + r.Detalhe);
                }
            }

            bool onlyErrors = VoterConfig.GetBool(config, "notificar_apenas_erros", false);
            if (onlyErrors && failures.Count == 0) return;

            int color = errCount > 0 ? 0xE74C3C : (partialCount > 0 ? 0xF1C40F : 0x2ECC71);
            StringBuilder desc = new StringBuilder();
            desc.AppendFormat(CultureInfo.InvariantCulture,
                "**OK:** {0} | **Puladas:** {1} | **Parciais:** {2} | **Erros:** {3}\n**Duracao:** {4:0.0}s",
                okCount, skipCount, partialCount, errCount, durationS);

            if (failures.Count > 0)
            {
                string block = string.Join("\n", failures.ToArray());
                if (block.Length > 1500) block = block.Substring(0, 1497) + "...";
                desc.Append("\n\n**Pendencias:**\n").Append(block);
            }

            Dictionary<string, object> embed = new Dictionary<string, object>();
            embed["title"] = "AureumVoter — Resumo da Execucao";
            embed["description"] = desc.ToString();
            embed["color"] = color;

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["embeds"] = new object[] { embed };

            string body = VoterConfig.CreateSerializer().Serialize(payload);
            byte[] bodyBytes = VoterConfig.Utf8NoBom.GetBytes(body);

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(webhookUrl);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.UserAgent = "AureumVoter/3.0";
                req.Timeout = 10000;
                req.ContentLength = bodyBytes.Length;

                using (Stream reqStream = await req.GetRequestStreamAsync().ConfigureAwait(false))
                {
                    await reqStream.WriteAsync(bodyBytes, 0, bodyBytes.Length).ConfigureAwait(false);
                }
                using (WebResponse resp = await req.GetResponseAsync().ConfigureAwait(false))
                {
                }
                if (log != null) log("INFO", "Notificacao enviada ao webhook Discord.");
            }
            catch (Exception ex)
            {
                if (log != null) log("WARNING", "Nao foi possivel enviar notificacao ao Discord: " + ex.Message);
            }
        }
    }
}

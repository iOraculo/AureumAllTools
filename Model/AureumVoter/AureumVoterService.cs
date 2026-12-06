using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using _4RTools.Utils;

namespace _4RTools.Model.AureumVoter
{
    public sealed class VoterLogEntry
    {
        public string Linha { get; set; }
        public string Nivel { get; set; }
    }

    public sealed class AureumVoterService
    {
        public const int PreferredPort = 8765;

        private static readonly object SingletonLock = new object();
        private static AureumVoterService instance;

        public static AureumVoterService Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (SingletonLock)
                    {
                        if (instance == null)
                        {
                            instance = new AureumVoterService(
                                VoterConfig.DefaultConfigPath,
                                VoterConfig.DefaultStatusPath,
                                VoterConfig.DefaultLogsDir,
                                VoterConfig.DefaultScreenshotsDir,
                                Application.ExecutablePath);
                        }
                    }
                }
                return instance;
            }
        }

        private readonly object _stateLock = new object();
        private readonly object _runLock = new object();
        private readonly object _serverLock = new object();
        private readonly object _subLock = new object();
        private readonly object _fileLogLock = new object();
        private readonly JavaScriptSerializer _json = VoterConfig.CreateSerializer();

        private readonly string _configPath;
        private readonly string _statusPath;
        private readonly string _logsDir;
        private readonly string _screenshotsDir;
        private readonly string _exePath;

        private readonly LinkedList<VoterLogEntry> _logs = new LinkedList<VoterLogEntry>();
        private readonly List<BlockingCollection<string>> _sseSubscribers = new List<BlockingCollection<string>>();

        private volatile bool _runningExecution;
        private string _lastRunTime;
        private int? _lastExitCode;

        private int _port;
        private string _baseUrl = string.Empty;
        private HttpListener _listener;
        private Thread _serverThread;
        private volatile bool _serverRunning;

        public event Action<VoterLogEntry> LogPublished;
        public event EventHandler StateChanged;
        public event EventHandler ServerStopped;

        public string ConfigPath { get { return _configPath; } }
        public string StatusPath { get { return _statusPath; } }
        public string LogsDir { get { return _logsDir; } }
        public string ScreenshotsDir { get { return _screenshotsDir; } }

        public string BaseUrl
        {
            get
            {
                lock (_serverLock) { return _baseUrl; }
            }
        }

        public bool IsServerRunning
        {
            get
            {
                lock (_serverLock) { return _serverRunning && _listener != null && _listener.IsListening; }
            }
        }

        public bool IsExecuting
        {
            get { return _runningExecution; }
        }

        public AureumVoterService(
            string configPath,
            string statusPath,
            string logsDir,
            string screenshotsDir,
            string exePath = null)
        {
            _configPath = Path.GetFullPath(configPath);
            _statusPath = Path.GetFullPath(statusPath);
            _logsDir = Path.GetFullPath(logsDir);
            _screenshotsDir = Path.GetFullPath(screenshotsDir);
            _exePath = !string.IsNullOrEmpty(exePath) ? exePath : Application.ExecutablePath;

            LoadInitialLogs();
        }

        private void LoadInitialLogs()
        {
            string logToday = Path.Combine(_logsDir, "bot_" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
            if (!File.Exists(logToday)) return;

            try
            {
                string[] lines = File.ReadAllLines(logToday, VoterConfig.Utf8NoBom);
                int start = Math.Max(0, lines.Length - 120);
                lock (_stateLock)
                {
                    for (int i = start; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        string level = line.Contains("[ERROR]") ? "ERROR" : (line.Contains("[WARNING]") ? "WARNING" : "INFO");
                        AddLogToBufferUnsafe(line, level);
                    }
                }
            }
            catch
            {
            }
        }

        private void AddLogToBufferUnsafe(string line, string level)
        {
            VoterLogEntry entry = new VoterLogEntry();
            entry.Linha = line;
            entry.Nivel = level;
            _logs.AddLast(entry);
            while (_logs.Count > 400)
            {
                _logs.RemoveFirst();
            }
        }

        public void PublishLog(string message, string level = "INFO", bool writeToFile = false)
        {
            string normLevel = string.IsNullOrEmpty(level) ? "INFO" : level.ToUpperInvariant();
            string formatted = message ?? string.Empty;
            if (!formatted.StartsWith("[", StringComparison.Ordinal))
            {
                formatted = string.Format(CultureInfo.InvariantCulture, "[{0}] {1}", DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture), formatted);
            }

            VoterLogEntry entry = new VoterLogEntry();
            entry.Linha = formatted;
            entry.Nivel = normLevel;

            lock (_stateLock)
            {
                _logs.AddLast(entry);
                while (_logs.Count > 400)
                {
                    _logs.RemoveFirst();
                }
            }

            if (writeToFile)
            {
                WriteLogLineToFile(normLevel, message ?? string.Empty);
            }

            BroadcastSse("log", entry);

            Action<VoterLogEntry> handler = LogPublished;
            if (handler != null)
            {
                try { handler(entry); } catch { }
            }
        }

        private void WriteLogLineToFile(string level, string rawMessage)
        {
            try
            {
                lock (_fileLogLock)
                {
                    if (!Directory.Exists(_logsDir))
                    {
                        Directory.CreateDirectory(_logsDir);
                    }
                    string logPath = Path.Combine(_logsDir, "bot_" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
                    string fileLine = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} [{1}] {2}{3}",
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                        level,
                        rawMessage,
                        Environment.NewLine);
                    File.AppendAllText(logPath, fileLine, VoterConfig.Utf8NoBom);
                }
            }
            catch
            {
            }
        }

        public List<VoterLogEntry> GetLogsSnapshot()
        {
            lock (_stateLock)
            {
                return new List<VoterLogEntry>(_logs);
            }
        }

        private void BroadcastSse(string eventType, object data)
        {
            string sseMsg = "event: " + eventType + "\ndata: " + _json.Serialize(data) + "\n\n";
            lock (_subLock)
            {
                for (int i = _sseSubscribers.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        _sseSubscribers[i].TryAdd(sseMsg);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void NotifyStateChanged(string reason)
        {
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["motivo"] = reason;
            BroadcastSse("state", payload);

            EventHandler handler = StateChanged;
            if (handler != null)
            {
                try { handler(this, EventArgs.Empty); } catch { }
            }
        }

        public Dictionary<string, object> GetStatePayload()
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);
                Dictionary<string, object> effCfg = VoterConfig.LoadEffectiveConfig(_configPath);
                Dictionary<string, Dictionary<string, object>> status = VoterConfig.LoadStatus(_statusPath);
                DateTimeOffset now = VoterConfig.GetNow(effCfg);
                double cooldownH = VoterConfig.GetDouble(effCfg, "cooldown_votos_horas", 11.0);
                int expectedVotes = VoterConfig.GetInt(effCfg, "votos_esperados", 2);

                HashSet<string> paused = VoterConfig.GetPausedSet(rawCfg);
                List<VoterRawAccount> rawAccounts = VoterConfig.MaterializeRawAccounts(rawCfg);
                string defaultPassEff = VoterConfig.GetString(effCfg, "senha_padrao", "");

                List<Dictionary<string, object>> accountsView = new List<Dictionary<string, object>>();
                for (int i = 0; i < rawAccounts.Count; i++)
                {
                    VoterRawAccount item = rawAccounts[i];
                    bool usesDefault = string.IsNullOrEmpty(item.SenhaIndividual);
                    bool hasPassword = !string.IsNullOrEmpty(item.SenhaIndividual) || !string.IsNullOrEmpty(defaultPassEff);

                    Dictionary<string, object> reg;
                    status.TryGetValue(item.Usuario, out reg);
                    bool rouletteDone = VoterConfig.IsRouletteDoneToday(reg, now);
                    TimeSpan? remTd = VoterConfig.GetRemainingVoteCooldown(reg, now, cooldownH, expectedVotes);

                    object ultVal = null;
                    DateTimeOffset? ultDt = (reg != null && reg.TryGetValue("concluida_em", out ultVal))
                        ? VoterConfig.ParseIsoDateTime(ultVal, now)
                        : null;
                    string ultTxt = ultDt.HasValue
                        ? ultDt.Value.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)
                        : "-";

                    Dictionary<string, object> row = new Dictionary<string, object>(StringComparer.Ordinal);
                    row["usuario"] = item.Usuario;
                    row["pausada"] = paused.Contains(item.Usuario);
                    row["usa_senha_padrao"] = usesDefault;
                    row["tem_senha"] = hasPassword;
                    row["roleta_feita"] = rouletteDone;
                    row["votos_disponivel"] = !remTd.HasValue;
                    row["votos_texto"] = VoterConfig.FormatTimedelta(remTd);
                    row["votos_restante_s"] = remTd.HasValue ? Math.Max(0, (int)Math.Ceiling(remTd.Value.TotalSeconds)) : 0;
                    row["ultima_conclusao"] = ultTxt;
                    accountsView.Add(row);
                }

                Dictionary<string, object> safeConfig = new Dictionary<string, object>(StringComparer.Ordinal);
                for (int i = 0; i < VoterConfig.EditableConfigKeys.Length; i++)
                {
                    string key = VoterConfig.EditableConfigKeys[i];
                    object val;
                    if (effCfg.TryGetValue(key, out val))
                    {
                        safeConfig[key] = val;
                    }
                }
                bool passByEnv = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AUREUM_SENHA"));
                bool webhookByEnv = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AUREUM_WEBHOOK_DISCORD"));
                safeConfig["tem_senha_padrao"] = !string.IsNullOrEmpty(defaultPassEff);
                safeConfig["senha_por_env"] = passByEnv;
                safeConfig["webhook_discord"] = webhookByEnv
                    ? "(definido via AUREUM_WEBHOOK_DISCORD)"
                    : VoterConfig.GetString(rawCfg, "webhook_discord", "");
                safeConfig["webhook_por_env"] = webhookByEnv;

                Dictionary<string, object> execInfo = new Dictionary<string, object>(StringComparer.Ordinal);
                execInfo["executando"] = _runningExecution;
                execInfo["ultima_execucao"] = _lastRunTime;
                execInfo["ultimo_codigo"] = _lastExitCode;

                Dictionary<string, object> state = new Dictionary<string, object>(StringComparer.Ordinal);
                state["config_existe"] = File.Exists(_configPath);
                state["config_path"] = _configPath;
                state["modo_janela"] = false;
                state["agora"] = now.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                state["contas"] = accountsView;
                state["config"] = safeConfig;
                state["execucao"] = execInfo;
                return state;
            }
        }

        public Dictionary<string, object> AddAccounts(Dictionary<string, object> payload)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);
                List<VoterRawAccount> list = VoterConfig.MaterializeRawAccounts(rawCfg);
                HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < list.Count; i++) existing.Add(list[i].Usuario);

                string mode = VoterConfig.GetString(payload, "modo", "unica").Trim().ToLowerInvariant();
                bool useDefault = VoterConfig.GetBool(payload, "usar_senha_padrao", true);
                string indivPass = useDefault ? "" : VoterConfig.GetString(payload, "senha", "");
                if (!useDefault && string.IsNullOrWhiteSpace(indivPass))
                {
                    throw new ArgumentException("Informe a senha individual ou marque 'Usar senha padrao'.");
                }

                List<string> names = new List<string>();
                if (mode == "lote")
                {
                    string prefix = VoterConfig.GetString(payload, "prefixo", "").Trim();
                    if (string.IsNullOrEmpty(prefix))
                    {
                        throw new ArgumentException("Informe o prefixo das contas.");
                    }
                    int start = VoterConfig.GetInt(payload, "inicio", 1);
                    int end = VoterConfig.GetInt(payload, "fim", 1);
                    bool includeBase = VoterConfig.GetBool(payload, "incluir_base", false);
                    if (start < 0 || end < start || (end - start) > 200)
                    {
                        throw new ArgumentException("Intervalo invalido (maximo de 200 contas por lote).");
                    }
                    if (includeBase) names.Add(prefix);
                    for (int n = start; n <= end; n++)
                    {
                        names.Add(prefix + n.ToString(CultureInfo.InvariantCulture));
                    }
                }
                else
                {
                    string usuario = VoterConfig.GetString(payload, "usuario", "").Trim();
                    if (string.IsNullOrEmpty(usuario))
                    {
                        throw new ArgumentException("Informe o nome de usuario da conta.");
                    }
                    names.Add(usuario);
                }

                List<string> added = new List<string>();
                List<string> ignored = new List<string>();
                for (int i = 0; i < names.Count; i++)
                {
                    string name = names[i];
                    if (existing.Contains(name))
                    {
                        ignored.Add(name);
                    }
                    else
                    {
                        VoterRawAccount item = new VoterRawAccount();
                        item.Usuario = name;
                        item.SenhaIndividual = indivPass;
                        list.Add(item);
                        existing.Add(name);
                        added.Add(name);
                    }
                }

                if (added.Count == 0)
                {
                    throw new ArgumentException("Nenhuma conta nova foi adicionada (ja cadastrada).");
                }

                VoterConfig.SaveAccountList(_configPath, rawCfg, list);
                PublishLog("Conta(s) adicionada(s): " + string.Join(", ", added.ToArray()), "INFO");
                NotifyStateChanged("contas_atualizadas");

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["adicionadas"] = added;
                res["ignoradas"] = ignored;
                return res;
            }
        }

        public Dictionary<string, object> UpdateAccount(string usuario, Dictionary<string, object> payload)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);
                List<VoterRawAccount> list = VoterConfig.MaterializeRawAccounts(rawCfg);
                VoterRawAccount target = null;
                for (int i = 0; i < list.Count; i++)
                {
                    if (string.Equals(list[i].Usuario, usuario, StringComparison.Ordinal))
                    {
                        target = list[i];
                        break;
                    }
                }
                if (target == null)
                {
                    throw new KeyNotFoundException("Conta nao encontrada: " + usuario);
                }

                if (payload.ContainsKey("usar_senha_padrao"))
                {
                    if (VoterConfig.GetBool(payload, "usar_senha_padrao", true))
                    {
                        target.SenhaIndividual = "";
                    }
                    else
                    {
                        string newPass = VoterConfig.GetString(payload, "senha", "");
                        if (string.IsNullOrWhiteSpace(newPass))
                        {
                            throw new ArgumentException("Informe a nova senha individual.");
                        }
                        target.SenhaIndividual = newPass;
                    }
                }
                else if (payload.ContainsKey("senha"))
                {
                    string p = VoterConfig.GetString(payload, "senha", "");
                    if (!string.IsNullOrWhiteSpace(p))
                    {
                        target.SenhaIndividual = p;
                    }
                }

                if (payload.ContainsKey("pausada"))
                {
                    bool pause = VoterConfig.GetBool(payload, "pausada", false);
                    HashSet<string> pausedSet = VoterConfig.GetPausedSet(rawCfg);
                    if (pause) pausedSet.Add(usuario);
                    else pausedSet.Remove(usuario);

                    ArrayList pausedArr = new ArrayList();
                    foreach (string u in pausedSet) pausedArr.Add(u);
                    rawCfg["contas_pausadas"] = pausedArr;
                }

                VoterConfig.SaveAccountList(_configPath, rawCfg, list);
                PublishLog("Conta atualizada: " + usuario, "INFO");
                NotifyStateChanged("conta_atualizada");

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["usuario"] = usuario;
                res["ok"] = true;
                return res;
            }
        }

        public Dictionary<string, object> RemoveAccount(string usuario)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);
                List<VoterRawAccount> list = VoterConfig.MaterializeRawAccounts(rawCfg);
                List<VoterRawAccount> filtered = new List<VoterRawAccount>();
                bool removed = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (string.Equals(list[i].Usuario, usuario, StringComparison.Ordinal))
                    {
                        removed = true;
                    }
                    else
                    {
                        filtered.Add(list[i]);
                    }
                }
                if (!removed)
                {
                    throw new KeyNotFoundException("Conta nao encontrada: " + usuario);
                }

                HashSet<string> pausedSet = VoterConfig.GetPausedSet(rawCfg);
                if (pausedSet.Remove(usuario))
                {
                    ArrayList pausedArr = new ArrayList();
                    foreach (string u in pausedSet) pausedArr.Add(u);
                    rawCfg["contas_pausadas"] = pausedArr;
                }

                VoterConfig.SaveAccountList(_configPath, rawCfg, filtered);
                PublishLog("Conta removida: " + usuario, "INFO");
                NotifyStateChanged("conta_removida");

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["usuario"] = usuario;
                res["removida"] = true;
                return res;
            }
        }

        public Dictionary<string, object> SetManualVoteStatus(string usuarioOrNullForAll, DateTimeOffset? lastVoteLocalTime, bool reset)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);
                Dictionary<string, object> effCfg = VoterConfig.LoadEffectiveConfig(_configPath);
                Dictionary<string, Dictionary<string, object>> status = VoterConfig.LoadStatus(_statusPath);
                DateTimeOffset now = VoterConfig.GetNow(effCfg);
                double cooldownH = VoterConfig.GetDouble(effCfg, "cooldown_votos_horas", 11.0);
                int expectedVotes = VoterConfig.GetInt(effCfg, "votos_esperados", 2);

                HashSet<string> paused = VoterConfig.GetPausedSet(rawCfg);
                List<VoterRawAccount> accounts = VoterConfig.MaterializeRawAccounts(rawCfg);
                List<string> targets = new List<string>();

                if (!string.IsNullOrWhiteSpace(usuarioOrNullForAll))
                {
                    string requested = usuarioOrNullForAll.Trim();
                    bool found = false;
                    for (int i = 0; i < accounts.Count; i++)
                    {
                        if (string.Equals(accounts[i].Usuario, requested, StringComparison.Ordinal))
                        {
                            targets.Add(accounts[i].Usuario);
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        throw new KeyNotFoundException("Conta nao encontrada: " + requested);
                    }
                }
                else
                {
                    for (int i = 0; i < accounts.Count; i++)
                    {
                        if (!paused.Contains(accounts[i].Usuario))
                        {
                            targets.Add(accounts[i].Usuario);
                        }
                    }
                    if (targets.Count == 0)
                    {
                        throw new ArgumentException("Nenhuma conta ativa cadastrada para atualizar.");
                    }
                }

                for (int i = 0; i < targets.Count; i++)
                {
                    string user = targets[i];
                    Dictionary<string, object> existing;
                    Dictionary<string, object> reg = status.TryGetValue(user, out existing) && existing != null
                        ? new Dictionary<string, object>(existing, StringComparer.Ordinal)
                        : new Dictionary<string, object>(StringComparer.Ordinal);

                    if (reset)
                    {
                        reg["votos_cooldown"] = 0;
                        reg.Remove("votos_em");
                        reg.Remove("votos_proximo_em");
                    }
                    else
                    {
                        DateTimeOffset lastVote = lastVoteLocalTime.HasValue
                            ? lastVoteLocalTime.Value.ToOffset(now.Offset)
                            : now;
                        DateTimeOffset nextDt = lastVote.AddHours(12.0);
                        reg["votos_cooldown"] = expectedVotes;
                        reg["votos_proximo_em"] = nextDt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                        reg["votos_em"] = nextDt.AddHours(-cooldownH).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                    }

                    status[user] = reg;
                }

                VoterConfig.SaveStatusAtomic(_statusPath, status);
                string scopeLabel = !string.IsNullOrWhiteSpace(usuarioOrNullForAll)
                    ? usuarioOrNullForAll.Trim()
                    : (targets.Count + " conta(s) ativa(s)");
                PublishLog(
                    reset
                        ? ("Cooldown de votos zerado manualmente para " + scopeLabel + ".")
                        : ("Horario de voto atualizado manualmente para " + scopeLabel + "."),
                    "INFO");
                NotifyStateChanged("status_manual_atualizado");

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["ok"] = true;
                res["atualizadas"] = targets.Count;
                return res;
            }
        }

        public Dictionary<string, object> UpdateConfig(Dictionary<string, object> payload)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> rawCfg = VoterConfig.LoadRawConfig(_configPath);

                if (payload.ContainsKey("url_base")) rawCfg["url_base"] = VoterConfig.GetString(payload, "url_base", "").Trim();
                if (payload.ContainsKey("cooldown_votos_horas")) rawCfg["cooldown_votos_horas"] = VoterConfig.GetDouble(payload, "cooldown_votos_horas", 11.0);
                if (payload.ContainsKey("votos_esperados")) rawCfg["votos_esperados"] = VoterConfig.GetInt(payload, "votos_esperados", 2);
                if (payload.ContainsKey("max_tentativas")) rawCfg["max_tentativas"] = Math.Max(1, VoterConfig.GetInt(payload, "max_tentativas", 2));
                if (payload.ContainsKey("paralelo")) rawCfg["paralelo"] = Math.Max(1, VoterConfig.GetInt(payload, "paralelo", 1));
                if (payload.ContainsKey("headless")) rawCfg["headless"] = VoterConfig.GetBool(payload, "headless", false);
                if (payload.ContainsKey("otimizar_headless")) rawCfg["otimizar_headless"] = VoterConfig.GetBool(payload, "otimizar_headless", true);
                if (payload.ContainsKey("navegador"))
                {
                    string nav = VoterConfig.GetString(payload, "navegador", "auto").Trim().ToLowerInvariant();
                    if (nav != "auto" && nav != "msedge" && nav != "chrome" && nav != "chromium")
                    {
                        throw new ArgumentException("Navegador invalido: " + nav);
                    }
                    rawCfg["navegador"] = nav;
                }
                if (payload.ContainsKey("timeout_ms")) rawCfg["timeout_ms"] = VoterConfig.GetInt(payload, "timeout_ms", 15000);
                if (payload.ContainsKey("timeout_confirmacao_voto_s")) rawCfg["timeout_confirmacao_voto_s"] = VoterConfig.GetDouble(payload, "timeout_confirmacao_voto_s", 60.0);
                if (payload.ContainsKey("espera_confirmacao_voto_s")) rawCfg["espera_confirmacao_voto_s"] = VoterConfig.GetDouble(payload, "espera_confirmacao_voto_s", 4.0);
                if (payload.ContainsKey("espera_max_cooldown_curto_s")) rawCfg["espera_max_cooldown_curto_s"] = VoterConfig.GetDouble(payload, "espera_max_cooldown_curto_s", 180.0);
                if (payload.ContainsKey("intervalo_entre_contas_s")) rawCfg["intervalo_entre_contas_s"] = VoterConfig.GetDouble(payload, "intervalo_entre_contas_s", 8.0);
                if (payload.ContainsKey("espera_rate_limit_s")) rawCfg["espera_rate_limit_s"] = VoterConfig.GetDouble(payload, "espera_rate_limit_s", 65.0);
                if (payload.ContainsKey("timezone")) rawCfg["timezone"] = VoterConfig.GetString(payload, "timezone", "").Trim();
                if (payload.ContainsKey("retencao_dias")) rawCfg["retencao_dias"] = VoterConfig.GetInt(payload, "retencao_dias", 14);
                if (payload.ContainsKey("notificar_apenas_erros")) rawCfg["notificar_apenas_erros"] = VoterConfig.GetBool(payload, "notificar_apenas_erros", false);

                if (payload.ContainsKey("webhook_discord") && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AUREUM_WEBHOOK_DISCORD")))
                {
                    rawCfg["webhook_discord"] = VoterConfig.GetString(payload, "webhook_discord", "").Trim();
                }
                if (payload.ContainsKey("senha_padrao"))
                {
                    string sp = VoterConfig.GetString(payload, "senha_padrao", "");
                    if (!string.IsNullOrWhiteSpace(sp))
                    {
                        rawCfg["senha_padrao"] = sp;
                    }
                }

                List<VoterAccount> active = VoterConfig.BuildAccounts(rawCfg, false);
                VoterConfig.ValidateConfig(rawCfg, active, false);
                VoterConfig.SaveJsonAtomic(_configPath, rawCfg);
                PublishLog("Configuracoes salvas com sucesso.", "INFO");
                NotifyStateChanged("config_atualizada");

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["ok"] = true;
                return res;
            }
        }

        public List<Dictionary<string, object>> ListScreenshots()
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
            if (!Directory.Exists(_screenshotsDir)) return list;

            string[] files = Directory.GetFiles(_screenshotsDir, "*.png");
            Array.Sort(files, delegate(string a, string b)
            {
                return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
            });

            int limit = Math.Min(40, files.Length);
            for (int i = 0; i < limit; i++)
            {
                FileInfo fi = new FileInfo(files[i]);
                Dictionary<string, object> item = new Dictionary<string, object>(StringComparer.Ordinal);
                item["nome"] = fi.Name;
                item["tamanho_kb"] = Math.Round(fi.Length / 1024.0, 1);
                item["modificado_em"] = fi.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                list.Add(item);
            }
            return list;
        }

        public Dictionary<string, object> GetSchedule()
        {
            return VoterScheduler.QuerySchedule(_exePath, _configPath, _statusPath);
        }

        public Dictionary<string, object> SaveSchedule(string initialTime)
        {
            Dictionary<string, object> res = VoterScheduler.Configure12hSchedule(_exePath, _configPath, _statusPath, initialTime);
            string[] hrs = res["horarios"] as string[];
            PublishLog("Agendamento 12h ativado (" + (hrs != null ? string.Join(" e ", hrs) : initialTime) + ").", "INFO");
            NotifyStateChanged("agendamento_atualizado");
            return res;
        }

        public Dictionary<string, object> DeleteSchedule()
        {
            Dictionary<string, object> res = VoterScheduler.Remove12hSchedule(_exePath, _configPath, _statusPath);
            PublishLog("Agendamento 12h removido.", "INFO");
            NotifyStateChanged("agendamento_removido");
            return res;
        }

        public Dictionary<string, object> StartRun(Dictionary<string, object> payload)
        {
            lock (_runLock)
            {
                if (_runningExecution)
                {
                    throw new InvalidOperationException("Ja existe uma execucao em andamento.");
                }

                Dictionary<string, object> cfg = VoterConfig.LoadEffectiveConfig(_configPath);
                List<VoterAccount> allActive = VoterConfig.BuildAccounts(cfg, false);
                List<VoterAccount> targetAccounts = allActive;

                IEnumerable selected = VoterConfig.GetEnumerable(payload, "contas");
                if (selected != null)
                {
                    HashSet<string> targetSet = new HashSet<string>(StringComparer.Ordinal);
                    foreach (object obj in selected)
                    {
                        string u = obj != null ? Convert.ToString(obj).Trim() : string.Empty;
                        if (!string.IsNullOrEmpty(u)) targetSet.Add(u);
                    }
                    if (targetSet.Count > 0)
                    {
                        targetAccounts = new List<VoterAccount>();
                        for (int i = 0; i < allActive.Count; i++)
                        {
                            if (targetSet.Contains(allActive[i].Usuario))
                            {
                                targetAccounts.Add(allActive[i]);
                            }
                        }
                    }
                }

                if (targetAccounts.Count == 0)
                {
                    throw new ArgumentException("Nenhuma conta ativa selecionada para execucao.");
                }

                VoterConfig.ValidateConfig(cfg, targetAccounts, true, delegate(string w) { PublishLog(w, "WARNING", true); });

                string mode = VoterConfig.GetString(payload, "modo", "tudo").Trim().ToLowerInvariant();
                bool isSync = (mode == "sincronizar" || mode == "sync");
                bool force = isSync || VoterConfig.GetBool(payload, "forcar", false);
                bool headless = payload.ContainsKey("headless") && payload["headless"] != null
                    ? VoterConfig.GetBool(payload, "headless", false)
                    : (isSync || VoterConfig.GetBool(cfg, "headless", false));

                VoterRunOptions options = new VoterRunOptions();
                options.Headless = headless;
                options.OnlyRoulette = !isSync && (mode == "roleta");
                options.OnlyVotes = !isSync && (mode == "votos");
                options.Force = force;
                options.SyncOnly = isSync;
                options.Parallel = Math.Max(1, VoterConfig.GetInt(cfg, "paralelo", 1));
                options.MaxAttempts = Math.Max(1, VoterConfig.GetInt(cfg, "max_tentativas", 2));
                options.Browser = VoterConfig.GetString(cfg, "navegador", "auto");
                options.ConfigPath = _configPath;
                options.StatusPath = _statusPath;
                options.ScreenshotsDir = _screenshotsDir;

                _runningExecution = true;
                NotifyStateChanged("execucao_iniciada");

                Task.Run(async delegate()
                {
                    int code = 1;
                    try
                    {
                        int retDays = VoterConfig.GetInt(cfg, "retencao_dias", 14);
                        VoterConfig.CleanOldFiles(_logsDir, "bot_*.log", retDays, delegate(string m) { PublishLog(m, "INFO", true); });
                        VoterConfig.CleanOldFiles(_screenshotsDir, "erro_*.png", retDays, delegate(string m) { PublishLog(m, "INFO", true); });

                        Dictionary<string, Dictionary<string, object>> status = VoterConfig.LoadStatus(_statusPath);
                        code = await VoterEngine.RunCycleAsync(
                            targetAccounts,
                            status,
                            _statusPath,
                            cfg,
                            options,
                            delegate(string lvl, string msg) { PublishLog(msg, lvl, true); },
                            delegate(string u) { NotifyStateChanged("conta_atualizada:" + u); }).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        PublishLog("Erro critico na execucao: " + ex.Message, "ERROR", true);
                        code = 1;
                    }
                    finally
                    {
                        lock (_runLock)
                        {
                            _runningExecution = false;
                            _lastExitCode = code;
                            _lastRunTime = VoterConfig.GetNow(cfg).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                        }
                        NotifyStateChanged("execucao_finalizada");
                    }
                });

                Dictionary<string, object> res = new Dictionary<string, object>(StringComparer.Ordinal);
                res["iniciado"] = true;
                res["total_contas"] = targetAccounts.Count;
                return res;
            }
        }

        public string EnsureServerStarted(int preferredPort = PreferredPort)
        {
            lock (_serverLock)
            {
                if (_serverRunning && _listener != null && _listener.IsListening && !string.IsNullOrEmpty(_baseUrl))
                {
                    return _baseUrl;
                }

                _port = GetPreferredOrFreePort(preferredPort);
                _baseUrl = "http://127.0.0.1:" + _port.ToString(CultureInfo.InvariantCulture) + "/";

                _listener = new HttpListener();
                _listener.Prefixes.Add(_baseUrl);
                try
                {
                    _listener.Start();
                }
                catch
                {
                    _port = GetFreePort();
                    _baseUrl = "http://127.0.0.1:" + _port.ToString(CultureInfo.InvariantCulture) + "/";
                    _listener = new HttpListener();
                    _listener.Prefixes.Add(_baseUrl);
                    _listener.Start();
                }

                _serverRunning = true;
                _serverThread = new Thread(ServerLoop);
                _serverThread.IsBackground = true;
                _serverThread.Name = "AureumVoterHttpServer";
                _serverThread.Start();

                PublishLog("AureumVoter pronto (" + _baseUrl.TrimEnd('/') + ").", "INFO");
                return _baseUrl;
            }
        }

        public string OpenWebPanel()
        {
            string url = EnsureServerStarted(PreferredPort);
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(url);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
            return url;
        }

        public void StopServer()
        {
            lock (_serverLock)
            {
                _serverRunning = false;
                try
                {
                    if (_listener != null)
                    {
                        if (_listener.IsListening) _listener.Stop();
                        _listener.Close();
                    }
                }
                catch { }
                _listener = null;
            }

            lock (_subLock)
            {
                for (int i = 0; i < _sseSubscribers.Count; i++)
                {
                    try { _sseSubscribers[i].CompleteAdding(); } catch { }
                }
                _sseSubscribers.Clear();
            }

            EventHandler stopped = ServerStopped;
            if (stopped != null)
            {
                try { stopped(this, EventArgs.Empty); } catch { }
            }
        }

        private static int GetFreePort()
        {
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int p = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return p;
        }

        private static int GetPreferredOrFreePort(int preferred)
        {
            try
            {
                TcpListener probe = new TcpListener(IPAddress.Loopback, preferred);
                probe.Start();
                probe.Stop();
                return preferred;
            }
            catch
            {
                return GetFreePort();
            }
        }

        private void ServerLoop()
        {
            while (_serverRunning && _listener != null && _listener.IsListening)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate { HandleHttpRequest(ctx); });
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                }
            }
        }

        private void HandleHttpRequest(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            try
            {
                string method = (req.HttpMethod ?? "GET").ToUpperInvariant();
                string path = req.Url != null ? req.Url.AbsolutePath : "/";

                if (method == "GET")
                {
                    if (path == "/api/state")
                    {
                        WriteJson(res, 200, GetStatePayload());
                        return;
                    }
                    if (path == "/api/schedule")
                    {
                        WriteJson(res, 200, GetSchedule());
                        return;
                    }
                    if (path == "/api/logs")
                    {
                        Dictionary<string, object> p = new Dictionary<string, object>();
                        p["logs"] = GetLogsSnapshot();
                        WriteJson(res, 200, p);
                        return;
                    }
                    if (path == "/api/logs/stream")
                    {
                        ServeSse(res);
                        return;
                    }
                    if (path == "/api/screenshots")
                    {
                        Dictionary<string, object> p = new Dictionary<string, object>();
                        p["screenshots"] = ListScreenshots();
                        WriteJson(res, 200, p);
                        return;
                    }
                    if (path.StartsWith("/api/screenshots/", StringComparison.OrdinalIgnoreCase))
                    {
                        string name = Uri.UnescapeDataString(path.Substring("/api/screenshots/".Length));
                        if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name || !name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        {
                            res.StatusCode = 400;
                            res.Close();
                            return;
                        }
                        string shotPath = Path.Combine(_screenshotsDir, name);
                        if (!File.Exists(shotPath))
                        {
                            res.StatusCode = 404;
                            res.Close();
                            return;
                        }
                        WriteBytes(res, 200, "image/png", File.ReadAllBytes(shotPath));
                        return;
                    }

                    string assetRel = (path == "/" || path == "/index.html")
                        ? "AureumVoter/ui/index.html"
                        : ("AureumVoter/ui/" + path.TrimStart('/'));

                    if (!assetRel.Contains("..") && !assetRel.Contains("\\"))
                    {
                        byte[] assetBytes = EmbeddedBundleReader.ReadBytes(assetRel);
                        if (assetBytes != null)
                        {
                            res.Headers["Cache-Control"] = "no-cache";
                            WriteBytes(res, 200, EmbeddedBundleReader.GetMimeType(assetRel), assetBytes);
                            return;
                        }
                    }

                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                Dictionary<string, object> payload = ReadJsonPayload(req);

                if (method == "POST")
                {
                    if (path == "/api/accounts")
                    {
                        WriteJson(res, 201, AddAccounts(payload));
                        return;
                    }
                    if (path == "/api/schedule")
                    {
                        string hora = VoterConfig.GetString(payload, "hora_inicial", "08:00");
                        WriteJson(res, 200, SaveSchedule(hora));
                        return;
                    }
                    if (path == "/api/run")
                    {
                        WriteJson(res, 202, StartRun(payload));
                        return;
                    }
                    if (path == "/api/shutdown")
                    {
                        Dictionary<string, object> ok = new Dictionary<string, object>();
                        ok["ok"] = true;
                        WriteJson(res, 200, ok);
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            Thread.Sleep(150);
                            StopServer();
                        });
                        return;
                    }
                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                if (method == "PUT")
                {
                    if (path == "/api/settings")
                    {
                        WriteJson(res, 200, UpdateConfig(payload));
                        return;
                    }
                    if (path.StartsWith("/api/accounts/", StringComparison.OrdinalIgnoreCase))
                    {
                        string user = Uri.UnescapeDataString(path.Substring("/api/accounts/".Length));
                        WriteJson(res, 200, UpdateAccount(user, payload));
                        return;
                    }
                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                if (method == "DELETE")
                {
                    if (path.StartsWith("/api/accounts/", StringComparison.OrdinalIgnoreCase))
                    {
                        string user = Uri.UnescapeDataString(path.Substring("/api/accounts/".Length));
                        WriteJson(res, 200, RemoveAccount(user));
                        return;
                    }
                    if (path == "/api/schedule")
                    {
                        WriteJson(res, 200, DeleteSchedule());
                        return;
                    }
                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                res.StatusCode = 405;
                res.Close();
            }
            catch (KeyNotFoundException ex)
            {
                WriteVoterError(res, 404, ex.Message);
            }
            catch (ArgumentException ex)
            {
                WriteVoterError(res, 400, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                WriteVoterError(res, 409, ex.Message);
            }
            catch (Exception ex)
            {
                WriteVoterError(res, 500, ex.Message);
            }
        }

        private void ServeSse(HttpListenerResponse res)
        {
            res.StatusCode = 200;
            res.ContentType = "text/event-stream; charset=utf-8";
            res.Headers["Cache-Control"] = "no-cache";
            res.Headers["Connection"] = "keep-alive";
            res.SendChunked = true;

            BlockingCollection<string> queue = new BlockingCollection<string>(200);
            lock (_subLock)
            {
                _sseSubscribers.Add(queue);
            }

            try
            {
                while (_serverRunning && !queue.IsAddingCompleted)
                {
                    string msg;
                    if (!queue.TryTake(out msg, 15000))
                    {
                        msg = ": keepalive\n\n";
                    }
                    byte[] bytes = VoterConfig.Utf8NoBom.GetBytes(msg);
                    res.OutputStream.Write(bytes, 0, bytes.Length);
                    res.OutputStream.Flush();
                }
            }
            catch
            {
            }
            finally
            {
                lock (_subLock)
                {
                    _sseSubscribers.Remove(queue);
                }
                try { queue.Dispose(); } catch { }
                try { res.Close(); } catch { }
            }
        }

        private Dictionary<string, object> ReadJsonPayload(HttpListenerRequest req)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[16384];
                int n;
                while ((n = req.InputStream.Read(buf, 0, buf.Length)) > 0)
                {
                    ms.Write(buf, 0, n);
                }
                if (ms.Length == 0) return new Dictionary<string, object>(StringComparer.Ordinal);
                string text = VoterConfig.Utf8NoBom.GetString(ms.ToArray());
                Dictionary<string, object> d = _json.Deserialize<Dictionary<string, object>>(text);
                if (d == null) throw new ArgumentException("Corpo JSON invalido.");
                return d;
            }
        }

        private void WriteJson(HttpListenerResponse res, int statusCode, object obj)
        {
            res.Headers["Cache-Control"] = "no-store";
            string body = _json.Serialize(obj);
            WriteBytes(res, statusCode, "application/json; charset=utf-8", VoterConfig.Utf8NoBom.GetBytes(body));
        }

        private void WriteVoterError(HttpListenerResponse res, int statusCode, string message)
        {
            try
            {
                Dictionary<string, object> err = new Dictionary<string, object>(StringComparer.Ordinal);
                err["erro"] = message ?? "Erro desconhecido";
                WriteJson(res, statusCode, err);
            }
            catch
            {
            }
        }

        private static void WriteBytes(HttpListenerResponse res, int statusCode, string contentType, byte[] bytes)
        {
            res.StatusCode = statusCode;
            res.ContentType = contentType;
            res.ContentLength64 = bytes.Length;
            res.OutputStream.Write(bytes, 0, bytes.Length);
            res.OutputStream.Flush();
            res.Close();
        }
    }

    public static class AureumVoterCli
    {
        private static readonly HashSet<string> TriggerFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "--voter",
            "--headless",
            "--visivel",
            "--so-roleta",
            "--so-votos",
            "--status",
            "--loop",
            "--ui",
            "--conta",
            "--forcar"
        };

        public static bool ShouldHandleCliArgs(string[] args)
        {
            if (args == null || args.Length == 0) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (TriggerFlags.Contains(args[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static int Run(string[] args)
        {
            bool? headlessOverride = null;
            bool onlyRoulette = false;
            bool onlyVotes = false;
            bool force = false;
            bool showStatus = false;
            bool loopMode = false;
            bool uiMode = false;
            bool noBrowser = false;
            bool noPause = false;
            int? parallelOverride = null;
            int? attemptsOverride = null;
            int? fixedIntervalMin = null;
            int port = AureumVoterService.PreferredPort;
            string browserOverride = null;
            string configPath = VoterConfig.DefaultConfigPath;
            string statusPath = VoterConfig.DefaultStatusPath;
            List<string> targetAccounts = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "--voter", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(a, "--headless", StringComparison.OrdinalIgnoreCase)) headlessOverride = true;
                else if (string.Equals(a, "--visivel", StringComparison.OrdinalIgnoreCase)) headlessOverride = false;
                else if (string.Equals(a, "--so-roleta", StringComparison.OrdinalIgnoreCase)) onlyRoulette = true;
                else if (string.Equals(a, "--so-votos", StringComparison.OrdinalIgnoreCase)) onlyVotes = true;
                else if (string.Equals(a, "--forcar", StringComparison.OrdinalIgnoreCase)) force = true;
                else if (string.Equals(a, "--status", StringComparison.OrdinalIgnoreCase)) showStatus = true;
                else if (string.Equals(a, "--loop", StringComparison.OrdinalIgnoreCase)) loopMode = true;
                else if (string.Equals(a, "--ui", StringComparison.OrdinalIgnoreCase)) uiMode = true;
                else if (string.Equals(a, "--no-browser", StringComparison.OrdinalIgnoreCase)) noBrowser = true;
                else if (string.Equals(a, "--sem-pausa", StringComparison.OrdinalIgnoreCase)) noPause = true;
                else if (string.Equals(a, "--paralelo", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    parallelOverride = int.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (string.Equals(a, "--tentativas", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    attemptsOverride = int.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (string.Equals(a, "--intervalo-min", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    fixedIntervalMin = int.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (string.Equals(a, "--porta", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    port = int.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (string.Equals(a, "--navegador", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    browserOverride = args[++i];
                else if (string.Equals(a, "--config", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    configPath = Path.GetFullPath(args[++i]);
                else if (string.Equals(a, "--status-file", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    statusPath = Path.GetFullPath(args[++i]);
                else if (string.Equals(a, "--conta", StringComparison.OrdinalIgnoreCase))
                {
                    while (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        targetAccounts.Add(args[++i].Trim());
                    }
                }
            }

            if (uiMode)
            {
                AureumVoterService svc = new AureumVoterService(
                    configPath, statusPath, VoterConfig.DefaultLogsDir, VoterConfig.DefaultScreenshotsDir, Application.ExecutablePath);
                ManualResetEventSlim done = new ManualResetEventSlim(false);
                svc.ServerStopped += delegate { done.Set(); };
                string url = svc.EnsureServerStarted(port);
                if (!noBrowser)
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(url);
                        psi.UseShellExecute = true;
                        Process.Start(psi);
                    }
                    catch { }
                }
                Console.WriteLine("AureumVoter — Painel local ativo em: " + url);
                done.Wait();
                done.Dispose();
                return 0;
            }

            AureumVoterService logSvc = new AureumVoterService(
                configPath, statusPath, VoterConfig.DefaultLogsDir, VoterConfig.DefaultScreenshotsDir, Application.ExecutablePath);
            Action<string, string> log = delegate(string lvl, string msg)
            {
                logSvc.PublishLog(msg, lvl, true);
                if (Environment.UserInteractive && !noPause)
                {
                    Console.WriteLine("[" + lvl + "] " + msg);
                }
            };

            try
            {
                Dictionary<string, object> config = VoterConfig.LoadRequiredEffectiveConfig(configPath);
                List<VoterAccount> accounts = VoterConfig.BuildAccounts(config, false);
                if (accounts.Count == 0)
                {
                    log("ERROR", "Nenhuma conta configurada em " + configPath + ".");
                    return 1;
                }

                if (targetAccounts.Count > 0)
                {
                    HashSet<string> filter = new HashSet<string>(targetAccounts, StringComparer.Ordinal);
                    List<VoterAccount> filtered = new List<VoterAccount>();
                    for (int i = 0; i < accounts.Count; i++)
                    {
                        if (filter.Contains(accounts[i].Usuario)) filtered.Add(accounts[i]);
                    }
                    accounts = filtered;
                    if (accounts.Count == 0)
                    {
                        log("ERROR", "Nenhuma das contas informadas em --conta foi encontrada na configuracao.");
                        return 1;
                    }
                }

                VoterConfig.ValidateConfig(config, accounts, !showStatus, delegate(string w) { log("WARNING", w); });

                if (showStatus)
                {
                    Dictionary<string, Dictionary<string, object>> statusMap = VoterConfig.LoadStatus(statusPath);
                    PrintStatusTable(accounts, statusMap, config);
                    return 0;
                }

                int retDays = VoterConfig.GetInt(config, "retencao_dias", 14);
                VoterConfig.CleanOldFiles(VoterConfig.DefaultLogsDir, "bot_*.log", retDays, delegate(string m) { log("INFO", m); });
                VoterConfig.CleanOldFiles(VoterConfig.DefaultScreenshotsDir, "erro_*.png", retDays, delegate(string m) { log("INFO", m); });

                VoterRunOptions options = new VoterRunOptions();
                options.Headless = headlessOverride.HasValue ? headlessOverride.Value : VoterConfig.GetBool(config, "headless", false);
                options.OnlyRoulette = onlyRoulette;
                options.OnlyVotes = onlyVotes;
                options.Force = force;
                options.Parallel = Math.Max(1, parallelOverride.HasValue ? parallelOverride.Value : VoterConfig.GetInt(config, "paralelo", 1));
                options.MaxAttempts = Math.Max(1, attemptsOverride.HasValue ? attemptsOverride.Value : VoterConfig.GetInt(config, "max_tentativas", 2));
                options.Browser = !string.IsNullOrEmpty(browserOverride) ? browserOverride : VoterConfig.GetString(config, "navegador", "auto");
                options.ConfigPath = configPath;
                options.StatusPath = statusPath;
                options.ScreenshotsDir = VoterConfig.DefaultScreenshotsDir;

                if (!loopMode)
                {
                    Dictionary<string, Dictionary<string, object>> status = VoterConfig.LoadStatus(statusPath);
                    return VoterEngine.RunCycleAsync(accounts, status, statusPath, config, options, log).GetAwaiter().GetResult();
                }

                int cycle = 0;
                while (true)
                {
                    cycle++;
                    log("INFO", "\n================ CICLO CONTINUO #" + cycle + " ================");
                    Dictionary<string, Dictionary<string, object>> status = VoterConfig.LoadStatus(statusPath);
                    VoterEngine.RunCycleAsync(accounts, status, statusPath, config, options, log).GetAwaiter().GetResult();

                    DateTimeOffset now = VoterConfig.GetNow(config);
                    int waitS = VoterConfig.CalculateNextCycleSeconds(accounts, status, config, onlyRoulette, onlyVotes, fixedIntervalMin, now);
                    DateTimeOffset nextDt = now.AddSeconds(waitS);
                    log("INFO", string.Format(CultureInfo.InvariantCulture,
                        "Modo --loop: proximo ciclo em {0} (as {1}).",
                        VoterConfig.FormatTimedelta(TimeSpan.FromSeconds(waitS)).Replace("Cooldown ", ""),
                        nextDt.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)));
                    Thread.Sleep(waitS * 1000);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("AureumVoterCli", "CLI execution failed", ex);
                log("ERROR", "[ERRO CRITICO] " + ex.Message);
                return 1;
            }
        }

        private static void PrintStatusTable(
            List<VoterAccount> accounts,
            Dictionary<string, Dictionary<string, object>> status,
            Dictionary<string, object> config)
        {
            DateTimeOffset now = VoterConfig.GetNow(config);
            double cooldownH = VoterConfig.GetDouble(config, "cooldown_votos_horas", 11.0);
            int expectedVotes = VoterConfig.GetInt(config, "votos_esperados", 2);

            Console.WriteLine();
            Console.WriteLine("========================================================================");
            Console.WriteLine(" STATUS DAS CONTAS (" + now.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) + ")");
            Console.WriteLine("========================================================================");
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0,-20} {1,-16} {2,-22} {3}", "CONTA", "ROLETA HOJE", "VOTOS", "ULTIMA CONCLUSAO"));
            Console.WriteLine("------------------------------------------------------------------------");
            for (int i = 0; i < accounts.Count; i++)
            {
                Dictionary<string, object> reg;
                status.TryGetValue(accounts[i].Usuario, out reg);
                string rOk = VoterConfig.IsRouletteDoneToday(reg, now) ? "Feita" : "Pendente";
                string vTxt = VoterConfig.FormatTimedelta(VoterConfig.GetRemainingVoteCooldown(reg, now, cooldownH, expectedVotes));
                object ultVal = null;
                DateTimeOffset? ultDt = (reg != null && reg.TryGetValue("concluida_em", out ultVal))
                    ? VoterConfig.ParseIsoDateTime(ultVal, now)
                    : null;
                string ultTxt = ultDt.HasValue ? ultDt.Value.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture) : "-";
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0,-20} {1,-16} {2,-22} {3}", accounts[i].Usuario, rOk, vTxt, ultTxt));
            }
            Console.WriteLine("========================================================================");
            Console.WriteLine();
        }
    }
}

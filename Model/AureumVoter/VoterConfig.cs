using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace _4RTools.Model.AureumVoter
{
    public sealed class VoterAccount
    {
        public string Usuario { get; private set; }
        public string Senha { get; private set; }

        public VoterAccount(string usuario, string senha)
        {
            this.Usuario = usuario ?? string.Empty;
            this.Senha = senha ?? string.Empty;
        }
    }

    public sealed class VoterRawAccount
    {
        public string Usuario { get; set; }
        public string SenhaIndividual { get; set; }

        public VoterRawAccount()
        {
            this.Usuario = string.Empty;
            this.SenhaIndividual = string.Empty;
        }
    }

    public sealed class VoterAccountResult
    {
        public string Usuario { get; set; }
        public string Status { get; set; }
        public bool RoletaOk { get; set; }
        public bool VotosOk { get; set; }
        public bool RoletaIgnorada { get; set; }
        public bool VotosIgnorados { get; set; }
        public int Tentativas { get; set; }
        public string Detalhe { get; set; }

        public VoterAccountResult()
        {
            this.Usuario = string.Empty;
            this.Status = "ERRO";
            this.Detalhe = string.Empty;
        }
    }

    public sealed class VoteActionResult
    {
        public bool Ok { get; private set; }
        public int Cooldowns { get; private set; }
        public int Cliques { get; private set; }
        public int? MenorCooldownS { get; private set; }

        public VoteActionResult(bool ok, int cooldowns, int cliques, int? menorCooldownS)
        {
            this.Ok = ok;
            this.Cooldowns = cooldowns;
            this.Cliques = cliques;
            this.MenorCooldownS = menorCooldownS;
        }
    }

    public static class VoterConfig
    {
        public static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly Regex CooldownTimerRegex = new Regex(@"\b(\d{1,2}):(\d{2}):(\d{2})\b", RegexOptions.Compiled);
        private static readonly HashSet<string> PlaceholderPasswords = new HashSet<string>(StringComparer.Ordinal)
        {
            "SUA_SENHA_AQUI",
            "SENHA_ESPECIFICA"
        };

        public static readonly string[] EditableConfigKeys = new string[]
        {
            "url_base",
            "cooldown_votos_horas",
            "votos_esperados",
            "max_tentativas",
            "paralelo",
            "headless",
            "otimizar_headless",
            "navegador",
            "timeout_ms",
            "timeout_confirmacao_voto_s",
            "espera_confirmacao_voto_s",
            "espera_max_cooldown_curto_s",
            "intervalo_entre_contas_s",
            "espera_rate_limit_s",
            "timezone",
            "retencao_dias",
            "notificar_apenas_erros"
        };

        private static readonly Dictionary<string, string> IanaToWindowsTz = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "America/Sao_Paulo", "E. South America Standard Time" },
            { "America/Bahia", "Bahia Standard Time" },
            { "America/Fortaleza", "SA Eastern Standard Time" },
            { "America/Recife", "SA Eastern Standard Time" },
            { "America/Belem", "SA Eastern Standard Time" },
            { "America/Maceio", "SA Eastern Standard Time" },
            { "America/Araguaina", "Tocantins Standard Time" },
            { "America/Cuiaba", "Central Brazilian Standard Time" },
            { "America/Campo_Grande", "Central Brazilian Standard Time" },
            { "America/Manaus", "SA Western Standard Time" },
            { "America/Porto_Velho", "SA Western Standard Time" },
            { "America/Boa_Vista", "SA Western Standard Time" },
            { "America/Rio_Branco", "SA Pacific Standard Time" },
            { "America/Noronha", "UTC-02" },
            { "America/New_York", "Eastern Standard Time" },
            { "America/Chicago", "Central Standard Time" },
            { "America/Denver", "Mountain Standard Time" },
            { "America/Los_Angeles", "Pacific Standard Time" },
            { "Europe/London", "GMT Standard Time" },
            { "Europe/Lisbon", "GMT Standard Time" },
            { "UTC", "UTC" },
            { "Etc/UTC", "UTC" }
        };

        public static string DefaultDataDirectory
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AureumVoter");
            }
        }

        public static string DefaultConfigPath
        {
            get
            {
                string preferred = Path.Combine(DefaultDataDirectory, "config.json");
                if (File.Exists(preferred))
                {
                    return preferred;
                }
                string legacy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
                if (File.Exists(legacy))
                {
                    return legacy;
                }
                return preferred;
            }
        }

        public static string DefaultStatusPath
        {
            get
            {
                string preferred = Path.Combine(DefaultDataDirectory, "status_contas.json");
                if (File.Exists(preferred))
                {
                    return preferred;
                }
                string legacy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "status_contas.json");
                if (File.Exists(legacy))
                {
                    return legacy;
                }
                return preferred;
            }
        }

        public static string DefaultLogsDir
        {
            get { return Path.Combine(DefaultDataDirectory, "logs"); }
        }

        public static string DefaultScreenshotsDir
        {
            get { return Path.Combine(DefaultDataDirectory, "screenshots"); }
        }

        public static Dictionary<string, object> CreateDefaultConfig()
        {
            Dictionary<string, object> d = new Dictionary<string, object>(StringComparer.Ordinal);
            d["url_base"] = "https://aureumro.com";
            d["prefixo_usuario"] = "";
            d["total_numericas"] = 0;
            d["senha_padrao"] = "";
            d["contas_extras"] = new ArrayList();
            d["contas_pausadas"] = new ArrayList();
            d["cooldown_votos_horas"] = 11.0;
            d["votos_esperados"] = 2;
            d["max_tentativas"] = 2;
            d["paralelo"] = 1;
            d["headless"] = false;
            d["otimizar_headless"] = true;
            d["navegador"] = "auto";
            d["timeout_ms"] = 15000;
            d["timeout_confirmacao_voto_s"] = 60.0;
            d["espera_confirmacao_voto_s"] = 4.0;
            d["espera_max_cooldown_curto_s"] = 180.0;
            d["intervalo_entre_contas_s"] = 8.0;
            d["espera_rate_limit_s"] = 65.0;
            d["timezone"] = "";
            d["retencao_dias"] = 14;
            d["webhook_discord"] = "";
            d["notificar_apenas_erros"] = false;
            return d;
        }

        public static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 32 * 1024 * 1024;
            return js;
        }

        public static Dictionary<string, object> LoadRawConfig(string path)
        {
            Dictionary<string, object> cfg = CreateDefaultConfig();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return cfg;
            }

            string raw = File.ReadAllText(path, Utf8NoBom);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return cfg;
            }

            JavaScriptSerializer js = CreateSerializer();
            Dictionary<string, object> parsed = js.Deserialize<Dictionary<string, object>>(raw);
            if (parsed == null)
            {
                throw new InvalidDataException("Arquivo de configuracao invalido (esperado objeto JSON): " + path);
            }

            foreach (KeyValuePair<string, object> pair in parsed)
            {
                cfg[pair.Key] = pair.Value;
            }
            return cfg;
        }

        public static Dictionary<string, object> LoadEffectiveConfig(string path)
        {
            Dictionary<string, object> cfg = LoadRawConfig(path);
            string envPass = Environment.GetEnvironmentVariable("AUREUM_SENHA");
            if (!string.IsNullOrEmpty(envPass))
            {
                cfg["senha_padrao"] = envPass;
            }
            string envWebhook = Environment.GetEnvironmentVariable("AUREUM_WEBHOOK_DISCORD");
            if (!string.IsNullOrEmpty(envWebhook))
            {
                cfg["webhook_discord"] = envWebhook;
            }
            return cfg;
        }

        public static Dictionary<string, object> LoadRequiredEffectiveConfig(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Arquivo de configuracao nao encontrado: " + path +
                    "\nCadastre suas contas na aba Auto-Voter ou copie 'config.example.json' para 'config.json'."
                );
            }
            return LoadEffectiveConfig(path);
        }

        public static void SaveJsonAtomic(string path, object data)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer js = CreateSerializer();
            string compact = js.Serialize(data);
            string pretty = FormatJson(compact);

            string tmp = path + ".tmp";
            File.WriteAllText(tmp, pretty, Utf8NoBom);
            File.Copy(tmp, path, true);
            try { File.Delete(tmp); } catch { }
        }

        public static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return "{}";
            StringBuilder sb = new StringBuilder(json.Length * 2);
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\' && inString)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    sb.Append(ch);
                    inString = !inString;
                    continue;
                }
                if (inString)
                {
                    sb.Append(ch);
                    continue;
                }

                if (ch == '{' || ch == '[')
                {
                    sb.Append(ch);
                    int nextIdx = SkipWhitespace(json, i + 1);
                    if (nextIdx < json.Length && ((ch == '{' && json[nextIdx] == '}') || (ch == '[' && json[nextIdx] == ']')))
                    {
                        sb.Append(json[nextIdx]);
                        i = nextIdx;
                    }
                    else
                    {
                        indent++;
                        sb.Append('\n');
                        AppendIndent(sb, indent);
                    }
                }
                else if (ch == '}' || ch == ']')
                {
                    indent = Math.Max(0, indent - 1);
                    sb.Append('\n');
                    AppendIndent(sb, indent);
                    sb.Append(ch);
                }
                else if (ch == ',')
                {
                    sb.Append(",\n");
                    AppendIndent(sb, indent);
                }
                else if (ch == ':')
                {
                    sb.Append(": ");
                }
                else if (!char.IsWhiteSpace(ch))
                {
                    sb.Append(ch);
                }
            }

            return sb.ToString();
        }

        private static int SkipWhitespace(string s, int start)
        {
            int idx = start;
            while (idx < s.Length && char.IsWhiteSpace(s[idx])) idx++;
            return idx;
        }

        private static void AppendIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++)
            {
                sb.Append("    ");
            }
        }

        public static List<VoterRawAccount> MaterializeRawAccounts(Dictionary<string, object> rawConfig)
        {
            List<VoterRawAccount> items = new List<VoterRawAccount>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            string prefix = GetString(rawConfig, "prefixo_usuario", "").Trim();
            int totalNum = GetInt(rawConfig, "total_numericas", 0);
            if (!string.IsNullOrEmpty(prefix))
            {
                List<string> names = new List<string>();
                names.Add(prefix);
                for (int n = 1; n <= totalNum; n++)
                {
                    names.Add(prefix + n.ToString(CultureInfo.InvariantCulture));
                }
                for (int i = 0; i < names.Count; i++)
                {
                    string name = names[i];
                    if (!string.IsNullOrEmpty(name) && seen.Add(name))
                    {
                        VoterRawAccount acc = new VoterRawAccount();
                        acc.Usuario = name;
                        acc.SenhaIndividual = "";
                        items.Add(acc);
                    }
                }
            }

            IEnumerable extras = GetEnumerable(rawConfig, "contas_extras");
            if (extras != null)
            {
                foreach (object item in extras)
                {
                    string name = string.Empty;
                    string indivPass = string.Empty;
                    if (item is string)
                    {
                        name = ((string)item).Trim();
                    }
                    else if (item is IDictionary<string, object>)
                    {
                        IDictionary<string, object> dict = (IDictionary<string, object>)item;
                        object uObj;
                        if (dict.TryGetValue("usuario", out uObj) && uObj != null)
                        {
                            name = Convert.ToString(uObj).Trim();
                        }
                        object pObj;
                        if (dict.TryGetValue("senha", out pObj) && pObj != null)
                        {
                            indivPass = Convert.ToString(pObj);
                        }
                    }

                    if (!string.IsNullOrEmpty(name) && seen.Add(name))
                    {
                        VoterRawAccount acc = new VoterRawAccount();
                        acc.Usuario = name;
                        acc.SenhaIndividual = indivPass;
                        items.Add(acc);
                    }
                }
            }

            return items;
        }

        public static List<VoterAccount> BuildAccounts(Dictionary<string, object> config, bool includePaused = false)
        {
            HashSet<string> paused = GetPausedSet(config);
            string defaultPass = GetString(config, "senha_padrao", "");
            List<VoterRawAccount> raw = MaterializeRawAccounts(config);
            List<VoterAccount> accounts = new List<VoterAccount>();

            for (int i = 0; i < raw.Count; i++)
            {
                VoterRawAccount item = raw[i];
                if (!includePaused && paused.Contains(item.Usuario))
                {
                    continue;
                }
                string effectivePass = !string.IsNullOrEmpty(item.SenhaIndividual) ? item.SenhaIndividual : defaultPass;
                accounts.Add(new VoterAccount(item.Usuario, effectivePass));
            }
            return accounts;
        }

        public static HashSet<string> GetPausedSet(Dictionary<string, object> config)
        {
            HashSet<string> paused = new HashSet<string>(StringComparer.Ordinal);
            IEnumerable list = GetEnumerable(config, "contas_pausadas");
            if (list != null)
            {
                foreach (object item in list)
                {
                    string s = item != null ? Convert.ToString(item).Trim() : string.Empty;
                    if (!string.IsNullOrEmpty(s))
                    {
                        paused.Add(s);
                    }
                }
            }
            return paused;
        }

        public static void SaveAccountList(string configPath, Dictionary<string, object> rawConfig, List<VoterRawAccount> accountsList)
        {
            ArrayList extras = new ArrayList();
            HashSet<string> validUsers = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < accountsList.Count; i++)
            {
                string user = (accountsList[i].Usuario ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(user)) continue;
                validUsers.Add(user);
                string indivPass = accountsList[i].SenhaIndividual ?? string.Empty;
                if (!string.IsNullOrEmpty(indivPass))
                {
                    Dictionary<string, object> obj = new Dictionary<string, object>();
                    obj["usuario"] = user;
                    obj["senha"] = indivPass;
                    extras.Add(obj);
                }
                else
                {
                    extras.Add(user);
                }
            }

            rawConfig["prefixo_usuario"] = "";
            rawConfig["total_numericas"] = 0;
            rawConfig["contas_extras"] = extras;

            HashSet<string> paused = GetPausedSet(rawConfig);
            ArrayList filteredPaused = new ArrayList();
            foreach (string u in paused)
            {
                if (validUsers.Contains(u))
                {
                    filteredPaused.Add(u);
                }
            }
            rawConfig["contas_pausadas"] = filteredPaused;
            SaveJsonAtomic(configPath, rawConfig);
        }

        public static void ValidateConfig(
            Dictionary<string, object> config,
            List<VoterAccount> accounts,
            bool validateCredentials = true,
            Action<string> warnLogger = null)
        {
            string urlBase = GetString(config, "url_base", "").Trim();
            if (!urlBase.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !urlBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("'url_base' invalida: '" + urlBase + "'. Use uma URL http:// ou https://.");
            }

            if (GetDouble(config, "cooldown_votos_horas", 11.0) <= 0)
            {
                throw new ArgumentException("'cooldown_votos_horas' deve ser maior que zero.");
            }
            if (GetInt(config, "votos_esperados", 2) < 1)
            {
                throw new ArgumentException("'votos_esperados' deve ser maior ou igual a 1.");
            }
            if (GetInt(config, "timeout_ms", 15000) < 1000)
            {
                throw new ArgumentException("'timeout_ms' deve ser de pelo menos 1000 ms.");
            }
            if (GetDouble(config, "espera_confirmacao_voto_s", 4.0) < 0)
            {
                throw new ArgumentException("'espera_confirmacao_voto_s' nao pode ser negativo.");
            }
            if (GetDouble(config, "timeout_confirmacao_voto_s", 60.0) < 5)
            {
                throw new ArgumentException("'timeout_confirmacao_voto_s' deve ser de pelo menos 5 segundos.");
            }
            if (GetDouble(config, "espera_max_cooldown_curto_s", 180.0) < 0)
            {
                throw new ArgumentException("'espera_max_cooldown_curto_s' nao pode ser negativo.");
            }
            if (GetDouble(config, "intervalo_entre_contas_s", 8.0) < 0)
            {
                throw new ArgumentException("'intervalo_entre_contas_s' nao pode ser negativo.");
            }
            if (GetDouble(config, "espera_rate_limit_s", 65.0) < 5)
            {
                throw new ArgumentException("'espera_rate_limit_s' deve ser de pelo menos 5 segundos.");
            }
            if (GetInt(config, "retencao_dias", 14) < 0)
            {
                throw new ArgumentException("'retencao_dias' nao pode ser negativo.");
            }

            if (validateCredentials && accounts != null)
            {
                List<string> missingPass = new List<string>();
                List<string> placeholders = new List<string>();

                for (int i = 0; i < accounts.Count; i++)
                {
                    string pass = (accounts[i].Senha ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(pass))
                    {
                        missingPass.Add(accounts[i].Usuario);
                    }
                    else if (PlaceholderPasswords.Contains(pass))
                    {
                        placeholders.Add(accounts[i].Usuario);
                    }
                }

                if (missingPass.Count > 0)
                {
                    throw new ArgumentException(
                        "Conta(s) sem senha definida: " + string.Join(", ", missingPass.ToArray()) +
                        ". Preencha 'senha_padrao', a senha da conta ou a variavel AUREUM_SENHA."
                    );
                }

                if (placeholders.Count > 0 && warnLogger != null)
                {
                    warnLogger("Atencao: senha de exemplo detectada na(s) conta(s): " + string.Join(", ", placeholders.ToArray()) + ".");
                }
            }
        }

        public static Dictionary<string, Dictionary<string, object>> LoadStatus(string statusPath)
        {
            Dictionary<string, Dictionary<string, object>> result = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(statusPath) || !File.Exists(statusPath))
            {
                return result;
            }

            try
            {
                string raw = File.ReadAllText(statusPath, Utf8NoBom);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return result;
                }
                JavaScriptSerializer js = CreateSerializer();
                Dictionary<string, object> parsed = js.Deserialize<Dictionary<string, object>>(raw);
                if (parsed == null)
                {
                    return result;
                }
                foreach (KeyValuePair<string, object> pair in parsed)
                {
                    IDictionary<string, object> sub = pair.Value as IDictionary<string, object>;
                    if (sub != null)
                    {
                        result[pair.Key] = new Dictionary<string, object>(sub, StringComparer.Ordinal);
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        public static void SaveStatusAtomic(string statusPath, Dictionary<string, Dictionary<string, object>> status)
        {
            SaveJsonAtomic(statusPath, status);
        }

        public static DateTimeOffset GetNow(Dictionary<string, object> config, Action<string> warnLogger = null)
        {
            string tzName = GetString(config, "timezone", "").Trim();
            if (string.IsNullOrEmpty(tzName))
            {
                return DateTimeOffset.Now;
            }

            TimeZoneInfo tz = ResolveTimeZone(tzName);
            if (tz != null)
            {
                return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
            }

            if (warnLogger != null)
            {
                warnLogger("Fuso horario '" + tzName + "' nao encontrado; usando horario local.");
            }
            return DateTimeOffset.Now;
        }

        private static TimeZoneInfo ResolveTimeZone(string tzName)
        {
            string winId;
            if (IanaToWindowsTz.TryGetValue(tzName, out winId))
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(winId); } catch { }
            }
            try { return TimeZoneInfo.FindSystemTimeZoneById(tzName); } catch { }
            return null;
        }

        public static DateTimeOffset? ParseIsoDateTime(object value, DateTimeOffset reference)
        {
            string raw = value as string;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            DateTimeOffset dto;
            bool hasOffset = raw.EndsWith("Z", StringComparison.OrdinalIgnoreCase)
                || Regex.IsMatch(raw, @"[+-]\d{2}:\d{2}$");

            if (hasOffset)
            {
                if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dto))
                {
                    return dto.ToOffset(reference.Offset);
                }
            }
            else
            {
                DateTime dt;
                if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                {
                    return new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Unspecified), reference.Offset);
                }
            }

            return null;
        }

        public static bool IsRouletteDoneToday(Dictionary<string, object> record, DateTimeOffset now)
        {
            if (record == null) return false;
            object val;
            DateTimeOffset? dt = record.TryGetValue("roleta_em", out val) ? ParseIsoDateTime(val, now) : null;
            if (!dt.HasValue && GetBool(record, "roleta", false))
            {
                dt = record.TryGetValue("concluida_em", out val) ? ParseIsoDateTime(val, now) : null;
            }
            if (!dt.HasValue) return false;
            return dt.Value.Date == now.Date;
        }

        public static TimeSpan? GetRemainingVoteCooldown(
            Dictionary<string, object> record,
            DateTimeOffset now,
            double cooldownHours,
            int expectedVotes)
        {
            if (record == null) return null;

            object val;
            DateTimeOffset? dtVotes = record.TryGetValue("votos_em", out val) ? ParseIsoDateTime(val, now) : null;
            if (!dtVotes.HasValue && GetInt(record, "votos_cooldown", 0) >= expectedVotes)
            {
                dtVotes = record.TryGetValue("concluida_em", out val) ? ParseIsoDateTime(val, now) : null;
            }
            DateTimeOffset? dtNext = record.TryGetValue("votos_proximo_em", out val) ? ParseIsoDateTime(val, now) : null;

            List<DateTimeOffset> candidates = new List<DateTimeOffset>();
            if (dtVotes.HasValue)
            {
                candidates.Add(dtVotes.Value.AddHours(cooldownHours));
            }
            if (dtNext.HasValue)
            {
                candidates.Add(dtNext.Value);
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            DateTimeOffset target = candidates[0];
            for (int i = 1; i < candidates.Count; i++)
            {
                if (candidates[i] < target) target = candidates[i];
            }

            TimeSpan remaining = target - now;
            return remaining.TotalSeconds > 0 ? remaining : (TimeSpan?)null;
        }

        public static string FormatTimedelta(TimeSpan? remaining)
        {
            if (!remaining.HasValue)
            {
                return "Disponível";
            }
            int totalMinutes = (int)Math.Floor(remaining.Value.TotalSeconds / 60.0);
            if (totalMinutes < 0) totalMinutes = 0;
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;
            return string.Format(CultureInfo.InvariantCulture, "Cooldown ({0}h{1:00}m)", hours, minutes);
        }

        public static string FormatSecondsHms(int seconds)
        {
            if (seconds < 0) seconds = 0;
            int hours = seconds / 3600;
            int rem = seconds % 3600;
            int mins = rem / 60;
            int secs = rem % 60;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", hours, mins, secs);
        }

        public static List<int> ExtractCooldownSeconds(string pageText)
        {
            List<int> list = new List<int>();
            if (string.IsNullOrEmpty(pageText)) return list;

            MatchCollection matches = CooldownTimerRegex.Matches(pageText);
            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                int hh = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int mm = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                int ss = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                if (hh >= 0 && hh <= 24 && mm >= 0 && mm < 60 && ss >= 0 && ss < 60)
                {
                    list.Add(hh * 3600 + mm * 60 + ss);
                }
            }
            return list;
        }

        public static int CalculateNextCycleSeconds(
            List<VoterAccount> accounts,
            Dictionary<string, Dictionary<string, object>> status,
            Dictionary<string, object> config,
            bool onlyRoulette,
            bool onlyVotes,
            int? fixedIntervalMinutes,
            DateTimeOffset now)
        {
            if (fixedIntervalMinutes.HasValue && fixedIntervalMinutes.Value > 0)
            {
                return fixedIntervalMinutes.Value * 60;
            }

            double cooldownH = GetDouble(config, "cooldown_votos_horas", 11.0);
            int expectedVotes = GetInt(config, "votos_esperados", 2);
            List<double> nexts = new List<double>();

            DateTime nextDay = now.Date.AddDays(1).AddMinutes(1);
            DateTimeOffset nextMidnight = new DateTimeOffset(nextDay, now.Offset);
            double untilMidnight = Math.Max(60.0, (nextMidnight - now).TotalSeconds);

            for (int i = 0; i < accounts.Count; i++)
            {
                Dictionary<string, object> reg;
                status.TryGetValue(accounts[i].Usuario, out reg);

                if (!onlyVotes)
                {
                    nexts.Add(IsRouletteDoneToday(reg, now) ? untilMidnight : 0.0);
                }
                if (!onlyRoulette)
                {
                    TimeSpan? rem = GetRemainingVoteCooldown(reg, now, cooldownH, expectedVotes);
                    nexts.Add(rem.HasValue ? (rem.Value.TotalSeconds + 60.0) : 0.0);
                }
            }

            if (nexts.Count == 0)
            {
                return 15 * 60;
            }

            double minSeconds = nexts[0];
            for (int i = 1; i < nexts.Count; i++)
            {
                if (nexts[i] < minSeconds) minSeconds = nexts[i];
            }

            if (minSeconds <= 0)
            {
                return 15 * 60;
            }

            return Math.Max(60, (int)minSeconds);
        }

        public static int CleanOldFiles(string directory, string searchPattern, int retentionDays, Action<string> infoLogger = null)
        {
            if (retentionDays <= 0 || string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return 0;
            }

            DateTime cutoff = DateTime.Now.AddDays(-retentionDays);
            int removed = 0;
            string[] files = Directory.GetFiles(directory, searchPattern);
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    FileInfo fi = new FileInfo(files[i]);
                    if (fi.LastWriteTime < cutoff)
                    {
                        fi.Delete();
                        removed++;
                    }
                }
                catch
                {
                }
            }

            if (removed > 0 && infoLogger != null)
            {
                infoLogger(string.Format(
                    CultureInfo.InvariantCulture,
                    "Limpeza automatica: {0} arquivo(s) antigo(s) removido(s) de {1}.",
                    removed,
                    Path.GetFileName(directory)));
            }
            return removed;
        }

        public static string GetString(IDictionary<string, object> dict, string key, string defaultValue)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                return Convert.ToString(val, CultureInfo.InvariantCulture);
            }
            return defaultValue;
        }

        public static int GetInt(IDictionary<string, object> dict, string key, int defaultValue)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                try { return Convert.ToInt32(val, CultureInfo.InvariantCulture); } catch { }
            }
            return defaultValue;
        }

        public static double GetDouble(IDictionary<string, object> dict, string key, double defaultValue)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                try { return Convert.ToDouble(val, CultureInfo.InvariantCulture); } catch { }
            }
            return defaultValue;
        }

        public static bool GetBool(IDictionary<string, object> dict, string key, bool defaultValue)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                try { return Convert.ToBoolean(val, CultureInfo.InvariantCulture); } catch { }
            }
            return defaultValue;
        }

        public static IEnumerable GetEnumerable(IDictionary<string, object> dict, string key)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val))
            {
                return val as IEnumerable;
            }
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using _4RTools.Utils;

namespace _4RTools.Model.AureumAI
{
    public sealed class AureumAiStatusSnapshot
    {
        public string Version { get; set; }
        public string RoDir { get; set; }
        public string UserAiDir { get; set; }
        public bool UserAiExists { get; set; }
        public bool Installed { get; set; }
        public string InstalledEngineVersion { get; set; }
        public bool EngineOutdated { get; set; }
        public bool AzzyOk { get; set; }
        public List<string> MissingBase { get; set; }
        public List<string> MissingMercBase { get; set; }
        public List<string> DetectedCandidates { get; set; }
        public string BaseUrl { get; set; }
        public bool ServerRunning { get; set; }

        public AureumAiStatusSnapshot()
        {
            this.MissingBase = new List<string>();
            this.MissingMercBase = new List<string>();
            this.DetectedCandidates = new List<string>();
        }
    }

    public sealed class AureumAiInstallResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string BackupDir { get; set; }
        public List<string> CopiedFiles { get; set; }
        public AureumAiStatusSnapshot Status { get; set; }

        public AureumAiInstallResult()
        {
            this.CopiedFiles = new List<string>();
        }
    }

    public sealed class AureumAiService
    {
        public const int PreferredPort = 47891;
        public const string EngineVersion = "3.1.5";

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly string[] AllowedLuaFiles = new string[]
        {
            "H_Config.lua",
            "H_Tactics.lua",
            "M_Config.lua",
            "M_Tactics.lua"
        };
        private static readonly string[] ConfigLuaFiles = new string[]
        {
            "H_Config.lua",
            "H_Tactics.lua",
            "M_Config.lua",
            "M_Tactics.lua"
        };
        private static readonly string[] AzzyBaseFiles = new string[]
        {
            "AI.lua",
            "Const_.lua",
            "AzzyUtil.lua",
            "Defaults.lua",
            "H_SkillList.lua"
        };
        private static readonly string[] AzzyMercBaseFiles = new string[]
        {
            "AI_M.lua",
            "M_SkillList.lua"
        };

        private static readonly object SingletonLock = new object();
        private static AureumAiService instance;

        public static AureumAiService Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (SingletonLock)
                    {
                        if (instance == null)
                        {
                            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                            instance = new AureumAiService(baseDir, Application.ExecutablePath);
                        }
                    }
                }
                return instance;
            }
        }

        private readonly object _stateLock = new object();
        private readonly object _serverLock = new object();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private readonly string _dataDir;
        private readonly string _exePath;
        private readonly string _settingsFile;

        private string _roDir = string.Empty;
        private string _userAiDir = string.Empty;

        private int _port;
        private string _baseUrl = string.Empty;
        private HttpListener _listener;
        private Thread _serverThread;
        private volatile bool _running;

        public Func<string> BrowseFolderCallback { get; set; }
        public event EventHandler StateChanged;

        public AureumAiService(string dataDir, string exePath = null)
        {
            _json.MaxJsonLength = 16 * 1024 * 1024;
            _dataDir = string.IsNullOrEmpty(dataDir)
                ? AppDomain.CurrentDomain.BaseDirectory
                : NormalizePath(dataDir);
            _exePath = !string.IsNullOrEmpty(exePath) ? exePath : Application.ExecutablePath;
            _settingsFile = Path.Combine(_dataDir, "aureum_ai_settings.json");

            LoadSettings();

            if (string.IsNullOrEmpty(_userAiDir))
            {
                string autoRo = TryAutoDetectInstalledRoDir();
                if (!string.IsNullOrEmpty(autoRo))
                {
                    ApplyRoDir(autoRo, false);
                }
            }
        }

        public string BaseUrl
        {
            get
            {
                lock (_serverLock)
                {
                    return _baseUrl;
                }
            }
        }

        public bool IsServerRunning
        {
            get
            {
                lock (_serverLock)
                {
                    return _running && _listener != null && _listener.IsListening;
                }
            }
        }

        public string EnsureServerStarted()
        {
            lock (_serverLock)
            {
                if (_running && _listener != null && _listener.IsListening && !string.IsNullOrEmpty(_baseUrl))
                {
                    return _baseUrl;
                }

                _port = GetPreferredOrFreePort(PreferredPort);
                _baseUrl = "http://localhost:" + _port + "/";

                _listener = new HttpListener();
                _listener.Prefixes.Add(_baseUrl);
                try
                {
                    _listener.Start();
                }
                catch
                {
                    _port = GetFreePort();
                    _baseUrl = "http://localhost:" + _port + "/";
                    _listener = new HttpListener();
                    _listener.Prefixes.Add(_baseUrl);
                    _listener.Start();
                }

                _running = true;
                _serverThread = new Thread(ServerLoop);
                _serverThread.IsBackground = true;
                _serverThread.Name = "AureumAiHttpServer";
                _serverThread.Start();
            }

            RaiseStateChanged();
            return _baseUrl;
        }

        public void StopServer()
        {
            lock (_serverLock)
            {
                _running = false;
                try
                {
                    if (_listener != null)
                    {
                        if (_listener.IsListening)
                        {
                            _listener.Stop();
                        }
                        _listener.Close();
                    }
                }
                catch
                {
                }
                _listener = null;
            }
            RaiseStateChanged();
        }

        public string OpenWebConfigurator()
        {
            string url = EnsureServerStarted();
            OpenBrowser(url);
            return url;
        }

        public void SelectRoFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path.Trim()))
            {
                throw new DirectoryNotFoundException("Pasta do Ragnarok nao encontrada: " + path);
            }

            ApplyRoDir(path.Trim(), true);
        }

        public AureumAiStatusSnapshot GetStatusSnapshot()
        {
            Dictionary<string, object> info = BuildInfoPayload();
            AureumAiStatusSnapshot snap = new AureumAiStatusSnapshot();
            snap.Version = EngineVersion;
            snap.RoDir = Convert.ToString(info["roDir"]);
            snap.UserAiDir = Convert.ToString(info["dir"]);
            snap.UserAiExists = Convert.ToBoolean(info["userAiExists"]);
            snap.Installed = Convert.ToBoolean(info["installed"]);
            snap.InstalledEngineVersion = Convert.ToString(info["installedEngineVersion"]);
            snap.EngineOutdated = Convert.ToBoolean(info["engineOutdated"]);
            snap.AzzyOk = Convert.ToBoolean(info["azzyOk"]);
            snap.MissingBase = new List<string>((List<string>)info["missingBase"]);
            snap.MissingMercBase = new List<string>((List<string>)info["missingMercBase"]);
            snap.DetectedCandidates = new List<string>((List<string>)info["detectedCandidates"]);
            snap.BaseUrl = this.BaseUrl;
            snap.ServerRunning = this.IsServerRunning;
            return snap;
        }

        public AureumAiInstallResult InstallEngine(bool overwriteConfig)
        {
            Dictionary<string, object> raw = PerformInstall(overwriteConfig);
            AureumAiInstallResult result = new AureumAiInstallResult();
            result.Ok = raw.ContainsKey("ok") && Convert.ToBoolean(raw["ok"]);
            result.Error = raw.ContainsKey("error") ? Convert.ToString(raw["error"]) : string.Empty;
            result.BackupDir = raw.ContainsKey("backupDir") ? Convert.ToString(raw["backupDir"]) : string.Empty;
            if (raw.ContainsKey("copiedFiles") && raw["copiedFiles"] is List<string>)
            {
                result.CopiedFiles = new List<string>((List<string>)raw["copiedFiles"]);
            }
            result.Status = GetStatusSnapshot();
            return result;
        }

        public List<string> DetectRoCandidates()
        {
            List<string> found = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> probes = new List<string>();

            // Include folders of running Ragnarok processes if accessible
            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string pname = procs[i].ProcessName ?? string.Empty;
                        if (pname.IndexOf("aureum", StringComparison.OrdinalIgnoreCase) >= 0
                            || pname.IndexOf("ragexe", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string exeFile = procs[i].MainModule != null ? procs[i].MainModule.FileName : null;
                            if (!string.IsNullOrEmpty(exeFile))
                            {
                                probes.Add(Path.GetDirectoryName(exeFile));
                            }
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        try { procs[i].Dispose(); } catch { }
                    }
                }
            }
            catch
            {
            }

            DirectoryInfo cur = new DirectoryInfo(_dataDir);
            for (int depth = 0; depth < 4 && cur != null; depth++)
            {
                probes.Add(cur.FullName);
                cur = cur.Parent;
            }

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string downloads = Path.Combine(userProfile, "Downloads");

            string[] commonRoots = new string[]
            {
                Path.Combine(desktop, "AureumRO"),
                Path.Combine(downloads, "AureumRO"),
                Path.Combine(userProfile, "AureumRO"),
                @"C:\AureumRO",
                @"C:\Games\AureumRO",
                @"C:\Program Files (x86)\AureumRO",
                @"C:\Program Files\AureumRO",
                @"D:\AureumRO",
                @"D:\Games\AureumRO",
                @"E:\AureumRO",
                @"E:\Games\AureumRO"
            };
            probes.AddRange(commonRoots);

            string[] scanParents = new string[] { desktop, downloads, @"C:\Games", @"D:\Games", @"C:\" };
            for (int i = 0; i < scanParents.Length; i++)
            {
                try
                {
                    if (!Directory.Exists(scanParents[i])) continue;
                    string[] subs = Directory.GetDirectories(scanParents[i]);
                    for (int j = 0; j < subs.Length; j++)
                    {
                        string name = Path.GetFileName(subs[j]);
                        if (name.IndexOf("aureum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("ragnarok", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            probes.Add(subs[j]);
                        }
                    }
                }
                catch { }
            }

            for (int i = 0; i < probes.Count; i++)
            {
                string p = probes[i];
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    string norm = NormalizePath(p);
                    if (seen.Contains(norm)) continue;
                    if (LooksLikeRoFolder(norm))
                    {
                        seen.Add(norm);
                        found.Add(norm);
                    }
                }
                catch { }
            }

            return found;
        }

        public static void ResolveRoAndUserAiPaths(string inputPath, out string roDir, out string userAiDir)
        {
            string full = NormalizePath(inputPath);
            string leaf = Path.GetFileName(full);

            if (string.Equals(leaf, "USER_AI", StringComparison.OrdinalIgnoreCase))
            {
                userAiDir = full;
                DirectoryInfo aiInfo = Directory.GetParent(full);
                DirectoryInfo roInfo = (aiInfo != null) ? Directory.GetParent(aiInfo.FullName) : null;
                roDir = roInfo != null ? NormalizePath(roInfo.FullName) : full;
                return;
            }

            if (string.Equals(leaf, "AI", StringComparison.OrdinalIgnoreCase))
            {
                userAiDir = Path.Combine(full, "USER_AI");
                DirectoryInfo roInfo = Directory.GetParent(full);
                roDir = roInfo != null ? NormalizePath(roInfo.FullName) : full;
                return;
            }

            roDir = full;
            userAiDir = Path.Combine(Path.Combine(full, "AI"), "USER_AI");
        }

        public bool OpenTargetFolderInExplorer()
        {
            string target = GetCurrentUserAiDir();
            if (string.IsNullOrEmpty(target) || !Directory.Exists(target))
            {
                target = GetCurrentRoDir();
            }
            if (string.IsNullOrEmpty(target) || !Directory.Exists(target))
            {
                return false;
            }
            try
            {
                Process.Start("explorer.exe", "\"" + target + "\"");
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void RaiseStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler != null)
            {
                try { handler(this, EventArgs.Empty); } catch { }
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
            while (_running && _listener != null && _listener.IsListening)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate { HandleRequest(ctx); });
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

        private void HandleRequest(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            try
            {
                string method = (req.HttpMethod ?? "GET").ToUpperInvariant();
                string path = req.Url != null ? req.Url.AbsolutePath : "/";

                res.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";

                if (method == "OPTIONS")
                {
                    res.StatusCode = 204;
                    res.Close();
                    return;
                }

                if (method == "GET" && (path == "/" || path == "/index.html" || path == "/AureumAIConfig.html"))
                {
                    byte[] bytes = EmbeddedBundleReader.ReadBytes("AureumAI/ui/index.html");
                    if (bytes == null)
                    {
                        res.StatusCode = 404;
                        res.Close();
                        return;
                    }
                    WriteBytes(res, 200, "text/html; charset=utf-8", bytes);
                    return;
                }

                if (method == "GET" && path == "/favicon.ico")
                {
                    byte[] icoBytes = EmbeddedBundleReader.ReadBytes("AureumAI/ui/assets/aureumai.ico");
                    if (icoBytes != null)
                    {
                        res.Headers["Cache-Control"] = "public, max-age=86400";
                        WriteBytes(res, 200, "image/x-icon", icoBytes);
                        return;
                    }
                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                if (method == "GET" && path.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase))
                {
                    string relName = path.Substring("/assets/".Length);
                    if (string.IsNullOrEmpty(relName) || relName.Contains("..") || relName.Contains("/") || relName.Contains("\\"))
                    {
                        res.StatusCode = 403;
                        res.Close();
                        return;
                    }
                    byte[] assetBytes = EmbeddedBundleReader.ReadBytes("AureumAI/ui/assets/" + relName);
                    if (assetBytes != null)
                    {
                        res.Headers["Cache-Control"] = "public, max-age=86400";
                        WriteBytes(res, 200, EmbeddedBundleReader.GetMimeType(relName), assetBytes);
                        return;
                    }
                    res.StatusCode = 404;
                    res.Close();
                    return;
                }

                if (method == "GET" && path == "/api/info")
                {
                    WriteJson(res, 200, BuildInfoPayload());
                    return;
                }

                if (method == "POST" && path == "/api/browse-folder")
                {
                    string picked = BrowseFolder();
                    Dictionary<string, object> payload = BuildInfoPayload();
                    if (string.IsNullOrEmpty(picked))
                    {
                        payload["cancelled"] = true;
                        WriteJson(res, 200, payload);
                        return;
                    }
                    ApplyRoDir(picked, true);
                    payload = BuildInfoPayload();
                    payload["cancelled"] = false;
                    WriteJson(res, 200, payload);
                    return;
                }

                if (method == "POST" && path == "/api/select-folder")
                {
                    string bodyText = ReadBodyText(req);
                    Dictionary<string, object> input = ParseJsonObject(bodyText);
                    string candidate = input.ContainsKey("roDir") ? Convert.ToString(input["roDir"]) : "";
                    candidate = (candidate ?? "").Trim();
                    if (string.IsNullOrEmpty(candidate) || !Directory.Exists(candidate))
                    {
                        WriteError(res, 400, "Pasta nao encontrada no computador.");
                        return;
                    }
                    ApplyRoDir(candidate, true);
                    WriteJson(res, 200, BuildInfoPayload());
                    return;
                }

                if (method == "POST" && path == "/api/install")
                {
                    string bodyText = ReadBodyText(req);
                    Dictionary<string, object> input = ParseJsonObject(bodyText);
                    string reqRoDir = input.ContainsKey("roDir") && input["roDir"] != null ? Convert.ToString(input["roDir"]).Trim() : "";
                    bool overwriteConfig = input.ContainsKey("overwriteConfig") && input["overwriteConfig"] != null && Convert.ToBoolean(input["overwriteConfig"]);

                    if (!string.IsNullOrEmpty(reqRoDir))
                    {
                        if (!Directory.Exists(reqRoDir))
                        {
                            WriteError(res, 400, "Pasta do Ragnarok nao encontrada: " + reqRoDir);
                            return;
                        }
                        ApplyRoDir(reqRoDir, true);
                    }

                    Dictionary<string, object> installResult = PerformInstall(overwriteConfig);
                    int statusCode = (installResult.ContainsKey("ok") && Convert.ToBoolean(installResult["ok"])) ? 200 : 400;
                    WriteJson(res, statusCode, installResult);
                    return;
                }

                if (method == "GET" && path == "/api/profiles")
                {
                    byte[] raw = ReadProfilesJsonBytes();
                    WriteBytes(res, 200, "application/json; charset=utf-8", raw);
                    return;
                }

                if (method == "POST" && path == "/api/profiles")
                {
                    byte[] bodyBytes = ReadBodyBytes(req);
                    if (SaveProfilesJsonBytes(bodyBytes))
                    {
                        Dictionary<string, object> ok = new Dictionary<string, object>();
                        ok["ok"] = true;
                        ok["file"] = "AureumAI_Profiles.json";
                        ok["bytes"] = bodyBytes.Length;
                        WriteJson(res, 200, ok);
                    }
                    else
                    {
                        WriteError(res, 400, "JSON de perfis invalido.");
                    }
                    return;
                }

                if (method == "POST" && path == "/api/save-file")
                {
                    string fileName = req.QueryString["name"];
                    if (string.IsNullOrEmpty(fileName) || !IsAllowedLuaFile(fileName))
                    {
                        WriteError(res, 400, "Arquivo nao permitido.");
                        return;
                    }

                    string targetDir = GetCurrentUserAiDir();
                    if (string.IsNullOrEmpty(targetDir))
                    {
                        WriteError(res, 400, "Selecione primeiro a pasta do seu Ragnarok Online na barra superior.");
                        return;
                    }

                    if (!Directory.Exists(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }

                    byte[] bodyBytes = ReadBodyBytes(req);
                    if (bodyBytes.Length == 0)
                    {
                        WriteError(res, 400, "Conteudo vazio recebido.");
                        return;
                    }

                    string dest = Path.Combine(targetDir, fileName);
                    WriteFileAtomic(dest, bodyBytes);
                    RaiseStateChanged();

                    Dictionary<string, object> saved = new Dictionary<string, object>();
                    saved["ok"] = true;
                    saved["file"] = fileName;
                    saved["path"] = dest;
                    saved["bytes"] = bodyBytes.Length;
                    WriteJson(res, 200, saved);
                    return;
                }

                if (method == "POST" && path == "/api/open-folder")
                {
                    bool opened = OpenTargetFolderInExplorer();
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["ok"] = opened;
                    WriteJson(res, opened ? 200 : 400, resp);
                    return;
                }

                if (method == "POST" && path == "/api/create-shortcut")
                {
                    string err;
                    bool created = CreateDesktopShortcut(out err);
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["ok"] = created;
                    if (!created) resp["error"] = err;
                    WriteJson(res, created ? 200 : 500, resp);
                    return;
                }

                if (method == "POST" && path == "/api/shutdown")
                {
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["ok"] = true;
                    WriteJson(res, 200, resp);
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        Thread.Sleep(200);
                        StopServer();
                    });
                    return;
                }

                res.StatusCode = 404;
                res.Close();
            }
            catch (Exception ex)
            {
                try
                {
                    WriteError(res, 500, ex.Message);
                }
                catch { }
            }
        }

        private Dictionary<string, object> BuildInfoPayload()
        {
            string roDir;
            string userAiDir;
            lock (_stateLock)
            {
                roDir = _roDir;
                userAiDir = _userAiDir;
            }

            List<string> missingBase = new List<string>();
            List<string> missingMercBase = new List<string>();
            bool installed = false;
            bool hasAureumEngine = false;
            string installedEngineVersion = "";
            bool userAiExists = !string.IsNullOrEmpty(userAiDir) && Directory.Exists(userAiDir);

            if (userAiExists)
            {
                for (int i = 0; i < AzzyBaseFiles.Length; i++)
                {
                    if (!File.Exists(Path.Combine(userAiDir, AzzyBaseFiles[i])))
                    {
                        missingBase.Add(AzzyBaseFiles[i]);
                    }
                }
                for (int i = 0; i < AzzyMercBaseFiles.Length; i++)
                {
                    if (!File.Exists(Path.Combine(userAiDir, AzzyMercBaseFiles[i])))
                    {
                        missingMercBase.Add(AzzyMercBaseFiles[i]);
                    }
                }
                string aiMain = Path.Combine(userAiDir, "AI_main.lua");
                string hExtra = Path.Combine(userAiDir, "H_Extra.lua");
                if (File.Exists(aiMain) && File.Exists(hExtra))
                {
                    try
                    {
                        string sample = File.ReadAllText(hExtra, Utf8NoBom);
                        hasAureumEngine = sample.IndexOf("Aureum", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                    catch { }
                    try
                    {
                        using (StreamReader sr = new StreamReader(aiMain, Utf8NoBom))
                        {
                            for (int lineIdx = 0; lineIdx < 12; lineIdx++)
                            {
                                string line = sr.ReadLine();
                                if (line == null) break;
                                const string marker = "AureumAI-Engine-Version:";
                                int pos = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                                if (pos >= 0)
                                {
                                    installedEngineVersion = line.Substring(pos + marker.Length).Trim();
                                    break;
                                }
                            }
                        }
                    }
                    catch { }
                }
                installed = hasAureumEngine;
            }

            bool engineOutdated = installed && !string.Equals(installedEngineVersion, EngineVersion, StringComparison.OrdinalIgnoreCase);

            Dictionary<string, object> info = new Dictionary<string, object>();
            info["ok"] = true;
            info["nativeApp"] = true;
            info["version"] = EngineVersion;
            info["appDir"] = _dataDir;
            info["roDir"] = roDir;
            info["dir"] = userAiDir;
            info["userAiExists"] = userAiExists;
            info["installed"] = installed;
            info["installedEngineVersion"] = installedEngineVersion;
            info["engineOutdated"] = engineOutdated;
            info["azzyOk"] = userAiExists && missingBase.Count == 0;
            info["missingBase"] = missingBase;
            info["missingMercBase"] = missingMercBase;
            info["profilesSupported"] = true;
            info["port"] = _port;
            info["detectedCandidates"] = DetectRoCandidates();
            return info;
        }

        private Dictionary<string, object> PerformInstall(bool overwriteConfig)
        {
            string roDir;
            string userAiDir;
            lock (_stateLock)
            {
                roDir = _roDir;
                userAiDir = _userAiDir;
            }

            if (string.IsNullOrEmpty(roDir) || string.IsNullOrEmpty(userAiDir))
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Selecione primeiro a pasta do seu Ragnarok Online.";
                return err;
            }

            List<string> srcUserAiFiles = EmbeddedBundleReader.ListFiles("AureumAI/USER_AI/");
            if (srcUserAiFiles.Count == 0)
            {
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = "Motor interno AureumAI nao encontrado nos recursos embutidos.";
                return err;
            }

            string aiDir = Path.GetDirectoryName(userAiDir);
            string backupDir = "";

            if (Directory.Exists(userAiDir))
            {
                string[] existing = Directory.GetFiles(userAiDir);
                if (existing.Length > 0)
                {
                    string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    backupDir = Path.Combine(aiDir, "USER_AI_backup_" + stamp);
                    CopyDirectoryRecursive(userAiDir, backupDir);
                }
            }
            else
            {
                Directory.CreateDirectory(userAiDir);
            }

            List<string> copiedFiles = new List<string>();
            for (int i = 0; i < srcUserAiFiles.Count; i++)
            {
                string relPath = srcUserAiFiles[i];
                string fileName = Path.GetFileName(relPath);
                if (string.IsNullOrEmpty(fileName)) continue;
                string dst = Path.Combine(userAiDir, fileName);

                if (!overwriteConfig && IsConfigLuaFile(fileName) && File.Exists(dst))
                {
                    continue;
                }

                byte[] content = EmbeddedBundleReader.ReadBytes(relPath);
                if (content != null)
                {
                    WriteFileAtomic(dst, content);
                    copiedFiles.Add(fileName);
                }
            }

            List<string> srcTaticasFiles = EmbeddedBundleReader.ListFiles("AureumAI/presets/taticas/");
            if (srcTaticasFiles.Count > 0)
            {
                string dstTaticas = Path.Combine(userAiDir, "taticas");
                if (!Directory.Exists(dstTaticas))
                {
                    Directory.CreateDirectory(dstTaticas);
                }
                for (int i = 0; i < srcTaticasFiles.Count; i++)
                {
                    string relPath = srcTaticasFiles[i];
                    string fileName = Path.GetFileName(relPath);
                    if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)) continue;
                    byte[] content = EmbeddedBundleReader.ReadBytes(relPath);
                    if (content != null)
                    {
                        WriteFileAtomic(Path.Combine(dstTaticas, fileName), content);
                    }
                }
            }

            string dataDir = Path.Combine(userAiDir, "data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }

            string localProfiles = Path.Combine(_dataDir, "AureumAI_Profiles.json");
            string userProfiles = Path.Combine(userAiDir, "AureumAI_Profiles.json");
            if (File.Exists(localProfiles) && !File.Exists(userProfiles))
            {
                try { File.Copy(localProfiles, userProfiles, false); } catch { }
            }

            RaiseStateChanged();

            Dictionary<string, object> result = BuildInfoPayload();
            result["backupDir"] = backupDir;
            result["copiedFiles"] = copiedFiles;
            return result;
        }

        private string BrowseFolder()
        {
            Func<string> cb = this.BrowseFolderCallback;
            if (cb != null)
            {
                try { return cb(); } catch { }
            }

            string selected = "";
            ManualResetEvent done = new ManualResetEvent(false);
            Thread staThread = new Thread(delegate()
            {
                try
                {
                    using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                    {
                        dlg.Description = "Selecione a pasta principal do seu AureumRO / Ragnarok Online (ex: C:\\Games\\AureumRO)";
                        dlg.ShowNewFolderButton = false;
                        string current = GetCurrentRoDir();
                        if (!string.IsNullOrEmpty(current) && Directory.Exists(current))
                        {
                            dlg.SelectedPath = current;
                        }
                        if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPath))
                        {
                            selected = dlg.SelectedPath;
                        }
                    }
                }
                catch
                {
                    selected = "";
                }
                finally
                {
                    done.Set();
                }
            });
            staThread.SetApartmentState(ApartmentState.STA);
            staThread.IsBackground = true;
            staThread.Start();
            done.WaitOne();
            done.Dispose();
            return selected;
        }

        private void ApplyRoDir(string pickedPath, bool saveSettings)
        {
            string roDir;
            string userAiDir;
            ResolveRoAndUserAiPaths(pickedPath, out roDir, out userAiDir);

            lock (_stateLock)
            {
                _roDir = roDir;
                _userAiDir = userAiDir;
            }

            if (saveSettings)
            {
                SaveSettings();
            }
            RaiseStateChanged();
        }

        private string GetCurrentRoDir()
        {
            lock (_stateLock) { return _roDir; }
        }

        private string GetCurrentUserAiDir()
        {
            lock (_stateLock) { return _userAiDir; }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(_settingsFile)) return;
                string raw = File.ReadAllText(_settingsFile, Utf8NoBom);
                Dictionary<string, object> obj = ParseJsonObject(raw);
                string savedRo = obj.ContainsKey("roDir") && obj["roDir"] != null ? Convert.ToString(obj["roDir"]).Trim() : "";
                if (!string.IsNullOrEmpty(savedRo) && Directory.Exists(savedRo))
                {
                    ApplyRoDir(savedRo, false);
                }
            }
            catch
            {
            }
        }

        private void SaveSettings()
        {
            try
            {
                if (!Directory.Exists(_dataDir))
                {
                    Directory.CreateDirectory(_dataDir);
                }
                Dictionary<string, object> obj = new Dictionary<string, object>();
                obj["roDir"] = GetCurrentRoDir();
                obj["userAiDir"] = GetCurrentUserAiDir();
                obj["updatedAt"] = DateTime.UtcNow.ToString("o");
                byte[] bytes = Utf8NoBom.GetBytes(_json.Serialize(obj));
                WriteFileAtomic(_settingsFile, bytes);
            }
            catch
            {
            }
        }

        private string TryAutoDetectInstalledRoDir()
        {
            List<string> candidates = DetectRoCandidates();
            if (candidates.Count == 1)
            {
                return candidates[0];
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                string aiMain = Path.Combine(Path.Combine(Path.Combine(candidates[i], "AI"), "USER_AI"), "AI.lua");
                if (File.Exists(aiMain))
                {
                    return candidates[i];
                }
            }
            return "";
        }

        private static bool LooksLikeRoFolder(string dir)
        {
            if (!Directory.Exists(dir)) return false;
            if (Directory.Exists(Path.Combine(dir, "AI"))) return true;
            if (File.Exists(Path.Combine(dir, "data.grf"))) return true;
            if (File.Exists(Path.Combine(dir, "rdata.grf"))) return true;
            if (File.Exists(Path.Combine(dir, "binkw32.dll"))) return true;
            return false;
        }

        private byte[] ReadProfilesJsonBytes()
        {
            string primary = GetProfilesFilePath();
            string fallback = Path.Combine(_dataDir, "AureumAI_Profiles.json");
            string[] candidates = new string[] { primary, fallback };

            for (int i = 0; i < candidates.Length; i++)
            {
                string f = candidates[i];
                if (string.IsNullOrEmpty(f) || !File.Exists(f)) continue;
                try
                {
                    string raw = File.ReadAllText(f, Utf8NoBom);
                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        _json.DeserializeObject(raw);
                        return Utf8NoBom.GetBytes(raw);
                    }
                }
                catch { }
            }
            return Utf8NoBom.GetBytes("{\"version\":1,\"activeProfile\":\"\",\"profiles\":[]}");
        }

        private bool SaveProfilesJsonBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return false;
            try
            {
                string text = Utf8NoBom.GetString(bytes);
                _json.DeserializeObject(text);

                string primary = GetProfilesFilePath();
                if (!string.IsNullOrEmpty(primary))
                {
                    string parent = Path.GetDirectoryName(primary);
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                    WriteFileAtomic(primary, bytes);
                }

                string mirror = Path.Combine(_dataDir, "AureumAI_Profiles.json");
                if (!string.Equals(NormalizePath(primary), NormalizePath(mirror), StringComparison.OrdinalIgnoreCase))
                {
                    if (!Directory.Exists(_dataDir)) Directory.CreateDirectory(_dataDir);
                    WriteFileAtomic(mirror, bytes);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string GetProfilesFilePath()
        {
            string userAi = GetCurrentUserAiDir();
            if (!string.IsNullOrEmpty(userAi) && Directory.Exists(userAi))
            {
                return Path.Combine(userAi, "AureumAI_Profiles.json");
            }
            return Path.Combine(_dataDir, "AureumAI_Profiles.json");
        }

        private bool CreateDesktopShortcut(out string errorMessage)
        {
            errorMessage = "";
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnkPath = Path.Combine(desktop, "AureumTools.lnk");
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { _exePath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(_exePath) });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { _exePath + ",0" });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "AureumTools — Suite Tudo-em-Um para AureumRO" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private static void OpenBrowser(string url)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(url);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private static void CopyDirectoryRecursive(string sourceDir, string destDir)
        {
            if (!Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }
            string[] files = Directory.GetFiles(sourceDir);
            for (int i = 0; i < files.Length; i++)
            {
                string dst = Path.Combine(destDir, Path.GetFileName(files[i]));
                File.Copy(files[i], dst, true);
            }
            string[] dirs = Directory.GetDirectories(sourceDir);
            for (int i = 0; i < dirs.Length; i++)
            {
                string subName = Path.GetFileName(dirs[i]);
                CopyDirectoryRecursive(dirs[i], Path.Combine(destDir, subName));
            }
        }

        private static void ClearReadOnly(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                FileAttributes attrs = File.GetAttributes(path);
                if ((attrs & FileAttributes.ReadOnly) != 0)
                {
                    File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
                }
            }
            catch { }
        }

        private static void WriteFileAtomic(string path, byte[] bytes)
        {
            ClearReadOnly(path);
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            File.Copy(tmp, path, true);
            try { File.Delete(tmp); } catch { }
        }

        private static bool IsAllowedLuaFile(string name)
        {
            for (int i = 0; i < AllowedLuaFiles.Length; i++)
            {
                if (string.Equals(AllowedLuaFiles[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsConfigLuaFile(string name)
        {
            for (int i = 0; i < ConfigLuaFiles.Length; i++)
            {
                if (string.Equals(ConfigLuaFiles[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            try
            {
                return Path.GetFullPath(path.Trim()).TrimEnd('\\', '/');
            }
            catch
            {
                return path.Trim().TrimEnd('\\', '/');
            }
        }

        private static byte[] ReadBodyBytes(HttpListenerRequest req)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[16384];
                int n;
                while ((n = req.InputStream.Read(buf, 0, buf.Length)) > 0)
                {
                    ms.Write(buf, 0, n);
                }
                return ms.ToArray();
            }
        }

        private static string ReadBodyText(HttpListenerRequest req)
        {
            byte[] bytes = ReadBodyBytes(req);
            return bytes.Length > 0 ? Utf8NoBom.GetString(bytes) : "";
        }

        private Dictionary<string, object> ParseJsonObject(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new Dictionary<string, object>();
            try
            {
                Dictionary<string, object> d = _json.Deserialize<Dictionary<string, object>>(raw);
                return d ?? new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object>();
            }
        }

        private void WriteJson(HttpListenerResponse res, int statusCode, object obj)
        {
            string json = _json.Serialize(obj);
            WriteBytes(res, statusCode, "application/json; charset=utf-8", Utf8NoBom.GetBytes(json));
        }

        private void WriteError(HttpListenerResponse res, int statusCode, string message)
        {
            Dictionary<string, object> err = new Dictionary<string, object>();
            err["ok"] = false;
            err["error"] = message ?? "Erro desconhecido";
            WriteJson(res, statusCode, err);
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
}

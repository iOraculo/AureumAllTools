using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace _4RTools.Model.AureumVoter
{
    public sealed class CdpBrowser : IDisposable
    {
        private readonly Process _process;
        private readonly string _userDataDir;
        private readonly ClientWebSocket _ws;
        private readonly CancellationTokenSource _cts;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly ConcurrentDictionary<int, TaskCompletionSource<Dictionary<string, object>>> _pending =
            new ConcurrentDictionary<int, TaskCompletionSource<Dictionary<string, object>>>();
        private readonly ConcurrentDictionary<string, int> _lastDocumentStatusByFrame =
            new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        private readonly JavaScriptSerializer _json;
        private int _nextId;
        private volatile bool _disposed;

        private CdpBrowser(Process process, string userDataDir, ClientWebSocket ws, CancellationTokenSource cts)
        {
            _process = process;
            _userDataDir = userDataDir;
            _ws = ws;
            _cts = cts;
            _json = VoterConfig.CreateSerializer();

            Task.Run(delegate { return ReceiveLoopAsync(); });
        }

        public static string FindBrowserExecutable(string navegador, out string friendlyName)
        {
            string norm = (navegador ?? "auto").Trim().ToLowerInvariant();
            List<KeyValuePair<string, string[]>> candidates = new List<KeyValuePair<string, string[]>>();

            if (norm == "auto")
            {
                candidates.Add(new KeyValuePair<string, string[]>("Microsoft Edge", GetEdgePaths()));
                candidates.Add(new KeyValuePair<string, string[]>("Google Chrome", GetChromePaths()));
                candidates.Add(new KeyValuePair<string, string[]>("Chromium", GetChromiumPaths()));
            }
            else if (norm == "msedge")
            {
                candidates.Add(new KeyValuePair<string, string[]>("Microsoft Edge", GetEdgePaths()));
            }
            else if (norm == "chrome")
            {
                candidates.Add(new KeyValuePair<string, string[]>("Google Chrome", GetChromePaths()));
            }
            else if (norm == "chromium")
            {
                candidates.Add(new KeyValuePair<string, string[]>("Chromium", GetChromiumPaths()));
            }
            else
            {
                throw new ArgumentException("Navegador invalido: '" + navegador + "'. Use: auto, msedge, chrome ou chromium.");
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                string[] paths = candidates[i].Value;
                for (int j = 0; j < paths.Length; j++)
                {
                    if (!string.IsNullOrEmpty(paths[j]) && File.Exists(paths[j]))
                    {
                        friendlyName = candidates[i].Key;
                        return paths[j];
                    }
                }
            }

            friendlyName = string.Empty;
            return null;
        }

        private static string[] GetEdgePaths()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return new string[]
            {
                ReadAppPathFromRegistry("msedge.exe"),
                Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(localApp, @"Microsoft\Edge\Application\msedge.exe")
            };
        }

        private static string[] GetChromePaths()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return new string[]
            {
                ReadAppPathFromRegistry("chrome.exe"),
                Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(localApp, @"Google\Chrome\Application\chrome.exe")
            };
        }

        private static string[] GetChromiumPaths()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return new string[]
            {
                Path.Combine(localApp, @"Chromium\Application\chrome.exe"),
                Path.Combine(pf, @"Chromium\Application\chrome.exe")
            };
        }

        private static string ReadAppPathFromRegistry(string exeName)
        {
            string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exeName;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(subKey))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(null);
                        if (v != null && File.Exists(v.ToString())) return v.ToString();
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(subKey))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(null);
                        if (v != null && File.Exists(v.ToString())) return v.ToString();
                    }
                }
            }
            catch { }

            return null;
        }

        private static int ReserveFreePort()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        public static async Task<CdpBrowser> LaunchAsync(bool headless, string navegador, Action<string, string> log)
        {
            string friendlyName;
            string exePath = FindBrowserExecutable(navegador, out friendlyName);
            if (string.IsNullOrEmpty(exePath))
            {
                throw new InvalidOperationException(
                    "Nenhum navegador compativel encontrado (Edge, Chrome ou Chromium). " +
                    "Instale o Microsoft Edge ou Google Chrome neste computador.");
            }

            int port = ReserveFreePort();
            string userDataDir = Path.Combine(Path.GetTempPath(), "AureumVoter_cdp_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(userDataDir);

            StringBuilder args = new StringBuilder();
            args.Append("--remote-debugging-port=").Append(port);
            args.Append(" --user-data-dir=\"").Append(userDataDir).Append('"');
            args.Append(" --no-first-run --no-default-browser-check --disable-popup-blocking");
            args.Append(" --disable-background-networking --disable-sync --metrics-recording-only");
            args.Append(" --window-size=1280,900");
            if (headless)
            {
                args.Append(" --headless=new --disable-gpu");
            }

            ProcessStartInfo psi = new ProcessStartInfo(exePath, args.ToString());
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            Process proc = Process.Start(psi);

            try
            {
                string wsUrl = await WaitForWebSocketUrlAsync(port, proc, 15000).ConfigureAwait(false);
                ClientWebSocket ws = new ClientWebSocket();
                CancellationTokenSource cts = new CancellationTokenSource();
                await ws.ConnectAsync(new Uri(wsUrl), cts.Token).ConfigureAwait(false);

                if (log != null)
                {
                    log("INFO", "Navegador iniciado: " + friendlyName);
                }
                return new CdpBrowser(proc, userDataDir, ws, cts);
            }
            catch
            {
                try { if (proc != null && !proc.HasExited) proc.Kill(); } catch { }
                try { if (proc != null) proc.Dispose(); } catch { }
                TryDeleteDirectory(userDataDir);
                throw;
            }
        }

        private static async Task<string> WaitForWebSocketUrlAsync(int port, Process proc, int timeoutMs)
        {
            string versionUrl = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture) + "/json/version";
            JavaScriptSerializer js = VoterConfig.CreateSerializer();
            Stopwatch sw = Stopwatch.StartNew();

            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (proc != null && proc.HasExited)
                {
                    throw new InvalidOperationException("O navegador encerrou inesperadamente ao iniciar o modo CDP.");
                }

                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(versionUrl);
                    req.Timeout = 1000;
                    req.ReadWriteTimeout = 1000;
                    using (HttpWebResponse resp = (HttpWebResponse)await req.GetResponseAsync().ConfigureAwait(false))
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string body = await sr.ReadToEndAsync().ConfigureAwait(false);
                        Dictionary<string, object> data = js.Deserialize<Dictionary<string, object>>(body);
                        object wsObj;
                        if (data != null && data.TryGetValue("webSocketDebuggerUrl", out wsObj) && wsObj != null)
                        {
                            string url = wsObj.ToString();
                            if (!string.IsNullOrEmpty(url))
                            {
                                return url;
                            }
                        }
                    }
                }
                catch
                {
                }

                await Task.Delay(200).ConfigureAwait(false);
            }

            throw new TimeoutException("Tempo limite ao conectar ao navegador via Chrome DevTools Protocol.");
        }

        private async Task ReceiveLoopAsync()
        {
            byte[] buffer = new byte[16384];
            try
            {
                while (!_disposed && _ws.State == WebSocketState.Open && !_cts.IsCancellationRequested)
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        WebSocketReceiveResult result;
                        do
                        {
                            result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token).ConfigureAwait(false);
                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                return;
                            }
                            if (result.Count > 0)
                            {
                                ms.Write(buffer, 0, result.Count);
                            }
                        }
                        while (!result.EndOfMessage);

                        string raw = Encoding.UTF8.GetString(ms.ToArray());
                        if (string.IsNullOrEmpty(raw)) continue;

                        Dictionary<string, object> msg = null;
                        try
                        {
                            msg = _json.Deserialize<Dictionary<string, object>>(raw);
                        }
                        catch
                        {
                            continue;
                        }
                        if (msg == null) continue;

                        object idObj;
                        if (msg.TryGetValue("id", out idObj) && idObj != null)
                        {
                            int id = Convert.ToInt32(idObj, CultureInfo.InvariantCulture);
                            TaskCompletionSource<Dictionary<string, object>> tcs;
                            if (_pending.TryRemove(id, out tcs))
                            {
                                object errObj;
                                if (msg.TryGetValue("error", out errObj) && errObj is IDictionary<string, object>)
                                {
                                    IDictionary<string, object> errDict = (IDictionary<string, object>)errObj;
                                    string errMsg = VoterConfig.GetString(errDict, "message", "Erro CDP desconhecido");
                                    tcs.TrySetException(new InvalidOperationException("CDP erro: " + errMsg));
                                }
                                else
                                {
                                    tcs.TrySetResult(msg);
                                }
                            }
                        }
                        else
                        {
                            HandleEvent(msg);
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                foreach (KeyValuePair<int, TaskCompletionSource<Dictionary<string, object>>> pair in _pending)
                {
                    TaskCompletionSource<Dictionary<string, object>> removed;
                    if (_pending.TryRemove(pair.Key, out removed))
                    {
                        removed.TrySetCanceled();
                    }
                }
            }
        }

        private void HandleEvent(Dictionary<string, object> msg)
        {
            string method = VoterConfig.GetString(msg, "method", "");
            if (method == "Network.responseReceived")
            {
                object paramsObj;
                if (msg.TryGetValue("params", out paramsObj) && paramsObj is IDictionary<string, object>)
                {
                    IDictionary<string, object> p = (IDictionary<string, object>)paramsObj;
                    string type = VoterConfig.GetString(p, "type", "");
                    if (string.Equals(type, "Document", StringComparison.OrdinalIgnoreCase))
                    {
                        string frameId = VoterConfig.GetString(p, "frameId", "");
                        object respObj;
                        if (!string.IsNullOrEmpty(frameId) && p.TryGetValue("response", out respObj) && respObj is IDictionary<string, object>)
                        {
                            int status = VoterConfig.GetInt((IDictionary<string, object>)respObj, "status", 0);
                            if (status > 0)
                            {
                                _lastDocumentStatusByFrame[frameId] = status;
                            }
                        }
                    }
                }
            }
        }

        internal int? GetLastDocumentStatus(string frameId)
        {
            int status;
            if (!string.IsNullOrEmpty(frameId) && _lastDocumentStatusByFrame.TryGetValue(frameId, out status))
            {
                return status;
            }
            return null;
        }

        internal void ClearDocumentStatus(string frameId)
        {
            int removed;
            if (!string.IsNullOrEmpty(frameId))
            {
                _lastDocumentStatusByFrame.TryRemove(frameId, out removed);
            }
        }

        public async Task<Dictionary<string, object>> SendCommandAsync(
            string method,
            Dictionary<string, object> parameters = null,
            string sessionId = null,
            int timeoutMs = 15000)
        {
            if (_disposed || _ws.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("Conexao CDP com o navegador esta fechada.");
            }

            int id = Interlocked.Increment(ref _nextId);
            TaskCompletionSource<Dictionary<string, object>> tcs =
                new TaskCompletionSource<Dictionary<string, object>>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[id] = tcs;

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["id"] = id;
            payload["method"] = method;
            if (parameters != null)
            {
                payload["params"] = parameters;
            }
            if (!string.IsNullOrEmpty(sessionId))
            {
                payload["sessionId"] = sessionId;
            }

            string jsonText = _json.Serialize(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(jsonText);

            try
            {
                await _sendLock.WaitAsync(_cts.Token).ConfigureAwait(false);
                try
                {
                    await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token).ConfigureAwait(false);
                }
                finally
                {
                    _sendLock.Release();
                }

                Task completed = await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs)).ConfigureAwait(false);
                if (completed != tcs.Task)
                {
                    TaskCompletionSource<Dictionary<string, object>> dummy;
                    _pending.TryRemove(id, out dummy);
                    throw new TimeoutException("Timeout no comando CDP: " + method);
                }

                Dictionary<string, object> response = await tcs.Task.ConfigureAwait(false);
                object resultObj;
                if (response != null && response.TryGetValue("result", out resultObj) && resultObj is Dictionary<string, object>)
                {
                    return (Dictionary<string, object>)resultObj;
                }
                return new Dictionary<string, object>();
            }
            catch
            {
                TaskCompletionSource<Dictionary<string, object>> dummy;
                _pending.TryRemove(id, out dummy);
                throw;
            }
        }

        public async Task<CdpPage> CreateIsolatedPageAsync(bool headless, bool optimizeHeadless, int defaultTimeoutMs)
        {
            Dictionary<string, object> ctxParams = new Dictionary<string, object>();
            ctxParams["disposeOnDetach"] = true;
            Dictionary<string, object> ctxRes = await SendCommandAsync("Target.createBrowserContext", ctxParams).ConfigureAwait(false);
            string browserContextId = VoterConfig.GetString(ctxRes, "browserContextId", "");

            Dictionary<string, object> targetParams = new Dictionary<string, object>();
            targetParams["url"] = "about:blank";
            targetParams["width"] = 1280;
            targetParams["height"] = 900;
            if (!string.IsNullOrEmpty(browserContextId))
            {
                targetParams["browserContextId"] = browserContextId;
            }
            Dictionary<string, object> targetRes = await SendCommandAsync("Target.createTarget", targetParams).ConfigureAwait(false);
            string targetId = VoterConfig.GetString(targetRes, "targetId", "");

            Dictionary<string, object> attachParams = new Dictionary<string, object>();
            attachParams["targetId"] = targetId;
            attachParams["flatten"] = true;
            Dictionary<string, object> attachRes = await SendCommandAsync("Target.attachToTarget", attachParams).ConfigureAwait(false);
            string sessionId = VoterConfig.GetString(attachRes, "sessionId", "");

            await SendCommandAsync("Page.enable", null, sessionId).ConfigureAwait(false);
            await SendCommandAsync("Runtime.enable", null, sessionId).ConfigureAwait(false);
            await SendCommandAsync("Network.enable", null, sessionId).ConfigureAwait(false);

            if (headless && optimizeHeadless)
            {
                Dictionary<string, object> blockParams = new Dictionary<string, object>();
                blockParams["urls"] = new string[]
                {
                    "*.png", "*.jpg", "*.jpeg", "*.gif", "*.webp", "*.svg", "*.ico",
                    "*.woff", "*.woff2", "*.ttf", "*.otf", "*.mp4", "*.webm", "*.mp3"
                };
                try
                {
                    await SendCommandAsync("Network.setBlockedURLs", blockParams, sessionId).ConfigureAwait(false);
                }
                catch
                {
                }
            }

            return new CdpPage(this, browserContextId, targetId, sessionId, defaultTimeoutMs);
        }

        public async Task CloseExtraTargetsAsync(string browserContextId, string keepTargetId)
        {
            try
            {
                Dictionary<string, object> res = await SendCommandAsync("Target.getTargets").ConfigureAwait(false);
                IEnumerable infos = VoterConfig.GetEnumerable(res, "targetInfos");
                if (infos == null) return;

                foreach (object item in infos)
                {
                    IDictionary<string, object> info = item as IDictionary<string, object>;
                    if (info == null) continue;
                    string ctxId = VoterConfig.GetString(info, "browserContextId", "");
                    string tId = VoterConfig.GetString(info, "targetId", "");
                    string type = VoterConfig.GetString(info, "type", "");
                    if (string.Equals(type, "page", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(ctxId, browserContextId, StringComparison.Ordinal)
                        && !string.Equals(tId, keepTargetId, StringComparison.Ordinal))
                    {
                        Dictionary<string, object> p = new Dictionary<string, object>();
                        p["targetId"] = tId;
                        try { await SendCommandAsync("Target.closeTarget", p).ConfigureAwait(false); } catch { }
                    }
                }
            }
            catch
            {
            }
        }

        public async Task DisposeBrowserContextAsync(string browserContextId)
        {
            if (string.IsNullOrEmpty(browserContextId)) return;
            try
            {
                Dictionary<string, object> p = new Dictionary<string, object>();
                p["browserContextId"] = browserContextId;
                await SendCommandAsync("Target.disposeBrowserContext", p, null, 5000).ConfigureAwait(false);
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _cts.Cancel(); } catch { }
            try
            {
                if (_ws.State == WebSocketState.Open)
                {
                    _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).Wait(1000);
                }
            }
            catch { }
            try { _ws.Dispose(); } catch { }
            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(2000);
                }
            }
            catch { }
            try { if (_process != null) _process.Dispose(); } catch { }
            try { _cts.Dispose(); } catch { }
            try { _sendLock.Dispose(); } catch { }
            TryDeleteDirectory(_userDataDir);
        }

        private static void TryDeleteDirectory(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            try { Directory.Delete(path, true); } catch { }
        }
    }

    public sealed class CdpPage
    {
        private readonly CdpBrowser _browser;
        private readonly string _browserContextId;
        private readonly string _targetId;
        private readonly string _sessionId;
        private readonly int _defaultTimeoutMs;
        private string _mainFrameId = string.Empty;

        public string BrowserContextId { get { return _browserContextId; } }
        public string TargetId { get { return _targetId; } }

        internal CdpPage(CdpBrowser browser, string browserContextId, string targetId, string sessionId, int defaultTimeoutMs)
        {
            _browser = browser;
            _browserContextId = browserContextId;
            _targetId = targetId;
            _sessionId = sessionId;
            _defaultTimeoutMs = defaultTimeoutMs;
        }

        public async Task<int?> NavigateAsync(string url, int timeoutMs)
        {
            if (!string.IsNullOrEmpty(_mainFrameId))
            {
                _browser.ClearDocumentStatus(_mainFrameId);
            }

            Dictionary<string, object> p = new Dictionary<string, object>();
            p["url"] = url;
            Dictionary<string, object> navRes = await _browser.SendCommandAsync("Page.navigate", p, _sessionId, timeoutMs).ConfigureAwait(false);
            string errText = VoterConfig.GetString(navRes, "errorText", "");
            if (!string.IsNullOrEmpty(errText))
            {
                throw new InvalidOperationException("Falha ao navegar para " + url + ": " + errText);
            }
            string frameId = VoterConfig.GetString(navRes, "frameId", "");
            if (!string.IsNullOrEmpty(frameId))
            {
                _mainFrameId = frameId;
            }

            await WaitForDomContentLoadedAsync(timeoutMs).ConfigureAwait(false);
            return _browser.GetLastDocumentStatus(_mainFrameId);
        }

        public async Task ReloadAsync(int timeoutMs)
        {
            await _browser.SendCommandAsync("Page.reload", null, _sessionId, timeoutMs).ConfigureAwait(false);
            await WaitForDomContentLoadedAsync(timeoutMs).ConfigureAwait(false);
        }

        public async Task WaitForDomContentLoadedAsync(int timeoutMs)
        {
            await WaitForJsConditionAsync(
                "document.readyState === 'interactive' || document.readyState === 'complete'",
                timeoutMs,
                200).ConfigureAwait(false);
        }

        public async Task WaitForLoadCompleteAsync(int timeoutMs)
        {
            try
            {
                await WaitForJsConditionAsync("document.readyState === 'complete'", timeoutMs, 250).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
            }
        }

        public async Task BringToFrontAsync()
        {
            try
            {
                await _browser.SendCommandAsync("Page.bringToFront", null, _sessionId, 5000).ConfigureAwait(false);
            }
            catch
            {
            }
        }

        public async Task<object> EvaluateRawAsync(string expression, int timeoutMs = -1)
        {
            int t = timeoutMs > 0 ? timeoutMs : _defaultTimeoutMs;
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["expression"] = expression;
            p["returnByValue"] = true;
            p["awaitPromise"] = true;

            Dictionary<string, object> res = await _browser.SendCommandAsync("Runtime.evaluate", p, _sessionId, t).ConfigureAwait(false);
            object exObj;
            if (res.TryGetValue("exceptionDetails", out exObj) && exObj is IDictionary<string, object>)
            {
                IDictionary<string, object> exDict = (IDictionary<string, object>)exObj;
                string text = VoterConfig.GetString(exDict, "text", "Erro JS");
                throw new InvalidOperationException("JS error: " + text);
            }

            object resultObj;
            if (res.TryGetValue("result", out resultObj) && resultObj is IDictionary<string, object>)
            {
                IDictionary<string, object> rDict = (IDictionary<string, object>)resultObj;
                object valueObj;
                if (rDict.TryGetValue("value", out valueObj))
                {
                    return valueObj;
                }
            }
            return null;
        }

        public async Task<string> GetUrlAsync()
        {
            object val = await EvaluateRawAsync("window.location.href", 5000).ConfigureAwait(false);
            return val != null ? val.ToString() : string.Empty;
        }

        public async Task<string> GetBodyTextAsync()
        {
            object val = await EvaluateRawAsync("document.body ? (document.body.innerText || '') : ''", 10000).ConfigureAwait(false);
            return val != null ? val.ToString() : string.Empty;
        }

        public async Task WaitForJsConditionAsync(string jsBoolExpression, int timeoutMs, int pollMs = 250)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    object val = await EvaluateRawAsync("Boolean(" + jsBoolExpression + ")", Math.Min(timeoutMs, 5000)).ConfigureAwait(false);
                    if (val is bool && (bool)val)
                    {
                        return;
                    }
                }
                catch
                {
                }
                await Task.Delay(pollMs).ConfigureAwait(false);
            }
            throw new TimeoutException("Timeout aguardando condicao na pagina.");
        }

        public async Task<bool> TrustedClickByJsAsync(string jsGetElementExpr)
        {
            string script = @"(function() {
                var el = " + jsGetElementExpr + @";
                if (!el) return { found: false };
                el.scrollIntoView({ block: 'center', inline: 'center' });
                var rect = el.getBoundingClientRect();
                if (rect.width <= 0 || rect.height <= 0) return { found: false };
                return { found: true, x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 };
            })()";

            object raw = await EvaluateRawAsync(script, _defaultTimeoutMs).ConfigureAwait(false);
            IDictionary<string, object> info = raw as IDictionary<string, object>;
            if (info == null || !VoterConfig.GetBool(info, "found", false))
            {
                return false;
            }

            double x = VoterConfig.GetDouble(info, "x", 0);
            double y = VoterConfig.GetDouble(info, "y", 0);

            await DispatchMouseEventAsync("mouseMoved", x, y, "none", 0).ConfigureAwait(false);
            await DispatchMouseEventAsync("mousePressed", x, y, "left", 1).ConfigureAwait(false);
            await DispatchMouseEventAsync("mouseReleased", x, y, "left", 1).ConfigureAwait(false);
            return true;
        }

        private async Task DispatchMouseEventAsync(string type, double x, double y, string button, int clickCount)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["type"] = type;
            p["x"] = x;
            p["y"] = y;
            p["button"] = button;
            p["clickCount"] = clickCount;
            await _browser.SendCommandAsync("Input.dispatchMouseEvent", p, _sessionId, 5000).ConfigureAwait(false);
        }

        public async Task<bool> SetInputValueAsync(string jsGetElementExpr, string value)
        {
            string escaped = VoterConfig.CreateSerializer().Serialize(value ?? string.Empty);
            string script = @"(function(val) {
                var el = " + jsGetElementExpr + @";
                if (!el) return false;
                el.scrollIntoView({ block: 'center' });
                el.focus();
                var proto = window.HTMLInputElement && window.HTMLInputElement.prototype;
                var desc = proto ? Object.getOwnPropertyDescriptor(proto, 'value') : null;
                if (desc && desc.set) {
                    desc.set.call(el, val);
                } else {
                    el.value = val;
                }
                el.dispatchEvent(new Event('input', { bubbles: true }));
                el.dispatchEvent(new Event('change', { bubbles: true }));
                return true;
            })(" + escaped + ")";

            object res = await EvaluateRawAsync(script, _defaultTimeoutMs).ConfigureAwait(false);
            return res is bool && (bool)res;
        }

        public async Task ScrollByAsync(int deltaY)
        {
            await EvaluateRawAsync("window.scrollBy(0, " + deltaY.ToString(CultureInfo.InvariantCulture) + "); true;", 5000).ConfigureAwait(false);
        }

        public async Task<string> CaptureScreenshotAsync(string filePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                Dictionary<string, object> p = new Dictionary<string, object>();
                p["format"] = "png";
                Dictionary<string, object> res = await _browser.SendCommandAsync("Page.captureScreenshot", p, _sessionId, 10000).ConfigureAwait(false);
                string b64 = VoterConfig.GetString(res, "data", "");
                if (string.IsNullOrEmpty(b64))
                {
                    return null;
                }
                byte[] bytes = Convert.FromBase64String(b64);
                File.WriteAllBytes(filePath, bytes);
                return filePath;
            }
            catch
            {
                return null;
            }
        }
    }
}

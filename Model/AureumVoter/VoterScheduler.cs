using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace _4RTools.Model.AureumVoter
{
    public static class VoterScheduler
    {
        public const string TaskName = "AureumVoter_12h";
        private static readonly Regex TimePattern = new Regex(@"^([01]\d|2[0-3]):([0-5]\d)$", RegexOptions.Compiled);
        private static readonly Regex XmlBoundaryPattern = new Regex(@"<StartBoundary>[^<]*T(\d{2}):(\d{2})", RegexOptions.Compiled);
        private static readonly Regex LineTimePattern = new Regex(@"(\d{1,2}):(\d{2})", RegexOptions.Compiled);

        public static void Calculate12hTimes(string initialTime, out string h1, out string h2)
        {
            string trimmed = (initialTime ?? string.Empty).Trim();
            Match m = TimePattern.Match(trimmed);
            if (!m.Success)
            {
                throw new ArgumentException("Horario invalido. Use o formato HH:MM (ex.: 08:00).");
            }
            int hour = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int minute = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            int secondHour = (hour + 12) % 24;
            h1 = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hour, minute);
            h2 = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", secondHour, minute);
        }

        public static string BuildCronExample12h(string initialTime, string exePath, string configPath, string statusPath)
        {
            string h1, h2;
            Calculate12hTimes(initialTime, out h1, out h2);
            string[] p1 = h1.Split(':');
            string[] p2 = h2.Split(':');
            string args, workDir;
            BuildScheduledCommand(exePath, configPath, statusPath, out args, out workDir);
            string cmd = "\"" + exePath + "\" " + args;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1},{2} * * * {3}",
                int.Parse(p1[1], CultureInfo.InvariantCulture),
                int.Parse(p1[0], CultureInfo.InvariantCulture),
                int.Parse(p2[0], CultureInfo.InvariantCulture),
                cmd);
        }

        public static void BuildScheduledCommand(
            string exePath,
            string configPath,
            string statusPath,
            out string arguments,
            out string workDir)
        {
            string fullExe = Path.GetFullPath(exePath);
            string fullCfg = Path.GetFullPath(configPath);
            string fullStatus = Path.GetFullPath(statusPath);
            workDir = Path.GetDirectoryName(fullExe);

            StringBuilder sb = new StringBuilder();
            sb.Append("--voter --headless --sem-pausa --config \"");
            sb.Append(fullCfg);
            sb.Append("\"");
            if (!string.Equals(fullStatus, Path.GetFullPath(VoterConfig.DefaultStatusPath), StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(" --status-file \"");
                sb.Append(fullStatus);
                sb.Append("\"");
            }
            arguments = sb.ToString();
        }

        public static string NextStartBoundary(string hhmm, DateTime referenceNow)
        {
            string[] parts = hhmm.Split(':');
            int hh = int.Parse(parts[0], CultureInfo.InvariantCulture);
            int mm = int.Parse(parts[1], CultureInfo.InvariantCulture);
            DateTime candidate = new DateTime(referenceNow.Year, referenceNow.Month, referenceNow.Day, hh, mm, 0);
            if (candidate <= referenceNow)
            {
                candidate = candidate.AddDays(1);
            }
            return candidate.ToString("yyyy-MM-ddTHH:mm:00", CultureInfo.InvariantCulture);
        }

        public static string GenerateTaskXml(
            string initialTime,
            string exePath,
            string configPath,
            string statusPath,
            DateTime? referenceNow = null)
        {
            string h1, h2;
            Calculate12hTimes(initialTime, out h1, out h2);
            string args, workDir;
            BuildScheduledCommand(exePath, configPath, statusPath, out args, out workDir);

            DateTime refTime = referenceNow.HasValue ? referenceNow.Value : DateTime.Now;
            string start1 = NextStartBoundary(h1, refTime);
            string start2 = NextStartBoundary(h2, refTime);
            string fullExe = Path.GetFullPath(exePath);

            StringBuilder xml = new StringBuilder();
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-16\"?>");
            xml.AppendLine("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">");
            xml.AppendLine("  <RegistrationInfo>");
            xml.AppendLine("    <Description>Executa o AureumTools Auto-Voter automaticamente duas vezes ao dia (" + h1 + " e " + h2 + ").</Description>");
            xml.AppendLine("  </RegistrationInfo>");
            xml.AppendLine("  <Triggers>");
            xml.AppendLine("    <CalendarTrigger>");
            xml.AppendLine("      <StartBoundary>" + start1 + "</StartBoundary>");
            xml.AppendLine("      <Enabled>true</Enabled>");
            xml.AppendLine("      <ScheduleByDay>");
            xml.AppendLine("        <DaysInterval>1</DaysInterval>");
            xml.AppendLine("      </ScheduleByDay>");
            xml.AppendLine("    </CalendarTrigger>");
            xml.AppendLine("    <CalendarTrigger>");
            xml.AppendLine("      <StartBoundary>" + start2 + "</StartBoundary>");
            xml.AppendLine("      <Enabled>true</Enabled>");
            xml.AppendLine("      <ScheduleByDay>");
            xml.AppendLine("        <DaysInterval>1</DaysInterval>");
            xml.AppendLine("      </ScheduleByDay>");
            xml.AppendLine("    </CalendarTrigger>");
            xml.AppendLine("  </Triggers>");
            xml.AppendLine("  <Principals>");
            xml.AppendLine("    <Principal id=\"Author\">");
            xml.AppendLine("      <LogonType>InteractiveToken</LogonType>");
            xml.AppendLine("      <RunLevel>LeastPrivilege</RunLevel>");
            xml.AppendLine("    </Principal>");
            xml.AppendLine("  </Principals>");
            xml.AppendLine("  <Settings>");
            xml.AppendLine("    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>");
            xml.AppendLine("    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>");
            xml.AppendLine("    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>");
            xml.AppendLine("    <AllowHardTerminate>true</AllowHardTerminate>");
            xml.AppendLine("    <StartWhenAvailable>true</StartWhenAvailable>");
            xml.AppendLine("    <RunOnlyIfNetworkAvailable>true</RunOnlyIfNetworkAvailable>");
            xml.AppendLine("    <Enabled>true</Enabled>");
            xml.AppendLine("    <Hidden>false</Hidden>");
            xml.AppendLine("    <ExecutionTimeLimit>PT1H</ExecutionTimeLimit>");
            xml.AppendLine("  </Settings>");
            xml.AppendLine("  <Actions Context=\"Author\">");
            xml.AppendLine("    <Exec>");
            xml.AppendLine("      <Command>" + SecurityElement.Escape(fullExe) + "</Command>");
            xml.AppendLine("      <Arguments>" + SecurityElement.Escape(args) + "</Arguments>");
            xml.AppendLine("      <WorkingDirectory>" + SecurityElement.Escape(workDir) + "</WorkingDirectory>");
            xml.AppendLine("    </Exec>");
            xml.AppendLine("  </Actions>");
            xml.AppendLine("</Task>");
            return xml.ToString();
        }

        public static Dictionary<string, object> QuerySchedule(
            string exePath,
            string configPath,
            string statusPath,
            string defaultTime = "08:00")
        {
            string h1, h2;
            Calculate12hTimes(defaultTime, out h1, out h2);
            string args, workDir;
            BuildScheduledCommand(exePath, configPath, statusPath, out args, out workDir);

            Dictionary<string, object> info = new Dictionary<string, object>(StringComparer.Ordinal);
            info["suportado_nativo"] = true;
            info["sistema"] = "Windows";
            info["nome_tarefa"] = TaskName;
            info["ativo"] = false;
            info["hora_inicial"] = h1;
            info["horarios"] = new string[] { h1, h2 };
            info["proxima_execucao"] = null;
            info["ultima_execucao"] = null;
            info["comando"] = "\"" + Path.GetFullPath(exePath) + "\" " + args;
            info["cron_exemplo"] = BuildCronExample12h(h1, exePath, configPath, statusPath);

            int rc;
            string stdout, stderr;
            try
            {
                RunSchtasks(new string[] { "/Query", "/TN", TaskName, "/FO", "LIST", "/V" }, 10000, out rc, out stdout, out stderr);
            }
            catch (Exception ex)
            {
                info["erro"] = ex.Message;
                return info;
            }

            if (rc != 0)
            {
                return info;
            }

            info["ativo"] = true;
            bool gotTimesFromXml = false;

            try
            {
                int rcXml;
                string xmlOut, xmlErr;
                RunSchtasks(new string[] { "/Query", "/TN", TaskName, "/XML" }, 10000, out rcXml, out xmlOut, out xmlErr);
                if (rcXml == 0 && !string.IsNullOrEmpty(xmlOut))
                {
                    Match mXml = XmlBoundaryPattern.Match(xmlOut);
                    if (mXml.Success)
                    {
                        string x1, x2;
                        Calculate12hTimes(mXml.Groups[1].Value + ":" + mXml.Groups[2].Value, out x1, out x2);
                        info["hora_inicial"] = x1;
                        info["horarios"] = new string[] { x1, x2 };
                        gotTimesFromXml = true;
                    }
                }
            }
            catch
            {
            }

            if (!string.IsNullOrEmpty(stdout))
            {
                string[] lines = stdout.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    int colonIdx = lines[i].IndexOf(':');
                    if (colonIdx <= 0) continue;

                    string keyNorm = lines[i].Substring(0, colonIdx).Trim().ToLowerInvariant();
                    string valClean = lines[i].Substring(colonIdx + 1).Trim();

                    if (!gotTimesFromXml && (keyNorm.Contains("hora de início") || keyNorm.Contains("hora de inicio") || keyNorm.Contains("start time")))
                    {
                        Match tm = LineTimePattern.Match(valClean);
                        if (tm.Success)
                        {
                            int hh = int.Parse(tm.Groups[1].Value, CultureInfo.InvariantCulture);
                            int mm = int.Parse(tm.Groups[2].Value, CultureInfo.InvariantCulture);
                            if (hh >= 0 && hh <= 23 && mm >= 0 && mm < 60)
                            {
                                string x1, x2;
                                Calculate12hTimes(string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hh, mm), out x1, out x2);
                                info["hora_inicial"] = x1;
                                info["horarios"] = new string[] { x1, x2 };
                                gotTimesFromXml = true;
                            }
                        }
                    }
                    else if (keyNorm.Contains("próxima execução") || keyNorm.Contains("proxima execucao") || keyNorm.Contains("next run time"))
                    {
                        object cur = info["proxima_execucao"];
                        string curStr = cur != null ? cur.ToString() : string.Empty;
                        if ((string.IsNullOrEmpty(curStr) || string.Equals(curStr, "N/A", StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrEmpty(valClean))
                        {
                            info["proxima_execucao"] = valClean;
                        }
                    }
                    else if (keyNorm.Contains("última execução") || keyNorm.Contains("ultima execucao") || keyNorm.Contains("last run time"))
                    {
                        object cur = info["ultima_execucao"];
                        string curStr = cur != null ? cur.ToString() : string.Empty;
                        if ((string.IsNullOrEmpty(curStr) || string.Equals(curStr, "N/A", StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrEmpty(valClean))
                        {
                            info["ultima_execucao"] = valClean;
                        }
                    }
                }
            }

            return info;
        }

        public static Dictionary<string, object> Configure12hSchedule(
            string exePath,
            string configPath,
            string statusPath,
            string initialTime)
        {
            string h1, h2;
            Calculate12hTimes(initialTime, out h1, out h2);
            string xmlContent = GenerateTaskXml(h1, exePath, configPath, statusPath);
            string tmpXml = Path.Combine(Path.GetTempPath(), "AureumVoter_task_" + Guid.NewGuid().ToString("N") + ".xml");

            int rc;
            string stdout, stderr;
            try
            {
                File.WriteAllBytes(tmpXml, Encoding.Unicode.GetBytes(xmlContent));
                RunSchtasks(new string[] { "/Create", "/TN", TaskName, "/XML", tmpXml, "/F" }, 15000, out rc, out stdout, out stderr);
            }
            finally
            {
                try { if (File.Exists(tmpXml)) File.Delete(tmpXml); } catch { }
            }

            if (rc != 0)
            {
                string detail = !string.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : (!string.IsNullOrWhiteSpace(stdout) ? stdout.Trim() : "Erro desconhecido");
                throw new InvalidOperationException("Falha ao criar tarefa no Windows: " + detail);
            }

            Dictionary<string, object> info = QuerySchedule(exePath, configPath, statusPath, h1);
            info["ativo"] = true;
            info["hora_inicial"] = h1;
            info["horarios"] = new string[] { h1, h2 };
            return info;
        }

        public static Dictionary<string, object> Remove12hSchedule(
            string exePath,
            string configPath,
            string statusPath)
        {
            int rc;
            string stdout, stderr;
            RunSchtasks(new string[] { "/Delete", "/TN", TaskName, "/F" }, 15000, out rc, out stdout, out stderr);
            if (rc != 0)
            {
                string detail = (!string.IsNullOrWhiteSpace(stderr) ? stderr : (stdout ?? string.Empty)).Trim();
                string lower = detail.ToLowerInvariant();
                if (!lower.Contains("não pôde encontrar")
                    && !lower.Contains("nao pode encontrar")
                    && !lower.Contains("cannot find"))
                {
                    throw new InvalidOperationException("Falha ao remover tarefa no Windows: " + detail);
                }
            }

            return QuerySchedule(exePath, configPath, statusPath);
        }

        private static void RunSchtasks(string[] args, int timeoutMs, out int exitCode, out string stdout, out string stderr)
        {
            StringBuilder argBuilder = new StringBuilder();
            for (int i = 0; i < args.Length; i++)
            {
                if (i > 0) argBuilder.Append(' ');
                if (args[i].IndexOf(' ') >= 0 || args[i].Length == 0)
                {
                    argBuilder.Append('"').Append(args[i]).Append('"');
                }
                else
                {
                    argBuilder.Append(args[i]);
                }
            }

            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", argBuilder.ToString());
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Encoding oem = Encoding.GetEncoding(850);
            psi.StandardOutputEncoding = oem;
            psi.StandardErrorEncoding = oem;

            using (Process proc = Process.Start(psi))
            {
                string outText = proc.StandardOutput.ReadToEnd();
                string errText = proc.StandardError.ReadToEnd();
                if (!proc.WaitForExit(timeoutMs))
                {
                    try { proc.Kill(); } catch { }
                    throw new TimeoutException("Timeout ao executar schtasks.");
                }
                exitCode = proc.ExitCode;
                stdout = outText;
                stderr = errText;
            }
        }
    }
}

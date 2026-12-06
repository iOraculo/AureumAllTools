using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace _4RTools.Utils
{
    /// <summary>
    /// Reads files embedded under the LogicalName prefix "AureumBundle/" with a transparent
    /// fallback to the local "EmbeddedAssets/" folder during development or unit-test runs.
    /// </summary>
    public static class EmbeddedBundleReader
    {
        public const string ResourcePrefix = "AureumBundle/";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private static string NormalizeRelativePath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return string.Empty;
            }

            string normalized = relativePath.Replace('\\', '/').Trim();
            while (normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(1);
            }
            return normalized;
        }

        private static string FindDiskEmbeddedRoot()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (string.IsNullOrEmpty(baseDir))
            {
                return null;
            }

            DirectoryInfo current = new DirectoryInfo(baseDir);
            for (int depth = 0; depth <= 5 && current != null; depth++)
            {
                string candidate = Path.Combine(current.FullName, "EmbeddedAssets");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
                current = current.Parent;
            }

            return null;
        }

        private static string ResolveDiskPath(string normalizedRelativePath)
        {
            if (string.IsNullOrEmpty(normalizedRelativePath))
            {
                return null;
            }

            string root = FindDiskEmbeddedRoot();
            if (string.IsNullOrEmpty(root))
            {
                return null;
            }

            string fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
            string combined = Path.GetFullPath(Path.Combine(fullRoot, normalizedRelativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!combined.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(combined, fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return combined;
        }

        private static Stream OpenEmbeddedStream(string resourceName)
        {
            Assembly primary = typeof(EmbeddedBundleReader).Assembly;
            Stream stream = primary.GetManifestResourceStream(resourceName);
            if (stream != null)
            {
                return stream;
            }

            Assembly executing = Assembly.GetExecutingAssembly();
            if (executing != null && executing != primary)
            {
                stream = executing.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    return stream;
                }
            }

            return null;
        }

        public static byte[] ReadBytes(string relativePath)
        {
            string normalized = NormalizeRelativePath(relativePath);
            if (string.IsNullOrEmpty(normalized))
            {
                return null;
            }

            string resourceName = ResourcePrefix + normalized;
            using (Stream stream = OpenEmbeddedStream(resourceName))
            {
                if (stream != null)
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        stream.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }

            string diskPath = ResolveDiskPath(normalized);
            if (!string.IsNullOrEmpty(diskPath) && File.Exists(diskPath))
            {
                return File.ReadAllBytes(diskPath);
            }

            return null;
        }

        public static string ReadText(string relativePath)
        {
            byte[] bytes = ReadBytes(relativePath);
            if (bytes == null)
            {
                return null;
            }
            return Utf8NoBom.GetString(bytes);
        }

        public static List<string> ListFiles(string relativeDirectoryPrefix)
        {
            string normalizedPrefix = NormalizeRelativePath(relativeDirectoryPrefix);
            if (!string.IsNullOrEmpty(normalizedPrefix) && !normalizedPrefix.EndsWith("/", StringComparison.Ordinal))
            {
                normalizedPrefix += "/";
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> results = new List<string>();

            Assembly asm = typeof(EmbeddedBundleReader).Assembly;
            string fullResourcePrefix = ResourcePrefix + normalizedPrefix;
            string[] names = asm.GetManifestResourceNames();
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                if (name.StartsWith(fullResourcePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string rel = name.Substring(ResourcePrefix.Length);
                    if (seen.Add(rel))
                    {
                        results.Add(rel);
                    }
                }
            }

            if (results.Count == 0)
            {
                string diskRoot = FindDiskEmbeddedRoot();
                if (!string.IsNullOrEmpty(diskRoot))
                {
                    string subDir = string.IsNullOrEmpty(normalizedPrefix)
                        ? diskRoot
                        : Path.Combine(diskRoot, normalizedPrefix.TrimEnd('/').Replace('/', Path.DirectorySeparatorChar));
                    if (Directory.Exists(subDir))
                    {
                        string fullRoot = Path.GetFullPath(diskRoot).TrimEnd('\\', '/');
                        string[] diskFiles = Directory.GetFiles(subDir, "*", SearchOption.AllDirectories);
                        for (int i = 0; i < diskFiles.Length; i++)
                        {
                            string fullFile = Path.GetFullPath(diskFiles[i]);
                            if (fullFile.Length > fullRoot.Length + 1)
                            {
                                string rel = fullFile.Substring(fullRoot.Length + 1).Replace('\\', '/');
                                if (seen.Add(rel))
                                {
                                    results.Add(rel);
                                }
                            }
                        }
                    }
                }
            }

            results.Sort(StringComparer.OrdinalIgnoreCase);
            return results;
        }

        public static string GetMimeType(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return "application/octet-stream";
            }

            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".html" || ext == ".htm") return "text/html; charset=utf-8";
            if (ext == ".js") return "application/javascript; charset=utf-8";
            if (ext == ".css") return "text/css; charset=utf-8";
            if (ext == ".json") return "application/json; charset=utf-8";
            if (ext == ".lua") return "text/plain; charset=utf-8";
            if (ext == ".webp") return "image/webp";
            if (ext == ".png") return "image/png";
            if (ext == ".ico") return "image/x-icon";
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".svg") return "image/svg+xml";
            return "application/octet-stream";
        }
    }
}

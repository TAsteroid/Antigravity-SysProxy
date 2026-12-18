using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace AntigravityProxySetup
{
    public static class VbsGenerator
    {
        private const string EmbeddedResourceName = "launch-with-sysproxy.vbs";

        public static string GetVbsPath(AppSpec spec)
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData)) return "";
            return Path.Combine(Path.Combine(appData, spec.VbsSubDir), "launch-with-sysproxy.vbs");
        }

        public static string LoadTemplateFromResource()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(EmbeddedResourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Embedded resource not found: " + EmbeddedResourceName);
                }
                using (var reader = new StreamReader(stream, Encoding.ASCII))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        public static string Render(AppSpec spec, string exePath, string dedicatedProxy)
        {
            string template = LoadTemplateFromResource();
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) ?? "";
            string defaultExe = string.IsNullOrWhiteSpace(localAppData) ? "" : Path.Combine(localAppData, spec.DefaultExeRel);

            string vbsExeExpr;
            if (!string.IsNullOrWhiteSpace(defaultExe) &&
                string.Equals(exePath, defaultExe, StringComparison.OrdinalIgnoreCase))
            {
                vbsExeExpr = "sh.ExpandEnvironmentStrings(\"%LOCALAPPDATA%\\" + spec.DefaultExeRel + "\")";
            }
            else
            {
                vbsExeExpr = "\"" + (exePath ?? "").Replace("\"", "\"\"") + "\"";
            }

            string safeDedicated = (dedicatedProxy ?? "").Replace("\"", "\"\"");
            string syncLiteral = spec.SyncVscodeSettings ? "True" : "False";

            string result = Regex.Replace(
                template,
                @"(?m)^Const DEDICATED_PROXY = ""[^""]*""(?=\r?$)",
                delegate { return "Const DEDICATED_PROXY = \"" + safeDedicated + "\""; });

            result = Regex.Replace(
                result,
                @"(?m)^Const SYNC_VSCODE_SETTINGS = (?:True|False)(?=\r?$)",
                delegate { return "Const SYNC_VSCODE_SETTINGS = " + syncLiteral; });

            result = Regex.Replace(
                result,
                @"(?m)^exePath = [^\r\n]*",
                delegate { return "exePath = " + vbsExeExpr; });

            return result;
        }

        public static string WriteVbsFile(AppSpec spec, string exePath, string dedicatedProxy)
        {
            string vbsPath = GetVbsPath(spec);
            if (string.IsNullOrWhiteSpace(vbsPath))
            {
                throw new InvalidOperationException("Unable to resolve %APPDATA% directory.");
            }
            string dir = Path.GetDirectoryName(vbsPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string body = Render(spec, exePath, dedicatedProxy);
            File.WriteAllText(vbsPath, body, Encoding.ASCII);
            return vbsPath;
        }
    }
}

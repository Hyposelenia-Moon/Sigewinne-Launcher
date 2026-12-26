using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Injector.BaseDirectory = AppDomain.CurrentDomain.BaseDirectory;

            if (args.Length >= 4 && args[0] == "--elevated-launch")
            {
                string extraArgs = args.Length >= 5 ? args[3] : string.Empty;
                string resultPath = args.Length >= 5 ? args[4] : args[3];
                try
                {
                    Injector.LaunchAndInject(args[1], args[2], extraArgs);
                    WriteResult(resultPath, "OK");
                    return 0;
                }
                catch (Exception ex)
                {
                    Injector.Log("[Elevated] " + ex.ToString());
                    WriteResult(resultPath, "ERR:" + ex.Message);
                    return 2;
                }
            }

            if (args.Length >= 2 && args[0] == "--self-test")
            {
                return RunSelfTest(args[1]);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Theme.InitUiScale();
            Application.Run(new MainForm());
            return 0;
        }

        private static void WriteResult(string path, string text)
        {
            try { File.WriteAllText(path, text, new UTF8Encoding(false)); }
            catch { }
        }

        private static int RunSelfTest(string outputPath)
        {
            List<string> lines = new List<string>();
            bool ok = true;
            try
            {
                string coreDir = Injector.CoreDirectory;
                ConfigStore store = new ConfigStore(Path.Combine(coreDir, "config.ini"), Path.Combine(coreDir, "config.default.ini"));
                store.Load();
                lines.Add("definitions=" + store.Definitions.Count);
                lines.Add("config_path=" + store.ConfigPath);
                lines.Add("all_defaults=" + store.AllDefaults);
                foreach (FunctionDef d in store.Definitions)
                {
                    string raw = store.GetRaw(d.Key);
                    lines.Add("value." + d.Key + "=" + raw);
                    if (raw != d.DefaultValue) ok = false;
                }

                string err;
                bool coreOk = Injector.ValidateCore(out err);
                lines.Add("core_ok=" + coreOk);
                lines.Add("core_error=" + (err ?? string.Empty));
                if (!coreOk) ok = false;
                lines.Add("dlls=" + string.Join(";", Injector.FindPluginDlls(coreDir).ToArray()));
                string game = GameLocator.FindGame();
                lines.Add("game=" + (game ?? string.Empty));
                if (game == null) ok = false;

                if (store.Definitions.Count != 24) ok = false;
                if (!store.AllDefaults) ok = false;

                store.Save();
                ConfigStore verify = new ConfigStore(store.ConfigPath, store.DefaultPath);
                verify.Load();
                foreach (FunctionDef d in store.Definitions)
                {
                    if (verify.GetRaw(d.Key) != store.GetRaw(d.Key)) { ok = false; lines.Add("roundtrip_fail=" + d.Key); }
                }
                lines.Add("ok=" + ok);
            }
            catch (Exception ex)
            {
                ok = false;
                lines.Add("exception=" + ex.ToString());
            }
            try { File.WriteAllText(outputPath, string.Join("\r\n", lines.ToArray()) + "\r\n", new UTF8Encoding(false)); }
            catch { }
            return ok ? 0 : 2;
        }
    }
}
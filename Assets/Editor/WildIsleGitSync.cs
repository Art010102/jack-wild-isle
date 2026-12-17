using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WildIsle.EditorTools
{
    [InitializeOnLoad]
    public static class WildIsleGitSync
    {
        const string Pref = "WildIsle.AutoPull";
        const double Gap = 12.0;
        static double next;
        static bool busy;
        static bool warned;

        static WildIsleGitSync()
        {
            next = EditorApplication.timeSinceStartup + 4.0;
            EditorApplication.update += Tick;
            EditorApplication.focusChanged += focused =>
            {
                if (focused) next = EditorApplication.timeSinceStartup + 0.5;
            };
        }

        [MenuItem("Wild Isle/Auto pull from GitHub", false, 20)]
        static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(Pref, true);
            EditorPrefs.SetBool(Pref, on);
            UnityEngine.Debug.Log(on ? "Wild Isle: автообновление из GitHub включено." : "Wild Isle: автообновление выключено.");
        }

        [MenuItem("Wild Isle/Auto pull from GitHub", true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked("Wild Isle/Auto pull from GitHub", EditorPrefs.GetBool(Pref, true));
            return true;
        }

        [MenuItem("Wild Isle/Pull latest now", false, 21)]
        public static void PullNow()
        {
            TryPull(true);
        }

        static void Tick()
        {
            if (!EditorPrefs.GetBool(Pref, true)) return;
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + Gap;
            TryPull(false);
        }

        static void TryPull(bool manual)
        {
            if (busy) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                next = EditorApplication.timeSinceStartup + 3.0;
                return;
            }
            string root = Directory.GetParent(Application.dataPath).FullName;
            string git = FindGit();
            if (git == null)
            {
                if (manual || !warned)
                {
                    warned = true;
                    UnityEngine.Debug.LogWarning("Wild Isle: git.exe не найден. Поставь Git for Windows, иначе Unity не сможет сама забирать репозиторий.");
                }
                return;
            }
            busy = true;
            try
            {
                string inside;
                int ok = Run(git, root, "rev-parse --is-inside-work-tree", out inside);
                if (ok < 0)
                {
                    if (manual || !warned)
                    {
                        warned = true;
                        UnityEngine.Debug.LogWarning("Wild Isle: git не запускается. Поставь Git for Windows.\n" + inside);
                    }
                    return;
                }
                if (ok != 0 || inside.IndexOf("true") < 0)
                {
                    if (manual || !warned)
                    {
                        warned = true;
                        UnityEngine.Debug.LogWarning("Wild Isle: папка проекта не git-клон, автообновление не с чего делать.");
                    }
                    return;
                }
                string before;
                Run(git, root, "rev-parse HEAD", out before);
                string log;
                int code = Run(git, root, "pull --ff-only --autostash origin main", out log);
                if (code != 0)
                {
                    if (manual || !warned)
                    {
                        warned = true;
                        UnityEngine.Debug.LogWarning("Wild Isle: не смог подтянуть GitHub.\n" + log);
                    }
                    return;
                }
                warned = false;
                string after;
                Run(git, root, "rev-parse HEAD", out after);
                if (before.Trim() == after.Trim()) return;
                UnityEngine.Debug.Log("Wild Isle: подтянул обновление из GitHub.");
                AssetDatabase.Refresh();
            }
            finally
            {
                busy = false;
            }
        }

        static string FindGit()
        {
            string[] candidates =
            {
                @"C:\Program Files\Git\cmd\git.exe",
                @"C:\Program Files\Git\bin\git.exe",
                @"C:\Program Files (x86)\Git\cmd\git.exe"
            };
            for (int i = 0; i < candidates.Length; i++)
                if (File.Exists(candidates[i])) return candidates[i];
            return "git";
        }

        static int Run(string git, string root, string args, out string text)
        {
            var p = new Process();
            p.StartInfo.FileName = git;
            p.StartInfo.Arguments = args;
            p.StartInfo.WorkingDirectory = root;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
            p.StartInfo.EnvironmentVariables["GCM_INTERACTIVE"] = "never";
            var sb = new StringBuilder();
            p.OutputDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
            p.ErrorDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
            try
            {
                p.Start();
            }
            catch (System.Exception e)
            {
                text = e.Message;
                return -1;
            }
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            if (!p.WaitForExit(20000))
            {
                try { p.Kill(); } catch (System.Exception) { }
                text = "timeout";
                return -1;
            }
            p.WaitForExit();
            text = sb.ToString();
            return p.ExitCode;
        }
    }
}

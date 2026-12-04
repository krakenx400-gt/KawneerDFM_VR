using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Kawneer > GitHub: runs Git and the GitHub CLI on this PC (no terminal needed).
    /// Every command and its output is also written to Logs/KawneerGitHub.log.</summary>
    static class KawneerGitHub
    {
        const string RepoName = "KawneerDFM_VR", RepoFallback = "KawneerDFM-VR-XR";
        const string FirstCommit = "Initial commit: KawneerDFM_VR final project";
        const string Description = "Meta Quest VR training prototype that teaches DFM for CNC milling a door frame (Unity 6, OpenXR, XR Interaction Toolkit).";

        static string Root => Directory.GetCurrentDirectory();
        static string LogPath => Path.Combine(Root, "Logs", "KawneerGitHub.log");
        static readonly ConcurrentQueue<string> lines = new ConcurrentQueue<string>();
        static bool busy;

        // ---------------------------------------------------------------- menus
        [MenuItem("Kawneer/GitHub/1. Check Git + GitHub CLI", priority = 40)]
        static void Check() => Chain(new List<Step> {
            S(Git(), "--version", optional: true),
            S(Gh(), "--version", optional: true),
            S(Gh(), "auth status", optional: true),
        });

        [MenuItem("Kawneer/GitHub/2. Install Git + GitHub CLI (winget)", priority = 41)]
        static void Install()
        {
            if (!EditorUtility.DisplayDialog("Install Git + GitHub CLI",
                "This installs Git for Windows and GitHub CLI from the official winget source.\nWindows may ask for permission.", "Install", "Cancel")) return;
            Chain(new List<Step> {
                S("winget", "install --id Git.Git -e --source winget --silent --accept-package-agreements --accept-source-agreements", optional: true),
                S("winget", "install --id GitHub.cli -e --source winget --silent --accept-package-agreements --accept-source-agreements", optional: true),
                S(Git(), "--version", optional: true),
                S(Gh(), "--version", optional: true),
            });
        }

        [MenuItem("Kawneer/GitHub/3. Sign In to GitHub", priority = 42)]
        static void SignIn() => Chain(new List<Step> {
            new Step { exe = Gh(), args = "auth login --hostname github.com --git-protocol https --web --scopes repo,workflow", feedEnter = true, watchCode = true },
            S(Gh(), "auth setup-git"),
            S(Gh(), "auth status"),
        });

        [MenuItem("Kawneer/GitHub/4. Publish Project (first upload)", priority = 43)]
        static void Publish()
        {
            var steps = new List<Step> { S(Gh(), "auth setup-git") };
            if (!Directory.Exists(Path.Combine(Root, ".git"))) steps.Add(S(Git(), "init -b main"));
            steps.Add(new Step { custom = SetIdentity });
            steps.Add(S(Git(), "add -A"));
            steps.Add(S(Git(), "commit -m \"" + FirstCommit + "\"", optional: true));
            steps.Add(new Step { custom = CreateRepoAndPush });
            steps.Add(new Step { custom = UploadRelease });
            steps.Add(S(Gh(), "repo view --json url --jq .url"));
            Chain(steps);
        }

        [MenuItem("Kawneer/GitHub/5. Push Updates", priority = 44)]
        static void PushUpdates() => Chain(new List<Step> {
            S(Git(), "add -A"),
            S(Git(), "commit -m \"Update " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\"", optional: true),
            S(Git(), "push"),
            S(Gh(), "repo view --json url --jq .url"),
        });

        [MenuItem("Kawneer/GitHub/6. Upload Release Files (APK + videos)", priority = 45)]
        static void Release() => Chain(new List<Step> { new Step { custom = UploadRelease } });

        [MenuItem("Kawneer/GitHub/7. Sign Out + Uninstall Git and GitHub CLI", priority = 60)]
        static void Uninstall()
        {
            if (!EditorUtility.DisplayDialog("Uninstall", "Sign out of GitHub CLI and uninstall Git + GitHub CLI from this PC?\n(The project and the GitHub repo are not touched.)", "Uninstall", "Cancel")) return;
            Chain(new List<Step> {
                S(Gh(), "auth logout --hostname github.com", optional: true),
                S("winget", "uninstall --id GitHub.cli -e --silent", optional: true),
                S("winget", "uninstall --id Git.Git -e --silent", optional: true),
            });
        }

        /// <summary>Runs ../_github/run.bat (next to the project) through cmd.exe; output goes to Logs/KawneerGitHub.log.</summary>
        [MenuItem("Kawneer/GitHub/Run Script (_github\\run.bat)", priority = 70)]
        static void RunScript()
        {
            var bat = Path.GetFullPath(Path.Combine(Root, "..", "_github", "run.bat"));
            if (!File.Exists(bat)) { EditorUtility.DisplayDialog("Kawneer GitHub", "Not found: " + bat, "OK"); return; }
            Chain(new List<Step> { S("cmd.exe", "/d /c \"\"" + bat + "\"\"") });
        }

        // ---------------------------------------------------------------- custom steps
        static void SetIdentity(Action<bool> done)
        {
            // use the GitHub account's private noreply e-mail so no personal address ends up in the public history
            Run(Gh(), "api user --jq \"[.id, .login, (.name // .login)] | @tsv\"", false, false, (ok, outp) => {
                var parts = outp.Trim().Split('\t');
                if (!ok || parts.Length < 3) { done(false); return; }
                string id = parts[0], login = parts[1], name = parts[2];
                Run(Git(), "config user.name \"" + name + "\"", false, false, (a, _) =>
                    Run(Git(), "config user.email \"" + id + "+" + login + "@users.noreply.github.com\"", false, false, (b, __) => done(a && b)));
            });
        }

        static void CreateRepoAndPush(Action<bool> done)
        {
            Run(Git(), "remote get-url origin", false, false, (hasRemote, _) => {
                if (hasRemote) { Run(Git(), "push -u origin main", false, false, (ok, __) => done(ok)); return; }
                Run(Gh(), "repo view " + RepoName + " --json name", false, false, (exists, ___) => {
                    var name = exists ? RepoFallback : RepoName;
                    Log("Creating public repository " + name + (exists ? " (" + RepoName + " is taken)" : ""));
                    Run(Gh(), "repo create " + name + " --public --source . --remote origin --push --description \"" + Description + "\"", false, false, (ok, ____) => done(ok));
                });
            });
        }

        static void UploadRelease(Action<bool> done)
        {
            var files = new List<string>();
            var apk = Path.Combine(Root, "KawneerDFM.apk");
            if (File.Exists(apk)) files.Add("\"" + apk + "\"");
            var vids = Path.GetFullPath(Path.Combine(Root, "..", "Videos"));
            if (Directory.Exists(vids)) foreach (var v in Directory.GetFiles(vids, "*.mp4")) files.Add("\"" + v + "\"");
            if (files.Count == 0) { Log("No APK or videos found for the release."); done(true); return; }
            const string notes = "Install KawneerDFM.apk on a Meta Quest (Developer Mode): Meta Quest Developer Hub > drag the APK in, or adb install -r KawneerDFM.apk. Then App Library > Unknown Sources > Kawneer DFM Training. The MP4 files are the project videos.";
            Run(Gh(), "release view v1.0", false, false, (exists, _) => {
                var args = exists ? "release upload v1.0 " + string.Join(" ", files) + " --clobber"
                                  : "release create v1.0 " + string.Join(" ", files) + " --title \"KawneerDFM_VR v1.0 (Meta Quest APK)\" --notes \"" + notes + "\"";
                Run(Gh(), args, false, false, (ok, __) => done(ok));
            });
        }

        // ---------------------------------------------------------------- plumbing
        class Step { public string exe, args; public bool optional, feedEnter, watchCode; public Action<Action<bool>> custom; }
        static Step S(string exe, string args, bool optional = false) => new Step { exe = exe, args = args, optional = optional };

        static void Chain(List<Step> steps)
        {
            if (busy) { Debug.LogWarning("[Kawneer GitHub] Still busy with the previous command."); return; }
            busy = true;
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            Log("==== " + DateTime.Now + " ====");
            int i = 0;
            Action next = null;
            next = () => {
                if (i >= steps.Count) { Log("DONE"); busy = false; return; }
                var st = steps[i++];
                Action<bool> after = ok => {
                    if (!ok && !st.optional) { Log("FAILED - stopping."); busy = false; EditorUtility.DisplayDialog("Kawneer GitHub", "A step failed. See the Console or Logs/KawneerGitHub.log.", "OK"); return; }
                    next();
                };
                if (st.custom != null) st.custom(after);
                else Run(st.exe, st.args, st.feedEnter, st.watchCode, (ok, _) => after(ok));
            };
            next();
        }

        static void Run(string exe, string args, bool feedEnter, bool watchCode, Action<bool, string> done)
        {
            Log("> " + Path.GetFileName(exe) + " " + args);
            var output = new System.Text.StringBuilder();
            Process p;
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    WorkingDirectory = Root, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                };
                if (feedEnter) psi.EnvironmentVariables.Remove("GH_PROMPT_DISABLED"); else psi.EnvironmentVariables["GH_PROMPT_DISABLED"] = "1";
                psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
                // Unity was started before Git / GitHub CLI were installed, so add their folders to PATH ourselves
                psi.EnvironmentVariables["PATH"] = @"C:\Program Files\Git\cmd;C:\Program Files\GitHub CLI;" + (psi.EnvironmentVariables["PATH"] ?? "");
                p = new Process { StartInfo = psi, EnableRaisingEvents = true };
                DataReceivedEventHandler h = (s, e) => {
                    if (e.Data == null) return;
                    lock (output) output.AppendLine(e.Data);
                    lines.Enqueue(e.Data);
                    if (watchCode)
                    {
                        var m = Regex.Match(e.Data, @"code:\s*([A-Z0-9]{4}-[A-Z0-9]{4})");
                        if (m.Success) lines.Enqueue("@@CODE@@" + m.Groups[1].Value);
                    }
                };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Exited += (s, e) => {
                    int code = -1; try { code = p.ExitCode; } catch { }
                    string text; lock (output) text = output.ToString();
                    lines.Enqueue("@@EXIT@@" + code);
                    EditorApplication.delayCall += () => done(code == 0, text);
                };
                p.Start();
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (feedEnter) { try { p.StandardInput.WriteLine(); p.StandardInput.Flush(); } catch { } }
            }
            catch (Exception ex)
            {
                Log("  could not start " + exe + ": " + ex.Message);
                done(false, "");
            }
        }

        static void Log(string s) { lines.Enqueue(s); }

        [InitializeOnLoadMethod]
        static void Pump()
        {
            EditorApplication.update += () => {
                if (lines.IsEmpty) return;
                using (var w = File.AppendText(LogPath))
                    while (lines.TryDequeue(out var l))
                    {
                        if (l.StartsWith("@@CODE@@"))
                        {
                            var code = l.Substring(8);
                            w.WriteLine("ONE-TIME CODE: " + code);
                            Debug.Log("[Kawneer GitHub] One-time code: " + code + "  (enter it at https://github.com/login/device)");
                            EditorUtility.DisplayDialog("Sign in to GitHub", "Your one-time code:\n\n" + code + "\n\nA browser window opens at github.com/login/device - enter the code there and authorize GitHub CLI.\n(If no browser opens, go to https://github.com/login/device yourself.)", "OK");
                            continue;
                        }
                        if (l.StartsWith("@@EXIT@@")) { w.WriteLine("  (exit " + l.Substring(8) + ")"); continue; }
                        w.WriteLine(l);
                        Debug.Log("[Kawneer GitHub] " + l);
                    }
            };
        }

        static string Git() => Find("git", @"C:\Program Files\Git\cmd\git.exe");
        static string Gh() => Find("gh", @"C:\Program Files\GitHub CLI\gh.exe");
        static string Find(string name, string fallback)
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var d in path.Split(';'))
            {
                try { var f = Path.Combine(d.Trim(), name + ".exe"); if (File.Exists(f)) return f; } catch { }
            }
            return File.Exists(fallback) ? fallback : name;
        }
    }
}

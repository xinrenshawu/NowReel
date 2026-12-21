using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace NowReel
{
    internal sealed partial class MovieWindow : Form
    {
        readonly WebView2 ui = new WebView2 { Dock = DockStyle.Fill };
        readonly WebView2 page = new WebView2 { Dock = DockStyle.Fill };
        readonly Panel browser = new Panel { Dock = DockStyle.Fill };
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        readonly bool smoke;
        readonly string extract = Program.TextOf("Extract");
        string activeKey;
        int generation;
        bool viewing;
        bool IsCurrent(int request) { return !IsDisposed && request == generation; }

        public MovieWindow(bool test)
        {
            smoke = test;
            Text = "NowReel  ·  正在热映";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Color.FromArgb(16, 19, 22);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            var area = Screen.PrimaryScreen.WorkingArea;
            using (var graphics = CreateGraphics())
            {
                double scale = graphics.DpiX / 96.0;
                Size = new Size(Math.Min((int)(1160 * scale), area.Width), Math.Min((int)(820 * scale), area.Height));
                MinimumSize = new Size(Math.Min((int)(650 * scale),area.Width), Math.Min((int)(480 * scale),area.Height));
            }
            var back = new Button { Text = "←  返回 NowReel      /      完成验证后将自动加载影片", Dock = DockStyle.Top,
                Height = 48, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = BackColor };
            back.Click += (s,e) => { viewing = false; ui.BringToFront(); };
            browser.Controls.Add(page);
            browser.Controls.Add(back);
            Controls.Add(browser);
            Controls.Add(ui);
            ui.BringToFront();
            Shown += Start;
        }

        static bool IsDouban(string address)
        {
            Uri u;
            return Uri.TryCreate(address, UriKind.Absolute, out u) && u.Scheme == "https"
                && (u.Host == "douban.com" || u.Host.EndsWith(".douban.com", StringComparison.OrdinalIgnoreCase));
        }

        async void Start(object sender, EventArgs args)
        {
            try
            {
                CoreWebView2Environment.SetLoaderDllFolderPath(Program.Runtime);
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.Home, "WebView"));
                ui.DefaultBackgroundColor = BackColor;
                await ui.EnsureCoreWebView2Async(env);
                await page.EnsureCoreWebView2Async(env);
                foreach (var view in new[] {ui, page})
                {
                    var core = view.CoreWebView2;
                    core.Settings.AreDefaultContextMenusEnabled = false;
                    core.Settings.IsStatusBarEnabled = false;
                    core.Settings.AreDevToolsEnabled = false;
                    core.NewWindowRequested += (s,e) => e.Handled = true;
                    core.PermissionRequested += (s,e) => e.State = CoreWebView2PermissionState.Deny;
                    core.DownloadStarting += (s,e) => e.Cancel = true;
                }
                page.CoreWebView2.WebResourceResponseReceived += SavePoster;
                page.CoreWebView2.Settings.IsWebMessageEnabled = false;
                page.CoreWebView2.NavigationStarting += (s,e) => e.Cancel = !IsDouban(e.Uri);
                bool firstNavigation = true;
                ui.CoreWebView2.NavigationStarting += (s,e) => {
                    e.Cancel = !firstNavigation;
                    firstNavigation = false;
                };
                if (smoke) ui.CoreWebView2.NavigationCompleted += (s,e) => Report("UI " + e.IsSuccess + " " + e.WebErrorStatus);
                ui.CoreWebView2.WebMessageReceived += OnMessage;
                ui.NavigateToString(Program.TextOf("Index").Replace("/*APP*/", Program.TextOf("App")));
                if (smoke) await SmokeTest();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                if (smoke) { Report(ex.ToString()); Close(); return; }
                MessageBox.Show("请检查 Microsoft Edge WebView2 运行时和本地存储权限。\n" + ex.Message, "启动失败");
                Close();
            }
        }

        string ReadCache(string file, TimeSpan maxAge)
        {
            try
            {
                if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < maxAge)
                {
                    var raw = File.ReadAllText(file);
                    if (json.DeserializeObject(raw) != null) return raw;
                }
            }
            catch (Exception) { /* An unreadable cache is a miss. */ }
            return null;
        }

        void Send(string key, string result, string status, string time)
        {
            ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {
                key, data = result == null ? null : json.DeserializeObject(result), status, time
            }));
        }

        async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {

            if (e.Source != "about:blank") return;
            string command = e.TryGetWebMessageAsString();
            if (command.StartsWith("poster:")) { ReadPoster(command.Substring(7)); return; }
            if (command == "cancel") { generation++; activeKey = null; return; }
            if (command == "view" && activeKey != null)
            {
                viewing = true;
                browser.BringToFront();
                page.Focus();
                return;
            }
            var match = Regex.Match(command, @"^(list:[a-zA-Z0-9_-]{1,50}|detail:[0-9]{1,16}|open:[0-9]{1,16})(!)?\z");
            if (!match.Success) return;
            var key = match.Groups[1].Value;
            string id = key.Split(':')[1];
            bool list = key.StartsWith("list:");
            string path = list ? "/cinema/nowplaying/" + id + "/" : "/subject/" + id + "/";
            string url = "https://movie.douban.com" + path;
            if (key.StartsWith("open:"))
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch { MessageBox.Show(url, "请在浏览器中打开"); }
                return;
            }

            int request = ++generation;
            activeKey = key;
            string file = Path.Combine(Program.Home, key.Replace(':','-') + ".json");
            var cached = ReadCache(file, TimeSpan.FromDays(list ? 7 : 30));
            var timestamp = File.GetLastWriteTime(file);
            string time = timestamp.ToString("MM-dd HH:mm");
            if (!smoke && cached != null && !command.EndsWith("!") &&
                DateTime.Now - timestamp < TimeSpan.FromMinutes(list ? 10 : 1440))
            {
                Send(key, cached, "cached", time);
                return;
            }
            try
            {
                page.CoreWebView2.Navigate(url);
                var watch = Stopwatch.StartNew();
                bool notified = false;
                while (IsCurrent(request) && watch.Elapsed.TotalSeconds < (notified ? 120 : 16))
                {
                    await Task.Delay(450);
                    if (!IsCurrent(request)) return;
                    var source = page.Source;
                    if (source != null && source.Host == "movie.douban.com" && source.AbsolutePath == path)
                    {
                        var raw = await page.ExecuteScriptAsync(extract);
                        if (!IsCurrent(request)) return;

                        var parsed = raw == null ? null : json.DeserializeObject(raw) as System.Collections.Generic.Dictionary<string, object>;
                        if (parsed != null && parsed.ContainsKey("kind") && (string)parsed["kind"] == (list ? "list" : "detail")
                            && (!list || (parsed.ContainsKey("city") && (string)parsed["city"] == id)))
                        {
                            try { File.WriteAllText(file, raw); }
                            catch (IOException) { }
                            catch (UnauthorizedAccessException) { }
                            if (viewing) { viewing = false; ui.BringToFront(); }
                            Send(key, raw, "live", DateTime.Now.ToString("MM-dd HH:mm"));
                            return;
                        }
                    }
                    if (!notified && watch.Elapsed.TotalSeconds >= 9)
                    {
                        Send(key, cached, "waiting", time);
                        notified = true;
                    }
                }
            }
            catch (Exception ex) { if (smoke) Report(ex.Message); }
            if (IsCurrent(request)) Send(key, cached, "failed", time);
        }
    }
}

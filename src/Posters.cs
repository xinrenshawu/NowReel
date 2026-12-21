using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;

namespace NowReel
{
    internal sealed partial class MovieWindow
    {
        // Reuse the poster responses of the actual Douban listing. No duplicate image requests.
        readonly string posters = Path.Combine(Program.Home, "Posters");
        static readonly Regex PosterPattern = new Regex(
            @"^https://img\d*\.doubanio\.com/view/photo/s_ratio_poster/public/(p\d+\.(?:webp|jpg|jpeg|png))\z");

        async void SavePoster(object sender, CoreWebView2WebResourceResponseReceivedEventArgs e)
        {
            var match = PosterPattern.Match(e.Request.Uri);
            if (!match.Success || e.Response.StatusCode != 200) return;
            try
            {
                string name = match.Groups[1].Value;
                var path = Path.Combine(posters, name);
                using (var stream = await e.Response.GetContentAsync())
                {
                    if (stream == null || stream.Length > 1024 * 1024) return;
                    using (var buffer = new MemoryStream())
                    {
                        await stream.CopyToAsync(buffer);
                        if (buffer.Length == 0 || IsDisposed) return;
                        Directory.CreateDirectory(posters);
                        File.WriteAllBytes(path, buffer.ToArray());
                        PostImage(name, buffer.ToArray());
                    }
                }
            }
            catch (Exception ex) { if (smoke && !IsDisposed) Report(ex.Message); }
        }

        void PostImage(string name, byte[] bytes)
        {
            string type = name.EndsWith(".webp") ? "webp" : name.EndsWith(".png") ? "png" : "jpeg";
            ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {
                image = name, src = "data:image/" + type + ";base64," + Convert.ToBase64String(bytes)
            }));
        }

        void ReadPoster(string address)
        {
            var match = PosterPattern.Match(address);
            if (!match.Success) return;
            string name = match.Groups[1].Value;
            string file = Path.Combine(posters, name);
            try
            {
                if (File.Exists(file) && new FileInfo(file).Length <= 1024 * 1024)
                    PostImage(name, File.ReadAllBytes(file));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

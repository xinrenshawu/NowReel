using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace NowReel
{
    internal sealed partial class MovieWindow
    {
        // Explicit test mode only. Keep diagnostic output beside the test binary.
        static string Output(string name) { return Path.Combine(Application.StartupPath, name); }
        static void Report(string line) { File.AppendAllText(Output("smoke.log"), line + Environment.NewLine); }

        async Task WaitFor(string expression)
        {
            for (int i = 0; i < 55; ++i)
            {
                if (await ui.ExecuteScriptAsync(expression) == "true") return;
                await Task.Delay(400);
            }
            Report(await ui.ExecuteScriptAsync("document.body.innerText.slice(0,300)"));
            Report(await page.ExecuteScriptAsync("[location.pathname,document.title,document.body.innerText.slice(0,90)]"));
            throw new Exception("Failed: " + expression);
        }

        async Task CapturePreview(string filename)
        {
            using (var output = File.Create(Output(filename)))
                await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, output);
        }

        async Task SmokeTest()
        {
            Report("START " + DateTime.Now);
            await WaitFor("document.querySelectorAll('.film').length > 0 && !loading");
            Report(await ui.ExecuteScriptAsync("[city,films.length,cities.length]"));
            await Task.Delay(3200);
            Report(await ui.ExecuteScriptAsync("[images.size,document.images[0]?.naturalWidth]"));
            await CapturePreview("list.png");
            await ui.ExecuteScriptAsync("$('search').value=films[0].title; $('search').dispatchEvent(new Event('input'))");
            await WaitFor("document.querySelectorAll('.film').length === films.filter(f=>[f.title,f.actors,f.director].some(v=>v.includes(films[0].title))).length");
            await ui.ExecuteScriptAsync("$('search').value=''; $('rated').click()");
            await WaitFor("document.querySelector('.film').title === films.slice().sort((a,b)=>b.score-a.score)[0].title");
            await ui.ExecuteScriptAsync("$('normal').click(); document.querySelector('.film').click()");
            await WaitFor("$('detail').open && $('intro').textContent.length>15 && $('problem').hidden");
            await CapturePreview("detail.png");
            Report(await ui.ExecuteScriptAsync("[$('name').textContent,$('intro').textContent.length]"));
            await ui.ExecuteScriptAsync("$('detail').close()");
            await Task.Delay(500);
            await ui.ExecuteScriptAsync("$('city').click(); $('citySearch').value='上海'; $('citySearch').dispatchEvent(new Event('input')); $('places').firstElementChild.click()");
            await WaitFor("city[0]==='shanghai' && !loading && films.length>0");
            Report(await ui.ExecuteScriptAsync("[city,films.length]"));
            Report("PASS");
            Close();
        }
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace NowReel
{
    internal static class Program
    {
        internal static readonly string Home = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NowReel");
        internal static readonly string Runtime = Path.Combine(Home, "1.0.2903.40");

        static Stream Resource(string id)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(id);
        }

        internal static string TextOf(string id)
        {
            using (var reader = new StreamReader(Resource(id))) return reader.ReadToEnd();
        }

        static void Unpack(string id, string file)
        {
            string path = Path.Combine(Runtime, file);
            using (var data = new MemoryStream())
            using (var stream = Resource(id))
            {
                stream.CopyTo(data);
                var bytes = data.ToArray();
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))
                    File.WriteAllBytes(path, bytes);
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Directory.CreateDirectory(Runtime);
                Unpack("Core", "Microsoft.Web.WebView2.Core.dll");
                Unpack("WinForms", "Microsoft.Web.WebView2.WinForms.dll");
                Unpack("Loader", "WebView2Loader.dll");
                Unpack("License", "LICENSE.txt");
                Unpack("Notice", "NOTICE.txt");
                AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
                    var name = new AssemblyName(e.Name).Name;
                    if (name == "Microsoft.Web.WebView2.Core" || name == "Microsoft.Web.WebView2.WinForms")
                        return Assembly.LoadFrom(Path.Combine(Runtime, name + ".dll"));
                    return null;
                };
                Run(args.Contains("--smoke"));
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "NowReel"); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void Run(bool smoke) { Application.Run(new MovieWindow(smoke)); }
    }
}

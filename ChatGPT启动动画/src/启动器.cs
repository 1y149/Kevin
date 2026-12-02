using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using ChatGPTPrologue;

namespace CodexPrologue
{
    public sealed class Launcher : Window
    {
        private readonly WebView2 view = new WebView2();
        private readonly bool preview;
        private readonly bool auto;
        private readonly bool smoke;
        private readonly string folder = AppDomain.CurrentDomain.BaseDirectory;
        private bool launching;
        private string expectedDocument;
        private void Trace(string text) { if (smoke) File.AppendAllText(Path.Combine(folder, "宿主诊断.txt"), DateTime.Now.ToString("HH:mm:ss ") + text + Environment.NewLine); }

        public Launcher(string[] args)
        {
            preview = args.Contains("--preview");
            auto = args.Contains("--auto");
            smoke = args.Contains("--smoke-test");
            Title = "Codex · 序章 PROLOGUE";
            Width = Math.Min(1200, SystemParameters.WorkArea.Width * .88);
            Height = Width * 900 / 1440;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(23, 27, 22));
            view.DefaultBackgroundColor = System.Drawing.Color.FromArgb(23, 27, 22);
            Content = view;
            Activated += delegate { Dispatcher.BeginInvoke(new Action(FocusAnimation), DispatcherPriority.Input); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) { if (view.CoreWebView2 == null && e.Key == Key.Escape) { e.Handled = true; LaunchCodex(); } };
            Loaded += Initialize;
            Closed += delegate { view.Dispose(); };
        }

        private async void Initialize(object sender, RoutedEventArgs e)
        {
            try
            {
                Trace("Loaded");
                string document = Path.Combine(folder, "启动动画.html");
                if (!File.Exists(document)) throw new FileNotFoundException("缺少启动动画文件。", document);
                string cache = Path.Combine(Path.GetTempPath(), "CodexPrologue", smoke ? "smoke" : "viewer");
                var options = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required" };
                var environment = await CoreWebView2Environment.CreateAsync(null, cache, options);
                Trace("Environment ready");
                await view.EnsureCoreWebView2Async(environment);
                Trace("WebView ready");
                view.CoreWebView2.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs a)
                {
                    Trace("Navigation: " + a.IsSuccess + " / " + a.WebErrorStatus);
                    if (!a.IsSuccess) { Report(new InvalidOperationException("动画加载失败：" + a.WebErrorStatus)); Environment.ExitCode = 1; Close(); }
                    else FocusAnimation();
                };
                view.CoreWebView2.WebMessageReceived += Receive;
                view.CoreWebView2.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs a) { a.Handled = true; };
                view.CoreWebView2.SetVirtualHostNameToFolderMapping("prologue.local", folder, CoreWebView2HostResourceAccessKind.DenyCors);
                expectedDocument = new Uri("https://prologue.local/启动动画.html").AbsoluteUri;
                view.CoreWebView2.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs a)
                {
                    if (new Uri(a.Uri).GetLeftPart(UriPartial.Path) != expectedDocument) a.Cancel = true;
                };
                string query = "?host=1" + (preview ? "&preview=1" : "") + (auto ? "&autoplay=1" : "");
                view.CoreWebView2.Navigate(expectedDocument + query);
                Trace("Navigating: " + expectedDocument + query);
            }
            catch (Exception error)
            {
                Report(error);
                Environment.ExitCode = 1;
                Close();
            }
        }

        private async void FocusAnimation()
        {
            if (view.CoreWebView2 == null || !IsActive) return;
            try
            {
                ((IKeyboardInputSink)view).TabInto(new TraversalRequest(FocusNavigationDirection.First));
                await view.CoreWebView2.ExecuteScriptAsync("document.body.focus({preventScroll:true})");
            }
            catch (Exception error) { Report(error); }
        }

        private void Receive(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (new Uri(e.Source).GetLeftPart(UriPartial.Path) != expectedDocument) return;
            string action = e.TryGetWebMessageAsString();
            Trace("Message: " + action);
            if (action == "close") Close();
            else if (action == "launch") LaunchCodex();
            else if (action == "ready" && smoke)
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(auto ? 22 : 60) };
                timer.Tick += async delegate
                {
                    timer.Stop();
                    try
                    {
                        string result = await view.CoreWebView2.ExecuteScriptAsync("JSON.stringify({state:window.prologue.state,width:innerWidth,height:innerHeight,voice:window.prologue.voice})");
                        File.WriteAllText(Path.Combine(folder, "启动器验证.json"), result);
                        Environment.ExitCode = result.Contains("complete") ? 0 : 2;
                    }
                    catch (Exception error) { Report(error); Environment.ExitCode = 3; }
                    Close();
                };
                timer.Start();
            }
        }

        private void LaunchCodex()
        {
            if (launching) return;
            launching = true;
            try
            {
                if (smoke)
                    File.WriteAllText(Path.Combine(folder, "启动交接验证.txt"), "launch received");
                else
                {
                    string config = Path.Combine(folder, "启动目标.json");
                    if (!File.Exists(config)) throw new FileNotFoundException("请先运行「安装启动动画.exe」，连接你自己的 ChatGPT / Codex 入口。");
                    LaunchTarget target = Configuration.Read<LaunchTarget>(config);
                    if (String.IsNullOrWhiteSpace(target.FileName) || target.Arguments == null || target.WorkingDirectory == null) throw new InvalidDataException("启动目标配置不完整。");
                    Process.Start(new ProcessStartInfo(target.FileName, target.Arguments) { WorkingDirectory = target.WorkingDirectory, UseShellExecute = true });
                }
                Close();
            }
            catch (Exception error)
            {
                launching = false;
                Report(error);
            }
        }

        private void Report(Exception error)
        {
            File.WriteAllText(Path.Combine(folder, "启动错误.txt"), error.ToString());
            if (!smoke) MessageBox.Show(error.Message, "Codex 序章", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        [STAThread]
        public static int Main(string[] args)
        {
            var app = new Application();
            var launcher = new Launcher(args);
            if (args.Contains("--skip") || (Keyboard.Modifiers & ModifierKeys.Shift) != 0) launcher.LaunchCodex();
            else app.Run(launcher);
            return Environment.ExitCode;
        }
    }
}

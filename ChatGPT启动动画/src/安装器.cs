using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ChatGPTPrologue
{
    public static class Installer
    {
        public const string LauncherName = "ChatGPTPrologue.exe";
        public static string DefaultInstallDirectory { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChatGPTPrologue"); } }
        private static dynamic Shell { get { return Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); } }

        private static LaunchTarget ReadTarget(string link)
        {
            dynamic shortcut = Shell.CreateShortcut(link);
            string file = shortcut.TargetPath;
            if (String.IsNullOrWhiteSpace(file)) throw new InvalidDataException("无法读取应用入口：" + link);
            string name = Path.GetFileName(file);
            if (name.Equals(LauncherName, StringComparison.OrdinalIgnoreCase) || name.Equals("启动 Codex.exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("这个入口已由另一个动画启动器接管。请先使用原启动器的恢复功能，再安装本版本。");
            return new LaunchTarget { FileName = file, Arguments = (string)shortcut.Arguments, WorkingDirectory = (string)shortcut.WorkingDirectory };
        }

        private static bool Owned(string link, string installDirectory)
        {
            return File.Exists(link) && String.Equals((string)Shell.CreateShortcut(link).TargetPath, Path.Combine(installDirectory, LauncherName), StringComparison.OrdinalIgnoreCase);
        }

        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (string file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            foreach (string folder in Directory.GetDirectories(source)) CopyDirectory(folder, Path.Combine(target, Path.GetFileName(folder)));
        }

        private static bool OriginalUnchanged(ShortcutBackup entry, string backupDirectory)
        {
            if (!File.Exists(entry.LinkPath)) return true;
            if (entry.Created) return false;
            dynamic original = Shell.CreateShortcut(Path.Combine(backupDirectory, entry.BackupName));
            dynamic current = Shell.CreateShortcut(entry.LinkPath);
            return String.Equals((string)original.TargetPath, (string)current.TargetPath, StringComparison.OrdinalIgnoreCase) && (string)original.Arguments == (string)current.Arguments;
        }

        public static void Install(string payloadDirectory, string installDirectory, string[] shortcuts, LaunchTarget registeredTarget)
        {
            payloadDirectory = Path.GetFullPath(payloadDirectory);
            installDirectory = Path.GetFullPath(installDirectory);
            if (payloadDirectory == installDirectory) throw new InvalidOperationException("请从解压后的下载包运行安装程序。");
            string[] payload = { LauncherName, "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Wpf.dll", "WebView2Loader.dll", "启动动画.html", "恢复原入口.exe", "LICENSE", "THIRD_PARTY_NOTICES.md" };
            foreach (string file in payload) if (!File.Exists(Path.Combine(payloadDirectory, file))) throw new FileNotFoundException("安装包缺少文件：" + file);
            if (!Directory.Exists(Path.Combine(payloadDirectory, "资源"))) throw new DirectoryNotFoundException("安装包缺少资源目录。");
            string stateFile = Path.Combine(installDirectory, "安装状态.json");
            string backupDirectory = Path.Combine(installDirectory, "入口备份");
            InstallState state;
            if (File.Exists(stateFile))
            {
                state = Configuration.Read<InstallState>(stateFile);
                if (state.Version != 1) throw new InvalidDataException("无法识别现有安装状态。");
                foreach (ShortcutBackup entry in state.Entries)
                {
                    if (!entry.Created && !File.Exists(Path.Combine(backupDirectory, entry.BackupName))) throw new FileNotFoundException("原入口备份缺失：" + entry.BackupName);
                    if (!Owned(entry.LinkPath, installDirectory) && !OriginalUnchanged(entry, backupDirectory)) throw new InvalidOperationException("入口已被修改，未覆盖：" + entry.LinkPath);
                }
            }
            else
            {
                if (shortcuts.Length == 0) throw new InvalidOperationException("未找到 ChatGPT / Codex 入口。");
                state = new InstallState { Version = 1, Entries = new List<ShortcutBackup>() };
                foreach (string link in shortcuts)
                {
                    bool created = !File.Exists(link);
                    if (created && registeredTarget == null) throw new FileNotFoundException("应用入口不存在：" + link);
                    LaunchTarget target = created ? registeredTarget : ReadTarget(link);
                    if (state.Target == null) state.Target = target;
                    dynamic original = created ? null : Shell.CreateShortcut(link);
                    string icon = created ? Path.Combine(installDirectory, "资源", "序章.ico") : (string)original.IconLocation;
                    if (icon == ",0" || icon == "") icon = target.FileName + ",0";
                    state.Entries.Add(new ShortcutBackup { LinkPath = Path.GetFullPath(link), BackupName = state.Entries.Count.ToString() + ".lnk", Created = created, Icon = icon });
                }
                Directory.CreateDirectory(backupDirectory);
                foreach (ShortcutBackup entry in state.Entries) if (!entry.Created) File.Copy(entry.LinkPath, Path.Combine(backupDirectory, entry.BackupName), false);
                Configuration.Write(stateFile, state);
            }
            foreach (string file in payload) File.Copy(Path.Combine(payloadDirectory, file), Path.Combine(installDirectory, file), true);
            CopyDirectory(Path.Combine(payloadDirectory, "资源"), Path.Combine(installDirectory, "资源"));
            Configuration.Write(Path.Combine(installDirectory, "启动目标.json"), state.Target);
            foreach (ShortcutBackup entry in state.Entries)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(entry.LinkPath));
                dynamic link = Shell.CreateShortcut(entry.LinkPath);
                link.TargetPath = Path.Combine(installDirectory, LauncherName);
                link.Arguments = "";
                link.WorkingDirectory = installDirectory;
                link.IconLocation = entry.Icon;
                link.WindowStyle = 1;
                link.Save();
            }
        }

        public static int Restore(string installDirectory)
        {
            string stateFile = Path.Combine(installDirectory, "安装状态.json");
            InstallState state = Configuration.Read<InstallState>(stateFile);
            if (state.Version != 1) throw new InvalidDataException("无法识别安装状态。");
            string backups = Path.Combine(installDirectory, "入口备份");
            foreach (ShortcutBackup entry in state.Entries)
            {
                if (!entry.Created && !File.Exists(Path.Combine(backups, entry.BackupName))) throw new FileNotFoundException("备份缺失：" + entry.BackupName);
                if (!Owned(entry.LinkPath, installDirectory) && !OriginalUnchanged(entry, backups)) throw new InvalidOperationException("入口已被修改，未覆盖：" + entry.LinkPath);
            }
            int restored = 0;
            foreach (ShortcutBackup entry in state.Entries)
            {
                if (!Owned(entry.LinkPath, installDirectory)) continue;
                if (entry.Created) File.Delete(entry.LinkPath);
                else File.Copy(Path.Combine(backups, entry.BackupName), entry.LinkPath, true);
                restored++;
            }
            return restored;
        }

        private static string[] FindShortcuts()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            foreach (string name in new[] { "ChatGPT.lnk", "Codex.lnk" })
            {
                string[] matches = new[] { Path.Combine(desktop, name), Path.Combine(programs, name) }.Where(File.Exists).ToArray();
                if (matches.Length > 0) return matches;
            }
            return new string[0];
        }

        private static LaunchTarget FindRegisteredApplication()
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            dynamic apps = shell.NameSpace("shell:AppsFolder");
            foreach (string wanted in new[] { "ChatGPT", "Codex" })
            {
                foreach (dynamic item in apps.Items())
                {
                    if (!String.Equals((string)item.Name, wanted, StringComparison.OrdinalIgnoreCase)) continue;
                    string id = item.ExtendedProperty("System.AppUserModel.ID");
                    if (String.IsNullOrEmpty(id) || !id.StartsWith("OpenAI.", StringComparison.OrdinalIgnoreCase)) continue;
                    return new LaunchTarget { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), Arguments = "shell:AppsFolder\\" + id, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows) };
                }
            }
            throw new InvalidOperationException("未找到已安装的 ChatGPT / Codex。请先安装桌面版，并创建名为 ChatGPT 或 Codex 的快捷方式。");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                string installDirectory = DefaultInstallDirectory;
                if (args.Contains("--restore") || Path.GetFileNameWithoutExtension(Application.ExecutablePath).Contains("恢复"))
                {
                    int count = Restore(installDirectory);
                    MessageBox.Show("已恢复原应用入口（" + count + " 个）。启动动画已停用。\n备份与程序保留在：\n" + installDirectory, "序章 · 恢复完成");
                }
                else
                {
                    string[] links = FindShortcuts();
                    LaunchTarget target = null;
                    if (links.Length == 0) { target = FindRegisteredApplication(); links = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ChatGPT.lnk") }; }
                    Install(AppDomain.CurrentDomain.BaseDirectory, installDirectory, links, target);
                    MessageBox.Show("安装完成。现在照常打开 ChatGPT / Codex 原图标即可播放动画。\nEnter / 空格：确认、推进\nEsc：直接进入\nShift + 打开：跳过动画\n\n安装位置：" + installDirectory, "序章 · 安装完成");
                }
                return 0;
            }
            catch (Exception error) { MessageBox.Show(error.Message, "序章 · 操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
        }
    }
}

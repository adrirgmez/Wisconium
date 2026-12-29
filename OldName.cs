using System;
using System.IO;
using System.Threading;
using Microsoft.Win32;

// Up to 2.0 the browser was called RazzbarOS. This brings over what those versions left: data, tunnel, shortcuts and Windows entries.
static class OldName
{
    public const string Host = "razzbaros.home", Blocker = "RazzbarOS Bloqueador";
    const string Old = "RazzbarOS", New = "Wisconium";

    public static string DataDir { get; private set; }
    public static string Tunnel { get; private set; } = New;

    // Runs before anything opens the data.
    public static void MoveData()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if DEBUG
        const string suffix = "-debug"; // test builds never share the real browser's engine, logins or passwords
#else
        const string suffix = "";
#endif
        // While the old VPN is on, Windows starts it from its file in the old folder: moving it would cut it off at the next restart.
        using var vpn = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\WireGuardTunnel$" + Old);
        (DataDir, Tunnel) = Move(Path.Combine(local, "WachichaRazzbar" + suffix), Path.Combine(local, New + suffix), vpn != null);
    }

    // When it can't move yet it keeps using the old folder and tries again the next time the browser opens.
    static (string dir, string tunnel) Move(string from, string to, bool vpnOn, int retries = 20)
    {
        if (Directory.Exists(from) && !Directory.Exists(to))
        {
            if (vpnOn) return (from, Old);
            for (int i = 0; ; i++)
                try { Directory.Move(from, to); break; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) // the closing browser holds it for a moment
                {
                    if (i >= retries) return (from, Old);
                    Thread.Sleep(250);
                }
        }
        string conf = Path.Combine(to, "vpn", Old + ".conf"), renamed = Path.Combine(to, "vpn", New + ".conf");
        try { if (File.Exists(conf) && !File.Exists(renamed)) File.Move(conf, renamed); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return (to, Old); }
        return (to, New);
    }

    // The updated folder keeps RazzbarOS.exe, which now opens Wisconium, so pinned shortcuts and the default browser still work.
    public static void AfterUpdate(string target)
    {
        try
        {
            foreach (var f in new[] { Old + ".dll", Old + ".deps.json", Old + ".runtimeconfig.json", "icon.ico", @"home\logo.svg" }) File.Delete(Path.Combine(target, f));

            string exe = Path.Combine(target, New + ".exe"), icon = Path.Combine(target, "wisconium.ico");
            using var classes = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + Old + "HTML", true);
            using var command = classes?.OpenSubKey(@"shell\open\command", true);
            if (command?.GetValue("") is not string c || !c.Contains(Path.Combine(target, Old + ".exe"), StringComparison.OrdinalIgnoreCase)) return; // not registered, or another copy
            command.SetValue("", $"\"{exe}\" \"%1\"");
            classes.SetValue("", "Documento de " + New);
            Set(classes, "DefaultIcon", ("", icon));
            Set(classes, "Application", ("ApplicationName", New), ("ApplicationIcon", icon));
            using var app = Registry.CurrentUser.CreateSubKey(@"Software\Clients\StartMenuInternet\" + Old);
            app.SetValue("", New);
            Set(app, "DefaultIcon", ("", icon));
            Set(app, @"shell\open\command", ("", $"\"{exe}\""));
            Set(app, "Capabilities", ("ApplicationName", New), ("ApplicationIcon", icon));

            var menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            if (!File.Exists(Path.Combine(menu, Old + ".lnk"))) return;
            dynamic link = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(Path.Combine(menu, New + ".lnk"));
            link.TargetPath = exe; link.WorkingDirectory = target; link.IconLocation = icon; link.Save();
            File.Delete(Path.Combine(menu, Old + ".lnk"));
        }
        catch (Exception) { } // only names and icons: the update itself is already in place
    }

    static void Set(RegistryKey parent, string path, params (string name, string value)[] values)
    {
        using var key = parent.CreateSubKey(path);
        foreach (var (name, value) in values) key.SetValue(name, value);
    }

#if DEBUG
    public static void SelfCheck()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        string from = Path.Combine(root, "old"), to = Path.Combine(root, "new");
        Directory.CreateDirectory(Path.Combine(from, "vpn"));
        File.WriteAllText(Path.Combine(from, "vpn", Old + ".conf"), "x");
        System.Diagnostics.Debug.Assert(Move(from, to, true) == (from, Old) && !Directory.Exists(to)); // VPN on: untouched
        using (File.Create(Path.Combine(from, "busy")))
            System.Diagnostics.Debug.Assert(Move(from, to, false, 0) == (from, Old) && Directory.Exists(from)); // in use: untouched
        System.Diagnostics.Debug.Assert(Move(from, to, false) == (to, New) && !Directory.Exists(from) && File.Exists(Path.Combine(to, "vpn", New + ".conf")));
        System.Diagnostics.Debug.Assert(Move(from, to, false) == (to, New)); // already moved, or a new user
        Directory.Delete(root, true);
    }
#endif
}

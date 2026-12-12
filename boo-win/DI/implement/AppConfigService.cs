using Microsoft.UI.Xaml;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using Windows.ApplicationModel;
using Windows.Storage;
using io.github.toyota32k.BooLib.Utils;
using System;
using BooWin.DI.contract;

namespace BooWin.DI.implement;

internal class AppConfigService : IAppConfigService {
    public string AppTitle => "AppTitle/Text".GetLocalized();

    //public string AppIconPath => Path.Combine(AppContext.BaseDirectory, "Assets/WindowIcon.ico");

    public string AppName { get; }

    public Version AppVersion { get; }

    public bool IsMSIX { get; }

    public string MiscConfig { get; }

    private string? customAppDataPath = null;

    public string AppDataPath {
        get {
            if (!string.IsNullOrEmpty(customAppDataPath)) {
                return customAppDataPath!;
            }
            else if (IsMSIX) {
                return ApplicationData.Current.LocalFolder.Path;
            } else {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
                if (!Directory.Exists(path)) {
                    Directory.CreateDirectory(path);
                }
                return path;
            }
        }
    }

    public string DBName => $"{AppName}.db";
    public string DBPath => Path.Combine(AppDataPath, DBName);

    public string SettingsName => "settings.json";
    public string SettingsPath => Path.Combine(AppDataPath, SettingsName);
    public string CachePath => Path.Combine(AppDataPath, "cache");
    public string TempPath => Path.Combine(AppDataPath, "temp");


    public AppConfigService() {
        IsMSIX = RuntimeHelper.IsMSIX;
        if (IsMSIX) {
            var package = Package.Current;
            AppName = package.DisplayName;
            var v = Package.Current.Id.Version;
            AppVersion = new(v.Major, v.Minor, v.Build, v.Revision);
            MiscConfig = "P";
        } else {
            var assemblyName = Assembly.GetExecutingAssembly().GetName();
            AppName = assemblyName.Name ?? "who am i?";
            AppVersion = assemblyName.Version ?? new Version(0,0,0,0);
            MiscConfig = "U";
        }
#if DEBUG
        MiscConfig += " (DBG)";
#endif
        var appPath = AppDataPath;
        if (!Directory.Exists(appPath)) {
            Directory.CreateDirectory(appPath);
        }
        if (!Directory.Exists(CachePath)) {
            Directory.CreateDirectory(CachePath);
        }
        if (!Directory.Exists(TempPath)) {
            Directory.CreateDirectory(TempPath);
        }
        Debug.WriteLine(AppName + " " + AppVersion);
        var exePath = Process.GetCurrentProcess().MainModule!.FileName;
        Debug.WriteLine(exePath);
    }


    public bool NeedsConfirmOnExit { get; set; } = false;

    public void Restart() {
        var exePath = Process.GetCurrentProcess().MainModule!.FileName;
        var proc = Process.Start(exePath);
        Application.Current.Exit();
    }
}

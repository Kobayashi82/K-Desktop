using KDesktop.Core.Model;
using KDesktop.Core.Storage;

namespace KDesktop.Core.Tests;

/// <summary>5.1.7: the pictures of the Icons folder nothing uses go when K-Desktop starts; the ones in use never do.</summary>
public class IconCleanupTests
{
    private static string Folder(params string[] files)
    {
        var folder = Directory.CreateTempSubdirectory("kd-icons-").FullName;
        foreach (var file in files) File.WriteAllBytes(Path.Combine(folder, file), [1]);
        return folder;
    }

    private static string[] Left(string folder) =>
        [.. Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal)];

    [Fact]
    public void WhatTheConfigurationNamesStaysAndTheRestGoes()
    {
        var config = Json.Deserialize<AppConfig>("""
            {
              "commands": [ { "name": "a", "icon": "cmd-1.ico", "actions": [] }, { "name": "b", "icon": "CMD-CAMIÓN.PNG", "actions": [] } ],
              "quickMenus": [ { "name": "m", "items": [ { "kind": "submenu", "children": [ { "kind": "submenu", "children": [ { "kind": "command", "icon": "qm-1.ico" } ] } ] } ] } ],
              "settings": { "trayIcon": "tray-1.png" }
            }
            """)!;
        var folder = Folder("cmd-1.ico", "cmd-camión.png", "qm-1.ico", "tray-1.png", "qm-old.ico", "cmd-old.png");
        try
        {
            Assert.Equal(2, IconCleanup.Sweep(config, folder));
            Assert.Equal(["cmd-1.ico", "cmd-camión.png", "qm-1.ico", "tray-1.png"], Left(folder));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void AConfigurationThatNamesNoneOfThemTouchesNothing()
    {
        // What is left after a config.json that could not be read: an empty configuration.
        var folder = Folder("cmd-1.ico", "qm-1.ico");
        try
        {
            Assert.Equal(0, IconCleanup.Sweep(new AppConfig(), folder));
            Assert.Equal(2, Left(folder).Length);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void OnlyPicturesOfTheFolderItselfGo()
    {
        var config = new AppConfig();
        config.Commands.Add(new Command { Name = "a", Icon = "cmd-1.ico" });
        var folder = Folder("cmd-1.ico", "notes.txt");
        Directory.CreateDirectory(Path.Combine(folder, "sub"));
        File.WriteAllBytes(Path.Combine(folder, "sub", "old.ico"), [1]);
        try
        {
            Assert.Equal(0, IconCleanup.Sweep(config, folder));
            Assert.True(File.Exists(Path.Combine(folder, "sub", "old.ico")));
            Assert.Equal(["cmd-1.ico", "notes.txt"], Left(folder));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void NoFolderIsNothingToDo() => Assert.Equal(0, IconCleanup.Sweep(new AppConfig(), Path.Combine(Path.GetTempPath(), "kd-no-such-folder")));
}

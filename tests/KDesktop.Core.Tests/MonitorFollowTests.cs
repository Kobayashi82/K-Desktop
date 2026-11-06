using KDesktop.Core.Model;
using KDesktop.Core.Platform;

namespace KDesktop.Core.Tests;

/// <summary>5.1.10: Windows numbers the monitors again (a graphics driver update) and what names them follows them.</summary>
public class MonitorFollowTests
{
    private const string D1 = @"\\.\DISPLAY1", D2 = @"\\.\DISPLAY2", D3 = @"\\.\DISPLAY3", D6 = @"\\.\DISPLAY6", D7 = @"\\.\DISPLAY7";

    private static ScreenMonitor Wide(string device) => new(device, "M34G5Q", new ScreenRect(0, 0, 3440, 1400), true, new ScreenRect(0, 0, 3440, 1440));

    private static ScreenMonitor Side(string device) => new(device, "ASUS VP228", new ScreenRect(-1920, 0, 1920, 1040), false, new ScreenRect(-1920, 0, 1920, 1080));

    private static KnownMonitor Seen(ScreenMonitor m) =>
        new() { Name = m.Name, Device = m.Device, Width = m.Area.Width, Height = m.Area.Height, WorkWidth = m.WorkArea.Width, WorkHeight = m.WorkArea.Height };

    private static AppConfig Config(bool followed, params ScreenMonitor[] seen)
    {
        var config = new AppConfig();
        config.Settings.MonitorsFollowed = followed;
        foreach (var m in seen) config.Settings.KnownMonitors.Add(Seen(m));
        return config;
    }

    private static string[] Devices(AppConfig config) => [.. config.Settings.KnownMonitors.Select(k => k.Device).Order(StringComparer.Ordinal)];

    [Fact]
    public void WhatNamesARenumberedMonitorFollowsIt()
    {
        var config = Config(true, Wide(D1), Side(D2));
        var arrangement = new WindowArrangement();
        arrangement.Zones.Add(new ArrangedZone { MonitorName = "ASUS VP228", MonitorDevice = D2 });
        config.Arrangements.Add(arrangement);
        config.Settings.ActiveArrangements.Add(new ActiveArrangement { MonitorName = "M34G5Q", MonitorDevice = D1, ArrangementId = "a" });
        var display = new DisplayAction { Monitor = D1 };
        display.OffMonitors.Add(D2);
        var command = new Command { Name = "pantalla" };
        command.Actions.Add(display);
        config.Commands.Add(command);
        var panel = new InfoPanel { Monitor = D2 };
        config.Panels.Add(panel);

        Assert.True(WindowArrangements.Follow(config, [Wide(D6), Side(D7)]));

        Assert.Equal([D6, D7], Devices(config));
        Assert.Equal(D7, arrangement.Zones[0].MonitorDevice);
        Assert.Equal(D6, config.Settings.ActiveArrangements[0].MonitorDevice);
        Assert.Equal(D6, display.Monitor);
        Assert.Equal([D7], display.OffMonitors);
        Assert.Equal(D7, panel.Monitor);
        Assert.False(WindowArrangements.Follow(config, [Wide(D6), Side(D7)]));
    }

    [Fact]
    public void TwoMonitorsThatSwapTheirNumbersDontGetMixed()
    {
        var config = Config(true, Wide(D1), Side(D2));
        var display = new DisplayAction { Monitor = D1 };
        display.OffMonitors.Add(D1);
        display.OffMonitors.Add(D2);
        var command = new Command { Name = "pantalla" };
        command.Actions.Add(display);
        config.Commands.Add(command);

        WindowArrangements.Follow(config, [Wide(D2), Side(D1)]);

        Assert.Equal(D2, display.Monitor);
        Assert.Equal([D2, D1], display.OffMonitors);
        Assert.Equal(2, config.Settings.KnownMonitors.Count);
    }

    [Fact]
    public void AnUnpluggedTwinStaysItsOwnMonitor()
    {
        var config = Config(true, Side(D2), Side(D3));
        var arrangement = new WindowArrangement();
        arrangement.Zones.Add(new ArrangedZone { MonitorName = "ASUS VP228", MonitorDevice = D3 });
        config.Arrangements.Add(arrangement);

        Assert.False(WindowArrangements.Follow(config, [Side(D2)]));

        Assert.Equal([D2, D3], Devices(config));
        Assert.Equal(D3, arrangement.Zones[0].MonitorDevice);
    }

    [Fact]
    public void AMonitorThatIsNotConnectedIsNotForgotten()
    {
        var config = Config(true, Wide(D1), Side(D2));

        Assert.False(WindowArrangements.Follow(config, [Wide(D1)]));

        Assert.Equal([D1, D2], Devices(config));
    }

    [Fact]
    public void TheFirstTimeTheMonitorsRememberedTwiceAreTidied()
    {
        // As the configurations of before: the old numbers and the new ones, with the old ones still in use.
        var config = Config(false, Side(D2), Wide(D1), Side(D7), Wide(D6));
        var panel = new InfoPanel { Monitor = D2 };
        config.Panels.Add(panel);

        Assert.True(WindowArrangements.Follow(config, [Wide(D6), Side(D7)]));

        Assert.Equal([D6, D7], Devices(config));
        Assert.Equal(D7, panel.Monitor);
        Assert.True(config.Settings.MonitorsFollowed);
    }

    [Fact]
    public void WithoutMonitorsNothingChanges()
    {
        var config = Config(false, Wide(D1));

        Assert.False(WindowArrangements.Follow(config, []));

        Assert.False(config.Settings.MonitorsFollowed);
    }
}

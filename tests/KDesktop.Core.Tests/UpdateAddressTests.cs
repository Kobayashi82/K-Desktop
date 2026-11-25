using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

/// <summary>Where the updates are: the old addresses (GitHub's releases, the first server) move to the new one.</summary>
public class UpdateAddressTests
{
    [Theory]
    [InlineData(AppSettings.GitHubUpdateUrl)]
    [InlineData(AppSettings.GitHubUpdateUrl + "/")]
    [InlineData("https://kobayashi82.net")]
    [InlineData("https://kobayashi82.net/kdesktop/latest.json")]
    public void OldAddressesMoveToTheServer(string old)
    {
        var config = new AppConfig();
        config.Settings.UpdateUrl = old;
        Assert.True(config.Upgrade());
        Assert.Equal(AppSettings.DefaultUpdateUrl, config.Settings.UpdateUrl);
        Assert.Equal("https://kobayashi82.net/kdesktop/kdesktop.json", AppSettings.ManifestUrl(config.Settings.UpdateUrl));
    }

    [Fact]
    public void AnAddressOfTheUsersOwnStays()
    {
        var config = new AppConfig();
        config.Settings.UpdateUrl = "https://example.org/mis-versiones";
        config.Upgrade();
        Assert.Equal("https://example.org/mis-versiones", config.Settings.UpdateUrl);
    }
}

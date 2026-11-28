using System;
using DynamicIsland.Services;
using Xunit;

namespace OpenIsland.Tests;

public class UpdaterTests
{
    [Fact]
    public void Repo_PointsToOpenIsland()
    {
        Assert.Equal("mmmatveyz/OpenIsland", Updater.Repo);
    }

    [Fact]
    public void Parse_ReturnsUpdate_WhenReleaseIsNewerWithSetupAsset()
    {
        const string json = """
            {
              "tag_name": "v2.5.0",
              "html_url": "https://github.com/mmmatveyz/OpenIsland/releases/tag/v2.5.0",
              "assets": [
                {
                  "name": "OpenIslandSetup-2.5.0.exe",
                  "browser_download_url": "https://github.com/mmmatveyz/OpenIsland/releases/download/v2.5.0/OpenIslandSetup-2.5.0.exe",
                  "digest": "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
                  "size": 12345678
                }
              ]
            }
            """;

        Updater.UpdateInfo? info = Updater.Parse(json, new Version(2, 0, 0));

        Assert.NotNull(info);
        Assert.Equal(new Version(2, 5, 0), info.Version);
        Assert.Equal("v2.5.0", info.Tag);
        Assert.EndsWith("OpenIslandSetup-2.5.0.exe", info.SetupUrl);
        Assert.Equal("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", info.Sha256);
    }

    [Fact]
    public void Parse_ReturnsNull_WhenVersionIsNotNewer()
    {
        const string json = """
            {
              "tag_name": "v2.0.0",
              "assets": []
            }
            """;

        Assert.Null(Updater.Parse(json, new Version(2, 0, 0)));
        Assert.Null(Updater.Parse(json, new Version(2, 1, 0)));
    }
}

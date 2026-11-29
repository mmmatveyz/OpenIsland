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

    [Fact]
    public void Parse_ExtractsReleaseBodyIntoNotes()
    {
        const string json = """
            {
              "tag_name": "v2.0.2",
              "html_url": "https://github.com/mmmatveyz/OpenIsland/releases/tag/v2.0.2",
              "body": "### Что нового (RU)\n- **Эквалайзер.** Живой спектр.\n",
              "assets": []
            }
            """;

        Updater.UpdateInfo? info = Updater.Parse(json, new Version(2, 0, 1));

        Assert.NotNull(info);
        Assert.Contains("Эквалайзер", info.Notes);
    }

    [Fact]
    public void ParseReleaseNotes_SelectsPreferredLanguageAndSkipsDownloadSection()
    {
        const string md = """
            ## OpenIsland v2.0.1

            ### Что нового (RU)
            - **Живой эквалайзер по WASAPI FFT.** Значок реагирует на звук.
            - **Перемотка музыки.** Полоса синхронизируется с плеером.

            ### What's New (EN)
            - **Real WASAPI FFT equalizer.** Bars bounce to system audio.
            - **Music seeking.** Slider syncs with the player.

            ### Скачать / Download
            - **Установщик / Installer:** `OpenIslandSetup-2.0.1.exe`
            """;

        var ru = Updater.ParseReleaseNotes(md, preferRussian: true);
        Assert.Equal(2, ru.Count);
        Assert.StartsWith("Живой эквалайзер", ru[0]);
        Assert.DoesNotContain(ru, s => s.Contains("OpenIslandSetup"));

        var en = Updater.ParseReleaseNotes(md, preferRussian: false);
        Assert.Equal(2, en.Count);
        Assert.StartsWith("Real WASAPI", en[0]);
        Assert.DoesNotContain(en, s => s.Contains("OpenIslandSetup"));
    }

    [Fact]
    public void ParseReleaseNotes_HandlesPlainBulletList()
    {
        const string md = """
            - **First fix:** Short note.
            * **Second fix:** Another note.
            """;

        var items = Updater.ParseReleaseNotes(md, preferRussian: true);
        Assert.Equal(2, items.Count);
        Assert.Equal("First fix: Short note.", items[0]);
        Assert.Equal("Second fix: Another note.", items[1]);
    }
}

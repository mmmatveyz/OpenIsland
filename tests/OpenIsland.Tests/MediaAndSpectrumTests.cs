using System;
using DynamicIsland.Services;
using Xunit;

namespace OpenIsland.Tests;

public class MediaAndSpectrumTests
{
    [Fact]
    public void DownsampleBars_ReturnsAllZeros_ForSilentOrSubFloorInput()
    {
        var bands = new float[48];
        Array.Fill(bands, 0.10f);
        var outBars = new float[4];

        Spectrum.DownsampleBars(bands, outBars);

        Assert.All(outBars, v => Assert.Equal(0f, v));
    }

    [Fact]
    public void DownsampleBars_PreservesFrequencyDistributionAndClampsOutput()
    {
        var lowBands = new float[48];
        lowBands[2] = 0.85f;
        var lowOut = new float[4];

        Spectrum.DownsampleBars(lowBands, lowOut);

        Assert.True(lowOut[0] > 0.7f);
        Assert.Equal(0f, lowOut[1]);
        Assert.Equal(0f, lowOut[2]);
        Assert.Equal(0f, lowOut[3]);

        var highBands = new float[48];
        highBands[40] = 2.0f;
        var highOut = new float[4];

        Spectrum.DownsampleBars(highBands, highOut);

        Assert.Equal(1.0f, highOut[3]);
        Assert.Equal(0f, highOut[0]);
    }

    [Fact]
    public void NormalizeTimeline_ClearsZeroDurationAndPre2000Timestamps()
    {
        var winrtZero = new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var (start, pos, dur, updated) = MediaService.NormalizeTimeline(
            TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromSeconds(12), winrtZero);

        Assert.Equal(TimeSpan.Zero, start);
        Assert.Equal(TimeSpan.Zero, pos);
        Assert.Equal(TimeSpan.Zero, dur);
        Assert.Equal(default, updated);
    }

    [Fact]
    public void NormalizeTimeline_SubtractsStartTimeAndClampsPosition()
    {
        var ts = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

        var (start, pos, dur, updated) = MediaService.NormalizeTimeline(
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(130),
            TimeSpan.FromSeconds(45),
            ts);

        Assert.Equal(TimeSpan.FromSeconds(10), start);
        Assert.Equal(TimeSpan.FromSeconds(35), pos);
        Assert.Equal(TimeSpan.FromSeconds(120), dur);
        Assert.Equal(ts, updated);

        var (_, clamped, _, _) = MediaService.NormalizeTimeline(
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(130),
            TimeSpan.FromSeconds(200),
            ts);

        Assert.Equal(TimeSpan.FromSeconds(120), clamped);
    }

    [Fact]
    public void ParseMetNo_ExtractsSnowCodeApparentTempUvAndPrecipitationChance()
    {
        const string json = """
            {
              "properties": {
                "timeseries": [
                  {
                    "time": "2026-11-29T09:00:00Z",
                    "data": {
                      "instant": {
                        "details": {
                          "air_pressure_at_sea_level": 1036.5,
                          "air_temperature": 0.8,
                          "apparent_air_temperature": -4.3,
                          "relative_humidity": 90.9,
                          "ultraviolet_index_clear_sky": 0.2,
                          "wind_from_direction": 250.0,
                          "wind_speed": 5.7
                        }
                      },
                      "next_1_hours": {
                        "summary": { "symbol_code": "lightsnow" },
                        "details": { "precipitation_amount": 0.1, "probability_of_precipitation": 38.5 }
                      },
                      "next_6_hours": {
                        "summary": { "symbol_code": "lightsnow" },
                        "details": { "precipitation_amount": 0.8, "probability_of_precipitation": 49.0 }
                      }
                    }
                  },
                  {
                    "time": "2026-11-29T10:00:00Z",
                    "data": {
                      "instant": {
                        "details": {
                          "air_temperature": 0.5,
                          "apparent_air_temperature": -4.6,
                          "ultraviolet_index_clear_sky": 0.3,
                          "wind_speed": 5.5
                        }
                      },
                      "next_1_hours": {
                        "summary": { "symbol_code": "snow" },
                        "details": { "precipitation_amount": 0.4, "probability_of_precipitation": 62.0 }
                      }
                    }
                  }
                ]
              }
            }
            """;

        var place = new Place(60.072, 30.393, "Бугры");
        var now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Local);
        var w = WeatherService.ParseMetNo(json, place, now);

        Assert.Equal("Бугры", w.Place);
        Assert.Equal(0.8, w.Temp, 3);
        Assert.Equal(-4.3, w.FeelsLike, 3);
        Assert.Equal(71, w.Code);
        Assert.Equal("Снег", WeatherService.Describe(w.Code));
        Assert.Equal(0.2, w.Uv, 3);
        Assert.Equal(0.1, w.PrecipNow, 3);
        Assert.Equal(62.0, w.PrecipChance, 3);
    }

    [Fact]
    public void WeatherDescribeAndGlyph_DistinguishSleetAndFreezingDrizzle()
    {
        Assert.Equal("Ледяная морось", WeatherService.Describe(56));
        Assert.Equal("Мокрый снег", WeatherService.Describe(66));
        Assert.Equal("Мокрый снег", WeatherService.Describe(67));
        Assert.Equal("❄", WeatherService.Glyph(66, true));
    }
}

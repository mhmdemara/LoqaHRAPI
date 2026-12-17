using LoqaHR.Services.Settings;

namespace LoqaHR.Tests;

public class TenantSettingsTests
{
    private static SettingDefinition Def(string key) => TenantSettingsCatalog.Find(key)!;

    [Theory]
    [InlineData("08:00", "08:00")]
    [InlineData("8:05", "08:05")]
    [InlineData("23:59", "23:59")]
    public void Time_is_normalised_to_HH_mm(string raw, string expected)
    {
        var (ok, value, _) = TenantSettings.Validate(Def(TenantSettingsCatalog.Keys.DailyEmailTime), raw);
        Assert.True(ok);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("24:00")]
    [InlineData("8")]
    [InlineData("abc")]
    [InlineData("12:60")]
    public void Time_rejects_what_is_not_a_time_of_day(string raw)
    {
        var (ok, _, message) = TenantSettings.Validate(Def(TenantSettingsCatalog.Keys.DailyEmailTime), raw);
        Assert.False(ok);
        Assert.False(string.IsNullOrEmpty(message));
    }

    [Fact]
    public void The_daily_email_settings_are_in_the_catalog_with_their_defaults()
    {
        Assert.Equal("true", Def(TenantSettingsCatalog.Keys.DailyEmailEnabled).Default);
        Assert.Equal("08:00", Def(TenantSettingsCatalog.Keys.DailyEmailTime).Default);
        Assert.Equal("Direct", Def(TenantSettingsCatalog.Keys.DailyEmailScope).Default);
    }
}

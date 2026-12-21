using AndreasReitberger.Maui.Attributes;
using AndreasReitberger.Maui.Helper;
using AndreasReitberger.Maui.Utilities;
using System.Reflection;

namespace AndreasReitberger.Maui.Test;

public class MauiAppSettingsObjectHelperTests
{
    [Test]
    public void GetSettingValue_ReadsPropertyAndField()
    {
        TestSettings settings = new() { Count = 12, Name = "sample" };
        FieldInfo field = typeof(TestSettings).GetField(nameof(TestSettings.Name))!;
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MauiAppSettingsObjectHelper.GetSettingValue(field, settings), Is.EqualTo("sample"));
            Assert.That(MauiAppSettingsObjectHelper.GetSettingValue(property, settings), Is.EqualTo(12));
        }
    }

    public class MauiAppSettingsServiceTests
    {
        [Test]
        public async Task ToDictionaryAsync_SkipsMembersWithoutSettingAttributes()
        {
            MauiAppSettingsService service = new();

            Dictionary<string, Tuple<object?, Type>> result =
                await service.ToDictionaryAsync(new UnannotatedSettings());

            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task ToDictionaryAsync_SecureOnlySkipsNonSecureSettings()
        {
            MauiAppSettingsService service = new();

            Dictionary<string, Tuple<object?, Type>> result =
                await service.ToDictionaryAsync(new NonSecureSettings(), secureOnly: true);

            Assert.That(result, Is.Empty);
        }

        sealed class UnannotatedSettings
        {
            public int Value { get; set; }
        }

        sealed class NonSecureSettings
        {
            [MauiAppSetting]
            public int Value { get; set; }
        }
    }

    [Test]
    public void SetSettingValue_ConvertsValuesForPropertiesAndFields()
    {
        TestSettings settings = new();
        FieldInfo field = typeof(TestSettings).GetField(nameof(TestSettings.Name))!;
        FieldInfo fieldCount = typeof(TestSettings).GetField(nameof(TestSettings.FieldCount))!;
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        MauiAppSettingsObjectHelper.SetSettingValue(field, settings, "updated", typeof(string));
        MauiAppSettingsObjectHelper.SetSettingValue(fieldCount, settings, "24", typeof(int));
        MauiAppSettingsObjectHelper.SetSettingValue(property, settings, "42", typeof(int));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.Name, Is.EqualTo("updated"));
            Assert.That(settings.FieldCount, Is.EqualTo(24));
            Assert.That(settings.Count, Is.EqualTo(42));
        }
    }

    [Test]
    public void SetSettingValue_AllowsNullForNullableMembers()
    {
        TestSettings settings = new() { Name = "before" };
        FieldInfo field = typeof(TestSettings).GetField(nameof(TestSettings.Name))!;

        MauiAppSettingsObjectHelper.SetSettingValue(field, settings, null, typeof(string));

        Assert.That(settings.Name, Is.Null);
    }

    [Test]
    public void SetSettingValue_ConvertsEnumNamesWithoutCaseSensitivity()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Mode))!;

        MauiAppSettingsObjectHelper.SetSettingValue(property, settings, "rEAd", typeof(TestMode));

        Assert.That(settings.Mode, Is.EqualTo(TestMode.Read));
    }

    [Test]
    public void SetSettingValue_ReportsInvalidConversions()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        Assert.Throws<FormatException>(() =>
            MauiAppSettingsObjectHelper.SetSettingValue(property, settings, "not a number", typeof(int)));
    }

    [Test]
    public void SetSettingValue_RejectsNullForNonNullableMembers()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        Assert.Throws<ArgumentException>(() =>
            MauiAppSettingsObjectHelper.SetSettingValue(property, settings, null, typeof(int)));
    }

    [Test]
    public void GetDefaultValue_UsesConfiguredAndTypeDefaults()
    {
        MauiAppSettingAttribute configured = new() { DefaultValue = "17" };
        MauiAppSettingAttribute version = new() { DefaultValue = "1.2.3" };
        MauiAppSettingAttribute unspecified = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MauiAppSettingsObjectHelper.GetDefaultValue(configured, typeof(int)), Is.EqualTo(17));
            Assert.That(MauiAppSettingsObjectHelper.GetDefaultValue(version, typeof(Version)), Is.EqualTo(new Version(1, 2, 3)));
            Assert.That(MauiAppSettingsObjectHelper.GetDefaultValue(unspecified, typeof(int)), Is.EqualTo(0));
        }
    }

    [Test]
    public void GetFullSettingName_UsesExplicitNameOrMemberAndType()
    {
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        string explicitName = MauiAppSettingNameFormater.GetFullSettingName(
            typeof(TestSettings), property, new MauiAppSettingAttribute { Name = "Custom" });
        string memberName = MauiAppSettingNameFormater.GetFullSettingName(
            typeof(TestSettings), property, new MauiAppSettingAttribute());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(explicitName, Is.EqualTo("AR_v1_Custom"));
            Assert.That(memberName, Is.EqualTo($"AR_v1_{nameof(TestSettings.Count)}_{typeof(TestSettings)}"));
        }
    }

    enum TestMode
    {
        None,
        Read,
    }

    sealed class TestSettings
    {
        public string? Name;
        public int FieldCount = 0;
        public int Count { get; set; }
        public TestMode Mode { get; set; }
    }
}

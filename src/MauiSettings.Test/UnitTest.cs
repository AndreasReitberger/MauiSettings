using AndreasReitberger.Maui.Attributes;
using AndreasReitberger.Maui.Helper;
using AndreasReitberger.Maui.Utilities;
using System.Reflection;

namespace AndreasReitberger.Maui.Test;

public class MauiSettingsObjectHelperTests
{
    [Test]
    public void GetSettingValue_ReadsPropertyAndField()
    {
        TestSettings settings = new() { Count = 12, Name = "sample" };
        FieldInfo field = typeof(TestSettings).GetField(nameof(TestSettings.Name))!;
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MauiSettingsObjectHelper.GetSettingValue(field, settings), Is.EqualTo("sample"));
            Assert.That(MauiSettingsObjectHelper.GetSettingValue(property, settings), Is.EqualTo(12));
        }
    }

    [Test]
    public void SetSettingValue_ConvertsValuesForPropertiesAndFields()
    {
        TestSettings settings = new();
        FieldInfo field = typeof(TestSettings).GetField(nameof(TestSettings.Name))!;
        FieldInfo fieldCount = typeof(TestSettings).GetField(nameof(TestSettings.FieldCount))!;
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        MauiSettingsObjectHelper.SetSettingValue(field, settings, "updated", typeof(string));
        MauiSettingsObjectHelper.SetSettingValue(fieldCount, settings, "24", typeof(int));
        MauiSettingsObjectHelper.SetSettingValue(property, settings, "42", typeof(int));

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

        MauiSettingsObjectHelper.SetSettingValue(field, settings, null, typeof(string));

        Assert.That(settings.Name, Is.Null);
    }

    [Test]
    public void SetSettingValue_ConvertsEnumNamesWithoutCaseSensitivity()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Mode))!;

        MauiSettingsObjectHelper.SetSettingValue(property, settings, "rEAd", typeof(TestMode));

        Assert.That(settings.Mode, Is.EqualTo(TestMode.Read));
    }

    [Test]
    public void SetSettingValue_ReportsInvalidConversions()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        Assert.Throws<FormatException>(() =>
            MauiSettingsObjectHelper.SetSettingValue(property, settings, "not a number", typeof(int)));
    }

    [Test]
    public void SetSettingValue_RejectsNullForNonNullableMembers()
    {
        TestSettings settings = new();
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        Assert.Throws<ArgumentException>(() =>
            MauiSettingsObjectHelper.SetSettingValue(property, settings, null, typeof(int)));
    }

    [Test]
    public void GetDefaultValue_UsesConfiguredAndTypeDefaults()
    {
        MauiSettingAttribute configured = new() { DefaultValue = "17" };
        MauiSettingAttribute version = new() { DefaultValue = "1.2.3" };
        MauiSettingAttribute unspecified = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MauiSettingsObjectHelper.GetDefaultValue(configured, typeof(int)), Is.EqualTo(17));
            Assert.That(MauiSettingsObjectHelper.GetDefaultValue(version, typeof(Version)), Is.EqualTo(new Version(1, 2, 3)));
            Assert.That(MauiSettingsObjectHelper.GetDefaultValue(unspecified, typeof(int)), Is.EqualTo(0));
        }
    }

    [Test]
    public void GetFullSettingName_UsesExplicitNameOrMemberAndType()
    {
        PropertyInfo property = typeof(TestSettings).GetProperty(nameof(TestSettings.Count))!;

        string explicitName = MauiSettingNameFormater.GetFullSettingName(
            typeof(TestSettings), property, new MauiSettingAttribute { Name = "Custom" });
        string memberName = MauiSettingNameFormater.GetFullSettingName(
            typeof(TestSettings), property, new MauiSettingAttribute());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(explicitName, Is.EqualTo("AR_v1_Custom"));
            Assert.That(memberName, Is.EqualTo($"AR_v1_{nameof(TestSettings.Count)}_{typeof(TestSettings)}"));
        }
    }

    [Test]
    public void SettingsObject_IsLazilyCreatedAndReused()
    {
        TestSettings first = MauiSettings<TestSettings>.SettingsObject;
        TestSettings second = MauiSettings<TestSettings>.SettingsObject;

        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void LoadSettings_NullUsesConfiguredNullGuard()
    {
        bool originalValue = MauiSettings<TestSettings>.ThrowIfSettingsObjectIsNull;
        try
        {
            MauiSettings<TestSettings>.ThrowIfSettingsObjectIsNull = false;
            Assert.DoesNotThrow(() => MauiSettings<TestSettings>.LoadSettings((object?)null));

            MauiSettings<TestSettings>.ThrowIfSettingsObjectIsNull = true;
            Assert.Throws<ArgumentNullException>(() => MauiSettings<TestSettings>.LoadSettings((object?)null));
        }
        finally
        {
            MauiSettings<TestSettings>.ThrowIfSettingsObjectIsNull = originalValue;
        }
    }

    [Test]
    public async Task ToDictionaryAsync_SkipsMembersWithoutSettingAttributes()
    {
        Dictionary<string, Tuple<object?, Type>> result =
            await MauiSettings<TestSettings>.ToDictionaryAsync(new TestSettings());

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task ToDictionaryAsync_SecureOnlySkipsNonSecureSettings()
    {
        Dictionary<string, Tuple<object?, Type>> result =
            await MauiSettings<NonSecureSettings>.ToDictionaryAsync(new NonSecureSettings(), secureOnly: true);

        Assert.That(result, Is.Empty);
    }

    public enum TestMode
    {
        None,
        Read,
    }

    public sealed class TestSettings
    {
        public string? Name;
        public int FieldCount = 0;
        public int Count { get; set; }
        public TestMode Mode { get; set; }
    }

    public sealed class NonSecureSettings
    {
        [MauiSetting]
        public int Value { get; set; }
    }
}

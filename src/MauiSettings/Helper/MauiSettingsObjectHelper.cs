using AndreasReitberger.Maui.Attributes;
using System.Reflection;

namespace AndreasReitberger.Maui.Helper
{
    /*
     * Based on the idea of Advexp.Settings.Local by Alexey Ivakin
     * Repo: https://bitbucket.org/advexp/component-advexp.settings
     * License: Apache-2.0 (https://licenses.nuget.org/Apache-2.0)
     * 
     * Modifed by Andreas Reitberger to work on .NET MAUI
     */
#if MauiAppSettings
    internal class MauiAppSettingsObjectHelper
#else
    internal class MauiSettingsObjectHelper
#endif
    {
        public static object? GetSettingValue(MemberInfo mi, object? o)
        {
            if (mi is FieldInfo fieldInfo)
            {
                return fieldInfo.GetValue(o);
            }
            else if (mi is PropertyInfo propertyInfo)
            {
                return propertyInfo.GetValue(o);
            }
            return (mi as PropertyInfo)?.GetMethod?.Invoke(o, []);
        }

        public static void SetSettingValue(MemberInfo memberInfo, object? settings, object? settingValue, Type? settingType)
        {
            ArgumentNullException.ThrowIfNull(memberInfo);
            Type targetType = settingType ?? GetSettingType(memberInfo) ?? typeof(object);
            if (settingValue is null)
            {
                if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null)
                    throw new ArgumentException($"A null value cannot be assigned to {memberInfo.Name}.", nameof(settingValue));
            }
            else if (!targetType.IsInstanceOfType(settingValue))
            {
                settingValue = GetConvertedTypeValue(settingValue, targetType);
            }

            switch (memberInfo)
            {
                case FieldInfo fieldInfo:
                    fieldInfo.SetValue(settings, settingValue);
                    break;
                case PropertyInfo propertyInfo:
                    MethodInfo setMethod = propertyInfo.SetMethod
                        ?? throw new InvalidOperationException($"Cannot set {memberInfo.Name}; the property is read-only.");
                    setMethod.Invoke(settings, [settingValue]);
                    break;
                default:
                    throw new NotSupportedException($"The member type '{memberInfo.MemberType}' is not supported for {memberInfo.Name}.");
            }
        }

        public static Type? GetSettingType(MemberInfo memberInfo)
        {
            try
            {
                if (memberInfo is FieldInfo fieldInfo)
                {
                    return fieldInfo.FieldType;
                }
                if (memberInfo is PropertyInfo propertyInfo)
                {
                    return propertyInfo.PropertyType;
                }
                else
                    return default;
            }
            catch (Exception exc)
            {
                throw new NotSupportedException($"MauiSettings: The type '{memberInfo.GetType()}' is not supported for the field: {memberInfo.Name}", exc);
            }
        }

        public static object? GetTypeDefaultValue(Type? type)
        {
            if (type is not null && type.GetTypeInfo().IsValueType)
            {
                return Activator.CreateInstance(type);
            }
            return null;
        }

#if MauiAppSettings
        public static object? GetDefaultValue(MauiAppSettingBaseAttribute? attr, Type? settingType)
#else
        public static object? GetDefaultValue(MauiSettingBaseAttribute? attr, Type? settingType)
#endif
        {
            settingType ??= typeof(object);
            try
            {
                if (attr is not null && attr.DefaultValueInUse)
                {
                    object? obj = attr.DefaultValue;
                    if (obj is null)
                        return GetTypeDefaultValue(settingType);
                    if (obj?.GetType() != settingType)
                    {
                        if (obj?.GetType() == typeof(string))
                        {
                            // Try to pass the string object for the constructor
                            //return Activator.CreateInstance(settingType, new string[] { obj as string });
                            return GetConvertedTypeValue(obj, settingType);
                        }
                    }
                    return obj;
                }
                return GetTypeDefaultValue(settingType);
            }
            catch (Exception)
            {
                return GetTypeDefaultValue(settingType);
            }
        }

        public static object? GetConvertedTypeValue(object setting, Type settingsType)
        {
            ArgumentNullException.ThrowIfNull(setting);
            ArgumentNullException.ThrowIfNull(settingsType);

            Type conversionType = Nullable.GetUnderlyingType(settingsType) ?? settingsType;
            if (conversionType.IsInstanceOfType(setting))
                return setting;
            if (conversionType.IsEnum)
                return setting is string enumName
                    ? Enum.Parse(conversionType, enumName, ignoreCase: true)
                    : Enum.ToObject(conversionType, setting);

            if (setting is string text)
            {
                ConstructorInfo? stringConstructor = conversionType.GetConstructor([typeof(string)]);
                if (stringConstructor is not null)
                    return stringConstructor.Invoke([text]);
            }

            return Convert.ChangeType(setting, conversionType);
        }
    }
}

using System;
using System.Globalization;
using System.Text;
using Microsoft.Win32;

namespace FapeXPlus.Services
{
    public static class RegistryValueCodec
    {
        public static string Encode(object value, RegistryValueKind kind)
        {
            if (value == null)
            {
                return "";
            }

            switch (kind)
            {
                case RegistryValueKind.DWord:
                case RegistryValueKind.QWord:
                    return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                case RegistryValueKind.Binary:
                    return Convert.ToBase64String((byte[])value);
                case RegistryValueKind.MultiString:
                    return string.Join("\u001F", (string[])value);
                default:
                    return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            }
        }

        public static object Decode(string encoded, RegistryValueKind kind)
        {
            if (encoded == null)
            {
                encoded = "";
            }

            switch (kind)
            {
                case RegistryValueKind.DWord:
                    return (int)long.Parse(encoded, CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord:
                    return long.Parse(encoded, CultureInfo.InvariantCulture);
                case RegistryValueKind.Binary:
                    return Convert.FromBase64String(encoded);
                case RegistryValueKind.MultiString:
                    return encoded.Length == 0 ? new string[0] : encoded.Split(new[] { '\u001F' }, StringSplitOptions.None);
                default:
                    return encoded;
            }
        }

        public static bool Matches(object current, RegistryValueKind currentKind, object target, RegistryValueKind targetKind)
        {
            if (current == null || target == null)
            {
                return current == null && target == null;
            }

            if (currentKind != targetKind)
            {
                return false;
            }

            return string.Equals(Encode(current, currentKind), Encode(target, targetKind), StringComparison.Ordinal);
        }

        public static RegistryValueKind ParseKind(string kind)
        {
            try
            {
                return (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), kind, true);
            }
            catch
            {
                return RegistryValueKind.String;
            }
        }

        public static string ToRegString(RegistryValueKind kind, string encoded)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord:
                    return "dword:" + encoded;
                case RegistryValueKind.QWord:
                    return "qword:" + encoded;
                case RegistryValueKind.Binary:
                    return "hex:" + encoded;
                default:
                    return "string:" + encoded;
            }
        }
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

namespace FapeXPlus.Core
{
    /// <summary>
    /// Loads XAML that is embedded into the executable. Runtime XAML keeps the
    /// project buildable with the .NET Framework compiler that ships with Windows.
    /// </summary>
    public static class XamlLoader
    {
        public static T Load<T>(string resourceName) where T : class
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("缺少界面资源: " + resourceName);
                }

                object value = XamlReader.Load(stream);
                T typed = value as T;
                if (typed == null)
                {
                    throw new InvalidOperationException("界面资源类型不正确: " + resourceName);
                }

                return typed;
            }
        }

        public static object Load(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("缺少界面资源: " + resourceName);
                }

                return XamlReader.Load(stream);
            }
        }
    }
}

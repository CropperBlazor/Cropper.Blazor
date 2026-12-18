using System;
#if NET8_0_OR_GREATER
using System.Collections.Frozen;
#endif
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Extension methods for enumerated types.
    /// </summary>
    public static class EnumExtensions
    {
        /// <summary>
        /// Convert a enumeration to a string value.
        /// </summary>
        /// <typeparam name="T">The type of the enumeration.</typeparam>
        /// <param name="type">The 'this' object reference.</param>
        /// <returns>The <see cref="string"/> representation of the enumerated EnumMember attribute value.</returns>
        public static string? ToEnumString<T>([NotNull] this T type) where T : Enum
        {
            return EnumStringCache<T>.Values.TryGetValue(type, out string? value) ? value : null;
        }

        private static class EnumStringCache<T> where T : Enum
        {
#if NET8_0_OR_GREATER
            internal static readonly FrozenDictionary<T, string?> Values = BuildMap().ToFrozenDictionary();
#else
            internal static readonly Dictionary<T, string?> Values = BuildMap();
#endif

            private static Dictionary<T, string?> BuildMap()
            {
                Type enumType = typeof(T);
                Dictionary<T, string?> map = new();

                foreach (FieldInfo field in enumType.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    T value = (T)field.GetValue(null)!;
                    EnumMemberAttribute? enumMemberAttribute = field.GetCustomAttribute<EnumMemberAttribute>(inherit: true);
                    map[value] = enumMemberAttribute?.Value;
                }

                return map;
            }
        }
    }
}

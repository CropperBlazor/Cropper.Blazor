using System;
using System.Reflection;

namespace Cropper.Blazor.Testing
{
    public static class ReflectionExtensions
    {
        /// <summary>
        /// Uses reflection to get the field value from an object.
        /// </summary>
        /// <param name="instance">The instance object.</param>
        /// <param name="fieldName">The field's name which is to be fetched.</param>
        /// <returns>The field value from the <see cref="object"/>.</returns>
        public static object GetInstanceField(this object instance, string fieldName)
        {
            BindingFlags bindFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Static;

            Type type = instance.GetType();
            FieldInfo? field = type.GetField(fieldName, bindFlags);

            return field!.GetValue(instance)!;
        }

        /// <summary>
        /// Uses reflection to set the field value on an object.
        /// </summary>
        /// <param name="instance">The instance object.</param>
        /// <param name="fieldName">The field's name which is to be updated.</param>
        /// <param name="value">The value to assign.</param>
        public static void SetInstanceField(this object instance, string fieldName, object? value)
        {
            BindingFlags bindFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Static;

            Type type = instance.GetType();
            FieldInfo? field = type.GetField(fieldName, bindFlags);

            ArgumentNullException.ThrowIfNull(field);
            field.SetValue(instance, value);
        }

        public static TAttribute GetCustomAttribute<TAttribute>(this MethodInfo methodInfo)
            where TAttribute : Attribute
        {
            ArgumentNullException.ThrowIfNull(methodInfo);

            object? attribute = methodInfo.GetCustomAttribute(typeof(TAttribute), false);

            ArgumentNullException.ThrowIfNull(attribute);

            return (TAttribute)attribute;
        }
    }
}

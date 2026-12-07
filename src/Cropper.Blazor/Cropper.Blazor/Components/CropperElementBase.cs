using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Provides shared parameters, automatic module loading, and element reference access for standalone Cropper.js v2 custom element wrappers.
    /// </summary>
    public abstract class CropperElementBase : ComponentBase
    {
        [Inject]
        private IServiceProvider? ServiceProvider { get; set; }

        /// <summary>
        /// Gets the underlying JavaScript interop service when registered in dependency injection.
        /// </summary>
        protected ICropperJsInterop? CropperJsInterop =>
            ServiceProvider?.GetService(typeof(ICropperJsInterop)) as ICropperJsInterop;

        /// <summary>
        /// Gets a reference to the rendered Cropper.js custom HTML element.
        /// </summary>
        public ElementReference ElementReference { get; protected set; }

        /// <summary>
        /// User class names, separated by space.
        /// </summary>
        [Parameter]
        public string? Class { get; set; }

        /// <summary>
        /// Hides the Cropper.js custom element when set to <see langword="true"/>.
        /// </summary>
        [Parameter]
        public bool? Hidden { get; set; }

        /// <summary>
        /// Sets the shadow root mode for the custom element (for example <c>"open"</c> or <c>"closed"</c>).
        /// </summary>
        [Parameter]
        public string? ShadowRootMode { get; set; }

        /// <summary>
        /// Enables or disables the default slot for the custom element.
        /// </summary>
        [Parameter]
        public bool? Slottable { get; set; }

        /// <summary>
        /// Sets the theme color for the custom element.
        /// </summary>
        [Parameter]
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Gets custom element attributes forwarded to the rendered Cropper.js element.
        /// </summary>
        [Parameter]
        public IReadOnlyDictionary<string, object>? InputAttributes { get; set; }

        /// <summary>
        /// Captures all additional attributes passed to the component that do not match declared parameters.
        /// </summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        /// <summary>
        /// Content rendered inside the Cropper.js custom element.
        /// </summary>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        private IReadOnlyDictionary<string, object>? CachedAttributes;

        /// <summary>
        /// Gets additional attributes to render on the Cropper.js custom element.
        /// </summary>
        protected IReadOnlyDictionary<string, object>? Attributes => CachedAttributes;

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            CachedAttributes = BuildAttributes();
            base.OnParametersSet();
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                ICropperJsInterop? cropperJsInterop = CropperJsInterop;

                if (cropperJsInterop is not null)
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(() => cropperJsInterop.TryLoadModuleAsync());
                }
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// Formats a nullable boolean attribute for Cropper.js custom elements, emitting a boolean attribute for <see langword="true"/>,
        /// <c>"false"</c> for <see langword="false"/>, and omitting the attribute when <see langword="null"/>.
        /// </summary>
        /// <param name="value">The nullable boolean value.</param>
        /// <returns>The Blazor attribute value to render, or <see langword="null"/> to omit the attribute.</returns>
        protected static object? FormatBooleanAttribute(bool? value) =>
            value.HasValue ? (value.Value ? true : "false") : null;

        /// <summary>
        /// Formats a nullable decimal attribute using <see cref="CultureInfo.InvariantCulture"/>.
        /// </summary>
        /// <param name="value">The nullable decimal value.</param>
        /// <returns>The invariant string representation, or <see langword="null"/> to omit the attribute.</returns>
        protected static string? FormatDecimalAttribute(decimal? value) =>
            value?.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Formats a nullable enum attribute using its <see cref="System.Runtime.Serialization.EnumMemberAttribute"/> value.
        /// </summary>
        /// <typeparam name="TEnum">The enum type.</typeparam>
        /// <param name="value">The nullable enum value.</param>
        /// <returns>The serialized enum string, or <see langword="null"/> to omit the attribute.</returns>
        protected static string? FormatEnumAttribute<TEnum>(TEnum? value)
            where TEnum : struct, Enum =>
            value.HasValue ? value.Value.ToEnumString() : null;

        private IReadOnlyDictionary<string, object>? BuildAttributes()
        {
            if ((InputAttributes is null || InputAttributes.Count == 0)
                && (AdditionalAttributes is null || AdditionalAttributes.Count == 0))
            {
                return null;
            }

            if (InputAttributes is null || InputAttributes.Count == 0)
            {
                return AdditionalAttributes;
            }

            if (AdditionalAttributes is null || AdditionalAttributes.Count == 0)
            {
                return InputAttributes;
            }

            Dictionary<string, object> mergedAttributes = new(AdditionalAttributes.Count + InputAttributes.Count);

            foreach (KeyValuePair<string, object> attribute in AdditionalAttributes)
            {
                mergedAttributes[attribute.Key] = attribute.Value;
            }

            foreach (KeyValuePair<string, object> attribute in InputAttributes)
            {
                mergedAttributes[attribute.Key] = attribute.Value;
            }

            return mergedAttributes;
        }
    }
}

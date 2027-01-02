using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Provides shared parameters, automatic module loading, event lifecycle management, and element reference access
    /// for standalone Cropper.js v2 custom element wrappers.
    /// </summary>
    public abstract class CropperElementBase : ComponentBase, IAsyncDisposable
    {
        private readonly HashSet<string> _subscribedEvents = new(StringComparer.Ordinal);
        private IReadOnlyDictionary<string, object>? CachedAttributes;
        private IReadOnlyDictionary<string, object>? PreviousInputAttributes;
        private IReadOnlyDictionary<string, object>? PreviousAdditionalAttributes;
        private DotNetObjectReference<CropperElementBase>? ElementEventReference;
        private ICropperJsInterop? CachedCropperJsInterop;
        private bool HasResolvedJsInterop;
        private bool IsRendered;
        private bool EventSubscriptionsDirty = true;
        private int DisposedState;

        [Inject]
        private IServiceProvider? ServiceProvider { get; set; }

        /// <summary>
        /// Gets the underlying JavaScript interop service when registered in dependency injection.
        /// </summary>
        protected ICropperJsInterop? CropperJsInterop
        {
            get
            {
                if (!HasResolvedJsInterop && ServiceProvider is not null)
                {
                    CachedCropperJsInterop = ServiceProvider.GetService(typeof(ICropperJsInterop)) as ICropperJsInterop;
                    HasResolvedJsInterop = true;
                }

                return CachedCropperJsInterop;
            }
        }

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

        /// <summary>
        /// Gets a value indicating whether this component has been disposed.
        /// </summary>
        protected bool IsDisposed => Volatile.Read(ref DisposedState) != CropperInteropDefaults.StateInactive;

        /// <summary>
        /// Gets additional attributes to render on the Cropper.js custom element.
        /// </summary>
        protected IReadOnlyDictionary<string, object>? Attributes => CachedAttributes;

        /// <summary>
        /// Adds CSS styles to the shadow root of this Cropper.js custom element.
        /// </summary>
        /// <param name="styles">CSS text to append to the element shadow root.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask AddStylesAsync(string styles, CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ElementAddStylesAsync(ElementReference, styles, cancellationToken);
        }

        /// <summary>
        /// Waits until the next DOM update cycle on this Cropper.js custom element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask NextTickAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ElementNextTickAsync(ElementReference, cancellationToken);
        }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            EventSubscriptionsDirty = true;

            if (!ReferenceEquals(InputAttributes, PreviousInputAttributes)
                || !ReferenceEquals(AdditionalAttributes, PreviousAdditionalAttributes))
            {
                PreviousInputAttributes = InputAttributes;
                PreviousAdditionalAttributes = AdditionalAttributes;
                CachedAttributes = BuildAttributes();
            }

            base.OnParametersSet();
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            ICropperJsInterop? cropperJsInterop = CropperJsInterop;

            if (firstRender)
            {
                IsRendered = true;

                if (cropperJsInterop is not null)
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(() => cropperJsInterop.TryLoadModuleAsync());
                }
            }

            if (EventSubscriptionsDirty && cropperJsInterop is not null && !IsDisposed)
            {
                EventSubscriptionsDirty = false;
                await SyncEventSubscriptionsAsync(cropperJsInterop);
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// Returns the active DOM event subscriptions desired by this element wrapper.
        /// Subclasses should only yield events whose corresponding <see cref="EventCallback"/> has a delegate.
        /// </summary>
        /// <returns>A list of <c>(EventType, MethodName)</c> tuples to subscribe.</returns>
        protected virtual IReadOnlyList<(string EventType, string MethodName)> GetDesiredEventSubscriptions() =>
            Array.Empty<(string EventType, string MethodName)>();

        /// <summary>
        /// Gets the required <see cref="ICropperJsInterop"/> service or throws <see cref="InvalidOperationException"/> if unregistered.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>The registered <see cref="ICropperJsInterop"/> instance.</returns>
        protected ICropperJsInterop GetRequiredJsInterop() =>
            CropperJsInterop ?? throw new InvalidOperationException(CropperErrorMessages.CropperJsInteropNotRegistered);

        /// <summary>
        /// Formats a nullable boolean attribute for Cropper.js custom elements, emitting a boolean attribute for <see langword="true"/>,
        /// <c>"false"</c> for <see langword="false"/>, and omitting the attribute when <see langword="null"/>.
        /// </summary>
        /// <param name="value">The nullable boolean value.</param>
        /// <returns>The Blazor attribute value to render, or <see langword="null"/> to omit the attribute.</returns>
        protected static object? FormatBooleanAttribute(bool? value) =>
            value.HasValue ? (value.Value ? true : CropperInteropDefaults.BooleanFalseAttributeValue) : null;

        /// <summary>
        /// Formats a nullable decimal attribute using <see cref="CultureInfo.InvariantCulture"/>.
        /// </summary>
        /// <param name="value">The nullable decimal value.</param>
        /// <returns>The invariant string representation, or <see langword="null"/> to omit the attribute.</returns>
        protected static string? FormatDecimalAttribute(decimal? value) =>
            value?.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Formats a nullable decimal attribute that must revert to <paramref name="defaultValue"/> when cleared after
        /// having been set, preventing Cropper.js v2's <c>attributeChangedCallback</c> from coercing <c>Number(null)</c> to <c>0</c>.
        /// </summary>
        /// <param name="value">The nullable decimal value.</param>
        /// <param name="hasRenderedValue">Tracks whether a non-null attribute value has been rendered previously.</param>
        /// <param name="defaultValue">The Cropper.js default value to emit when <paramref name="value"/> is cleared back to <see langword="null"/>.</param>
        /// <returns>The invariant string representation, or <see langword="null"/> when never set.</returns>
        protected static string? FormatResettableDecimalAttribute(
            decimal? value,
            ref bool hasRenderedValue,
            decimal defaultValue)
        {
            if (value.HasValue)
            {
                hasRenderedValue = true;
                return FormatDecimalAttribute(value);
            }

            return hasRenderedValue
                ? FormatDecimalAttribute(defaultValue)
                : null;
        }

        /// <summary>
        /// Formats a nullable enum attribute using its <see cref="System.Runtime.Serialization.EnumMemberAttribute"/> value.
        /// </summary>
        /// <typeparam name="TEnum">The enum type.</typeparam>
        /// <param name="value">The nullable enum value.</param>
        /// <returns>The serialized enum string, or <see langword="null"/> to omit the attribute.</returns>
        protected static string? FormatEnumAttribute<TEnum>(TEnum? value)
            where TEnum : struct, Enum =>
            value.HasValue ? value.Value.ToEnumString() : null;

        /// <summary>
        /// Formats a nullable enum attribute that must revert to <paramref name="defaultValue"/> when cleared after
        /// having been set, preventing Cropper.js v2's <c>attributeChangedCallback</c> from assigning <see langword="null"/>
        /// instead of the element's default mode.
        /// </summary>
        /// <typeparam name="TEnum">The enum type.</typeparam>
        /// <param name="value">The nullable enum value.</param>
        /// <param name="hasRenderedValue">Tracks whether a non-null attribute value has been rendered previously.</param>
        /// <param name="defaultValue">The Cropper.js default enum value to emit when <paramref name="value"/> is cleared back to <see langword="null"/>.</param>
        /// <returns>The serialized enum string, or <see langword="null"/> when never set.</returns>
        protected static string? FormatResettableEnumAttribute<TEnum>(
            TEnum? value,
            ref bool hasRenderedValue,
            TEnum defaultValue)
            where TEnum : struct, Enum
        {
            if (value.HasValue)
            {
                hasRenderedValue = true;
                return FormatEnumAttribute(value);
            }

            return hasRenderedValue
                ? FormatEnumAttribute<TEnum>(defaultValue)
                : null;
        }

        /// <summary>
        /// Formats a nullable string attribute that must revert to <paramref name="defaultValue"/> when cleared after
        /// having been set, preventing Cropper.js v2's <c>attributeChangedCallback</c> from assigning <see langword="null"/>
        /// instead of the element's default string token (for example <c>"auto"</c>).
        /// </summary>
        /// <param name="value">The nullable string value.</param>
        /// <param name="hasRenderedValue">Tracks whether a non-null attribute value has been rendered previously.</param>
        /// <param name="defaultValue">The Cropper.js default value to emit when <paramref name="value"/> is cleared back to <see langword="null"/>.</param>
        /// <returns>The attribute string value, or <see langword="null"/> when never set.</returns>
        protected static string? FormatResettableStringAttribute(
            string? value,
            ref bool hasRenderedValue,
            string defaultValue)
        {
            if (value is not null)
            {
                hasRenderedValue = true;
                return value;
            }

            return hasRenderedValue
                ? defaultValue
                : null;
        }

        /// <inheritdoc />
        public virtual async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref DisposedState, CropperInteropDefaults.StateActive) != CropperInteropDefaults.StateInactive)
            {
                return;
            }

            ICropperJsInterop? cropperJsInterop = CropperJsInterop;

            if (IsRendered && _subscribedEvents.Count > 0 && cropperJsInterop is not null)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(
                    () => cropperJsInterop.UnsubscribeElementEventsAsync(ElementReference));
                _subscribedEvents.Clear();
            }

            ElementEventReference?.Dispose();
            ElementEventReference = null;

            GC.SuppressFinalize(this);
        }

        private async Task SyncEventSubscriptionsAsync(ICropperJsInterop cropperJsInterop)
        {
            IReadOnlyList<(string EventType, string MethodName)> desired = GetDesiredEventSubscriptions();

            if (IsEventSubscriptionSetUnchanged(desired))
            {
                return;
            }

            HashSet<string> desiredNames = new(StringComparer.Ordinal);

            for (int i = 0; i < desired.Count; i++)
            {
                (string eventType, string methodName) = desired[i];
                desiredNames.Add(eventType);

                if (_subscribedEvents.Contains(eventType))
                {
                    continue;
                }

                ElementEventReference ??= DotNetObjectReference.Create(this);

                bool subscribed = false;

                await SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
                {
                    await cropperJsInterop.SubscribeElementEventAsync(
                        ElementReference,
                        eventType,
                        ElementEventReference,
                        methodName);
                    subscribed = true;
                });

                if (IsDisposed)
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(
                        () => cropperJsInterop.UnsubscribeElementEventsAsync(ElementReference, eventType));
                    return;
                }

                if (subscribed)
                {
                    _subscribedEvents.Add(eventType);
                }
            }

            List<string>? toRemove = null;

            foreach (string existingEvent in _subscribedEvents)
            {
                if (!desiredNames.Contains(existingEvent))
                {
                    toRemove ??= new List<string>();
                    toRemove.Add(existingEvent);
                }
            }

            if (toRemove is not null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    string eventType = toRemove[i];
                    await SafeJsInterop.TryIgnoreDisconnectAsync(
                        () => cropperJsInterop.UnsubscribeElementEventsAsync(ElementReference, eventType));
                    _subscribedEvents.Remove(eventType);
                }
            }
        }

        private bool IsEventSubscriptionSetUnchanged(IReadOnlyList<(string EventType, string MethodName)> desired)
        {
            if (desired.Count != _subscribedEvents.Count)
            {
                return false;
            }

            for (int i = 0; i < desired.Count; i++)
            {
                if (!_subscribedEvents.Contains(desired[i].EventType))
                {
                    return false;
                }
            }

            return true;
        }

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

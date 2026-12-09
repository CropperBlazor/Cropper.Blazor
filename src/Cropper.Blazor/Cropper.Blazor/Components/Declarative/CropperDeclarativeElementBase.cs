using System;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Provides shared cascading parent access and base element parameters for declarative
    /// Cropper.js v2 element configuration components nested inside <see cref="CropperComponent"/>.
    /// </summary>
    public abstract class CropperDeclarativeElementBase : ComponentBase, IDisposable
    {
        /// <summary>
        /// Provides access to the parent cropper component.
        /// </summary>
        [CascadingParameter]
        public CropperComponent? CropperComponent { get; set; }

        /// <summary>
        /// Hide the element.
        /// </summary>
        [Parameter]
        public bool? Hidden { get; set; }

        /// <summary>
        /// Set the element theme color.
        /// </summary>
        [Parameter]
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Set the shadow root mode for the element (for example <c>"open"</c> or <c>"closed"</c>).
        /// </summary>
        [Parameter]
        public string? ShadowRootMode { get; set; }

        /// <summary>
        /// Enable the default slot for the element.
        /// </summary>
        [Parameter]
        public bool? Slottable { get; set; }

        /// <inheritdoc />
        protected override bool ShouldRender() => false;

        /// <summary>
        /// Copies the shared base element parameters onto the specified element options instance.
        /// </summary>
        /// <param name="target">The element options instance to populate.</param>
        protected void ApplyBaseOptions(CropperElementOptionsBase target)
        {
            target.Hidden = Hidden;
            target.ThemeColor = ThemeColor;
            target.ShadowRootMode = ShadowRootMode;
            target.Slottable = Slottable;
        }

        /// <summary>
        /// Releases declarative element registration from its parent component when disposed.
        /// </summary>
        protected virtual void OnDispose()
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
            OnDispose();
            GC.SuppressFinalize(this);
        }
    }
}


using System;
using System.Threading;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Provides shared cancellation, error tracking, and leak-free disposal lifecycle management
    /// for asynchronous JavaScript-to-.NET receivers such as <see cref="ImageReceiver"/> and <see cref="CroppedCanvasReceiver"/>.
    /// </summary>
    public abstract class CropperReceiverBase : IDisposable
    {
        private readonly object _lifecycleLock = new();
        private CancellationTokenRegistration CancellationRegistration;
        private Action? OnCompleted;
        private int CanceledState;
        private int DisposedState;

        /// <summary>
        /// Initializes a new instance of the <see cref="CropperReceiverBase"/> class.
        /// </summary>
        /// <param name="onCompleted">An optional cleanup callback executed once upon completion, error, or cancellation.</param>
        protected CropperReceiverBase(Action? onCompleted)
        {
            OnCompleted = onCompleted;
        }

        /// <summary>
        /// Registers the cancellation callback after subclass fields are initialized so a pre-canceled token
        /// never invokes <see cref="OnCanceled"/> before subclass construction completes.
        /// </summary>
        /// <param name="cancellationToken">Optional cancellation token linked to the receiver lifecycle.</param>
        protected void RegisterCancellationToken(CancellationToken cancellationToken)
        {
            if (cancellationToken.CanBeCanceled)
            {
                CancellationRegistration = cancellationToken.Register(
                    static state => ((CropperReceiverBase)state!).Cancel(),
                    this);
            }
        }

        /// <summary>
        /// Gets the exception that occurred during background processing in JavaScript, if any.
        /// </summary>
        public ImageProcessingException? ImageProcessingException { get; protected set; }

        /// <summary>
        /// Gets a value indicating whether the receiver has been canceled or disposed.
        /// </summary>
        public bool IsCanceled => Volatile.Read(ref CanceledState) != CropperInteropDefaults.StateInactive;

        /// <summary>
        /// Cancels the pending receiver operation and releases internal interop resources.
        /// </summary>
        public void Cancel()
        {
            lock (_lifecycleLock)
            {
                if (CanceledState == CropperInteropDefaults.StateInactive)
                {
                    Volatile.Write(ref CanceledState, CropperInteropDefaults.StateActive);
                    OnCanceled();
                }
            }

            ReleaseInteropResources();
        }

        /// <summary>
        /// Cancels any active operation and releases all managed interop and cancellation resources.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref DisposedState, CropperInteropDefaults.StateActive) == CropperInteropDefaults.StateInactive)
            {
                Cancel();
                DisposeManagedResources();
                GC.SuppressFinalize(this);
            }
        }

        /// <summary>
        /// Invoked once when the receiver transitions into the canceled state.
        /// </summary>
        protected abstract void OnCanceled();

        /// <summary>
        /// Releases subclass-specific managed resources during disposal.
        /// </summary>
        protected virtual void DisposeManagedResources()
        {
        }

        /// <summary>
        /// Releases cancellation registrations and invokes the one-time completion callback.
        /// </summary>
        internal void ReleaseInteropResources()
        {
            CancellationRegistration.Dispose();
            Interlocked.Exchange(ref OnCompleted, null)?.Invoke();
        }

        /// <summary>
        /// Registers a one-time cleanup action to run on completion, or invokes it immediately if already canceled.
        /// </summary>
        internal void SetOnCompleted(Action onCompleted)
        {
            // Full fence (store-load ordering): a release-only Volatile.Write may be reordered after the IsCanceled
            // read below, letting a concurrent Cancel() miss this callback and leak the interop references.
            Interlocked.Exchange(ref OnCompleted, onCompleted);

            if (IsCanceled)
            {
                ReleaseInteropResources();
            }
        }
    }
}


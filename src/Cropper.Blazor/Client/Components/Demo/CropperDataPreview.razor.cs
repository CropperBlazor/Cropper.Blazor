using Cropper.Blazor.Events.CropEvent;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class CropperDataPreview
    {
        private decimal? X;
        private decimal? Y;
        private decimal? Height;
        private decimal? Width;
        private decimal? Rotate;
        private decimal? ScaleX;
        private decimal? ScaleY;

        public void OnCropEvent(CropEvent cropEvent)
        {
            if (NearlyEqual(X, cropEvent.X)
                && NearlyEqual(Y, cropEvent.Y)
                && NearlyEqual(Width, cropEvent.Width)
                && NearlyEqual(Height, cropEvent.Height)
                && NearlyEqual(Rotate, cropEvent.Rotate)
                && NearlyEqual(ScaleX, cropEvent.ScaleX)
                && NearlyEqual(ScaleY, cropEvent.ScaleY))
            {
                return;
            }

            X = cropEvent.X;
            Y = cropEvent.Y;
            Width = cropEvent.Width;
            Height = cropEvent.Height;
            Rotate = cropEvent.Rotate;
            ScaleX = cropEvent.ScaleX;
            ScaleY = cropEvent.ScaleY;

            StateHasChanged();
        }

        private static bool NearlyEqual(decimal? left, decimal? right)
        {
            if (left is null && right is null)
            {
                return true;
            }

            if (left is null || right is null)
            {
                return false;
            }

            return Math.Abs(left.Value - right.Value) < 0.0001m;
        }
    }
}

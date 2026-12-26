namespace Cropper.Blazor.Client.Services
{
    public static class SelectionConstraintSolver
    {
        public const decimal DefaultDimensionTolerance = 1.5m;
        public const decimal FineDimensionTolerance = 0.5m;
        private const decimal MinimumDimension = 1m;
        private const decimal MinimumPositiveRatio = 0.0001m;

        public static (decimal? Min, decimal? Max) NormalizeRange(decimal? min, decimal? max)
        {
            decimal? normalizedMin = min is > 0m ? min : null;
            decimal? normalizedMax = max is > 0m ? max : null;

            if (normalizedMin.HasValue && normalizedMax.HasValue && normalizedMin.Value > normalizedMax.Value)
            {
                (normalizedMin, normalizedMax) = (normalizedMax, normalizedMin);
            }

            return (normalizedMin, normalizedMax);
        }

        public static (decimal Width, decimal Height) ResolveDimensions(
            decimal width,
            decimal height,
            decimal? minWidth,
            decimal? maxWidth,
            decimal? minHeight,
            decimal? maxHeight,
            decimal? fixedAspectRatio,
            decimal? minAspectRatio,
            decimal? maxAspectRatio,
            decimal? availableWidth,
            decimal? availableHeight)
        {
            if (width <= 0m && height <= 0m)
            {
                return (0m, 0m);
            }

            decimal nextWidth = width > 0m ? width : MinimumDimension;
            decimal nextHeight = height > 0m ? height : MinimumDimension;

            (decimal? normMinW, decimal? normMaxW) = NormalizeRange(minWidth, maxWidth);
            (decimal? normMinH, decimal? normMaxH) = NormalizeRange(minHeight, maxHeight);
            (decimal? normMinR, decimal? normMaxR) = NormalizeRange(minAspectRatio, maxAspectRatio);

            decimal? availW = availableWidth is > 0m ? Math.Max(MinimumDimension, availableWidth.Value) : null;
            decimal? availH = availableHeight is > 0m ? Math.Max(MinimumDimension, availableHeight.Value) : null;

            decimal? effMaxW = MinNullable(normMaxW, availW);
            if (effMaxW.HasValue)
            {
                effMaxW = Math.Max(MinimumDimension, effMaxW.Value);
            }

            decimal effMinW = normMinW ?? MinimumDimension;
            if (effMaxW.HasValue && effMinW > effMaxW.Value)
            {
                effMinW = effMaxW.Value;
            }

            decimal? effMaxH = MinNullable(normMaxH, availH);
            if (effMaxH.HasValue)
            {
                effMaxH = Math.Max(MinimumDimension, effMaxH.Value);
            }

            decimal effMinH = normMinH ?? MinimumDimension;
            if (effMaxH.HasValue && effMinH > effMaxH.Value)
            {
                effMinH = effMaxH.Value;
            }

            if (fixedAspectRatio is > 0m)
            {
                decimal ratio = fixedAspectRatio.Value;
                decimal wLo = Math.Max(effMinW, SafeMultiply(effMinH, ratio));
                decimal? wHi = MinNullable(
                    effMaxW,
                    effMaxH.HasValue ? SafeMultiply(effMaxH.Value, ratio) : null);

                if (!wHi.HasValue || wLo <= wHi.Value)
                {
                    decimal resolvedWidth = ClampNullable(nextWidth, wLo, wHi);
                    decimal resolvedHeight = SafeDivide(resolvedWidth, ratio);
                    return (resolvedWidth, resolvedHeight);
                }

                // Conflicting size limits vs fixed aspect ratio: preserve fixed aspect ratio
                // clamped cleanly inside upper bounds capped to available bounds without oscillating.
                decimal fallbackWidth = wHi.Value > 0m ? wHi.Value : MinimumDimension;
                decimal fallbackHeight = SafeDivide(fallbackWidth, ratio);
                return (fallbackWidth, fallbackHeight);
            }

            nextWidth = ClampNullable(nextWidth, effMinW, effMaxW);
            nextHeight = ClampNullable(nextHeight, effMinH, effMaxH);

            if (normMinR is null && normMaxR is null)
            {
                return (nextWidth, nextHeight);
            }

            decimal currentRatio = nextHeight > 0m ? nextWidth / nextHeight : MinimumPositiveRatio;
            decimal targetRatio = ClampNullable(currentRatio, normMinR ?? MinimumPositiveRatio, normMaxR);

            if (targetRatio == currentRatio)
            {
                return (nextWidth, nextHeight);
            }

            decimal boxMinRatio = effMaxH.HasValue ? effMinW / effMaxH.Value : MinimumPositiveRatio;
            decimal? boxMaxRatio = effMaxW.HasValue ? effMaxW.Value / effMinH : null;
            decimal feasibleRatio = ClampNullable(targetRatio, boxMinRatio, boxMaxRatio);
            if (feasibleRatio <= 0m)
            {
                feasibleRatio = MinimumPositiveRatio;
            }

            decimal freeWLo = Math.Max(effMinW, SafeMultiply(effMinH, feasibleRatio));
            decimal? freeWHi = MinNullable(
                effMaxW,
                effMaxH.HasValue ? SafeMultiply(effMaxH.Value, feasibleRatio) : null);

            if (freeWHi.HasValue && freeWLo > freeWHi.Value)
            {
                freeWLo = freeWHi.Value;
            }

            decimal candidateWidth = SafeMultiply(nextHeight, feasibleRatio);
            decimal adjustedWidth = ClampNullable(candidateWidth, freeWLo, freeWHi);
            decimal adjustedHeight = SafeDivide(adjustedWidth, feasibleRatio);

            return (adjustedWidth, adjustedHeight);
        }

        private static decimal? MinNullable(decimal? first, decimal? second) => (first, second) switch
        {
            (decimal a, decimal b) => Math.Min(a, b),
            (decimal a, null) => a,
            (null, decimal b) => b,
            _ => null
        };

        private static decimal ClampNullable(decimal value, decimal min, decimal? max)
        {
            if (max.HasValue && value > max.Value)
            {
                value = max.Value;
            }

            return value < min ? min : value;
        }

        private static decimal SafeMultiply(decimal a, decimal b)
        {
            if (a <= 0m || b <= 0m)
            {
                return 0m;
            }

            return b > 1m && a > decimal.MaxValue / b ? decimal.MaxValue : a * b;
        }

        private static decimal SafeDivide(decimal a, decimal b)
        {
            if (a <= 0m || b <= 0m)
            {
                return MinimumDimension;
            }

            if (b < 1m && a > decimal.MaxValue * b)
            {
                return decimal.MaxValue;
            }

            return a / b;
        }
    }
}


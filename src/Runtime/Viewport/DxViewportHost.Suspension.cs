using System.Diagnostics;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        public bool IsRenderingSuspended { get; private set; }

        public void SuspendRendering()
        {
            if (IsRenderingSuspended)
                return;

            if (IsPlaying || IsStarting)
            {
                throw new InvalidOperationException(
                    "Cannot suspend an active play session.");
            }

            EndGroundCoverPaint();
            EndTerrainPaint();

            CancelObjectDrag();
            CancelActorDrag();
            CancelTreeDrag();
            CancelObjectPlacement();

            _pressedKeys.Clear();

            if (_rotating)
            {
                _rotating = false;
                ReleaseCapture();
            }

            IsRenderingSuspended = true;

            _timer.Stop();
            IsVisible = false;
        }

        public void ResumeRendering()
        {
            if (!IsRenderingSuspended)
                return;

            IsRenderingSuspended = false;
            IsVisible = true;

            _pressedKeys.Clear();

            _lastFrameTime = Stopwatch.GetTimestamp();

            if (IsRendererReady)
            {
                _timer.Start();
            }
        }
    }
}

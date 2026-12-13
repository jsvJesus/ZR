using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private static void BindIconPreviewInput(
        Border surface,
        Func<Grid?> getGrid,
        Func<bool> isRotated,
        Action<double, double> rotate,
        Action<double, double> move,
        Action<double> zoom)
    {
        IPointer? captured = null;

        Point previous = default;

        bool rotating = false;
        bool moving = false;

        bool IsInsideGrid(PointerEventArgs args)
        {
            Grid? grid = getGrid();

            if (grid == null)
            {
                return false;
            }

            Point point = args.GetPosition(grid);

            return point.X >= 0 &&
                   point.Y >= 0 &&
                   point.X <= grid.Bounds.Width &&
                   point.Y <= grid.Bounds.Height;
        }

        void Release()
        {
            IPointer? pointer = captured;

            captured = null;

            rotating = false;
            moving = false;

            pointer?.Capture(null);
        }

        surface.PointerPressed += (_, args) =>
        {
            if (captured != null ||
                isRotated() ||
                !IsInsideGrid(args))
            {
                return;
            }

            PointerPoint point = args.GetCurrentPoint(surface);

            rotating = point.Properties.IsLeftButtonPressed;
            moving = point.Properties.IsRightButtonPressed;

            if (!rotating && !moving)
            {
                return;
            }

            captured = args.Pointer;
            previous = point.Position;

            captured.Capture(surface);

            args.Handled = true;
        };

        surface.PointerMoved += (_, args) =>
        {
            if (captured != args.Pointer)
            {
                return;
            }

            Grid? grid = getGrid();

            if (grid == null || isRotated())
            {
                Release();
                return;
            }

            PointerPoint point = args.GetCurrentPoint(surface);

            if ((rotating &&
                 !point.Properties.IsLeftButtonPressed) ||
                (moving &&
                 !point.Properties.IsRightButtonPressed))
            {
                Release();
                return;
            }

            Vector delta = point.Position - previous;

            previous = point.Position;

            if (rotating)
            {
                rotate(
                    delta.Y * 0.65,
                    delta.X * 0.65);
            }
            else if (moving)
            {
                move(
                    delta.X / Math.Max(1, grid.Bounds.Width),
                    -delta.Y / Math.Max(1, grid.Bounds.Height));
            }

            args.Handled = true;
        };

        surface.PointerReleased += (_, args) =>
        {
            if (captured != args.Pointer)
            {
                return;
            }

            Release();

            args.Handled = true;
        };

        surface.PointerCaptureLost += (_, _) =>
        {
            captured = null;

            rotating = false;
            moving = false;
        };

        surface.PointerWheelChanged += (_, args) =>
        {
            if (isRotated() || !IsInsideGrid(args))
            {
                return;
            }

            zoom(args.Delta.Y);

            args.Handled = true;
        };

        surface.DetachedFromVisualTree += (_, _) =>
        {
            Release();
        };
    }

    private static decimal WrapIconAngle(decimal value)
    {
        value %= 360m;

        if (value > 180m)
        {
            value -= 360m;
        }
        else if (value < -180m)
        {
            value += 360m;
        }

        return value;
    }
}

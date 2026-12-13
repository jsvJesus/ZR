namespace ZoneReborn.World.Items;

public static class CatalogV2GridRules
{
    public const int MaximumDimension = 16;

    public static void Validate(CatalogV2Grid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);

        if (grid.Width is < 1 or > MaximumDimension ||
            grid.Height is < 1 or > MaximumDimension)
        {
            throw new InvalidDataException(
                $"Grid dimensions must be between 1 and " +
                $"{MaximumDimension}.");
        }
    }

    public static int GetArea(CatalogV2Grid grid)
    {
        Validate(grid);

        return grid.Width * grid.Height;
    }

    public static CatalogV2Grid Rotate(CatalogV2Grid grid)
    {
        Validate(grid);

        if (!grid.CanRotate)
        {
            throw new InvalidOperationException(
                "Item rotation is not allowed.");
        }

        return grid with
        {
            Width = grid.Height,
            Height = grid.Width
        };
    }
}

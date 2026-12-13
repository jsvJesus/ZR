namespace Runtime.UI.Items;

public sealed record ItemIconFrame(
    int Width,
    int Height,
    byte[] Pixels,
    string ModelPath,
    IReadOnlyList<string> Warnings)
{
    public int Stride => checked(Width * 4);
}

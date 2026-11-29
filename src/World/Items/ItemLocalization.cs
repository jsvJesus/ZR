using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene;

namespace ZoneReborn.World.Items
{
    internal sealed class ItemLocalization
    {
        private readonly Dictionary<string, string> _names =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, string> _descriptions =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, string> _effects =
            new(StringComparer.Ordinal);

        public static ItemLocalization Read(
            AssetPaths assets,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            var localization = new ItemLocalization();

            foreach (string language in new[]
            {
                "English",
                "Russian"
            })
            {
                string directory = Path.Combine(
                    assets.Root,
                    "local",
                    language);

                ReadFile(
                    Path.Combine(directory, "ItemsNames.xml"),
                    localization._names,
                    warnings,
                    cancellationToken);

                ReadFile(
                    Path.Combine(directory, "ItemsDescription.xml"),
                    localization._descriptions,
                    warnings,
                    cancellationToken);

                ReadFile(
                    Path.Combine(directory, "EffectDataName.xml"),
                    localization._effects,
                    warnings,
                    cancellationToken);
            }

            return localization;
        }

        private static void ReadFile(
            string path,
            Dictionary<string, string> destination,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            try
            {
                BigWorldSection root = BigWorldSection.Read(
                    path,
                    cancellationToken);

                foreach (BigWorldSection child in root.Children)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string value = child.Text.Trim();

                    if (value.Length > 0)
                    {
                        destination[child.Name] = value;
                    }
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is InvalidDataException ||
                exception is UnauthorizedAccessException ||
                exception is System.Xml.XmlException)
            {
                warnings.Add(
                    $"Localization: {path}: {exception.Message}");
            }
        }

        public string GetName(int typeId)
        {
            return _names.TryGetValue(
                $"ITEM_NAME_TYPE{typeId}",
                out string? value)
                ? value
                : "";
        }

        public string GetDescription(int typeId)
        {
            return _descriptions.TryGetValue(
                $"ITEM_DESCRIPTION_TYPE{typeId}",
                out string? value)
                ? value
                : "";
        }

        public string GetEffectName(int effectId)
        {
            return _effects.TryGetValue(
                $"EFFNAME_{effectId}",
                out string? value)
                ? value
                : $"Эффект #{effectId}";
        }
    }
}

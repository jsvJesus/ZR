using Avalonia.Controls;
using Avalonia.Layout;
using ZoneReborn.World.Actors;

namespace Editor.Actors;

public sealed partial class ActorsPanel
{
    private sealed record LootSubcategory(int? Id, string Name)
    {
        public override string ToString() => Name;
    }

    private int? _lootSubcategoryId;

    private void BuildActorResourceSelector(LevelActor actor)
    {
        if (_resourceCatalog == null) return;
        var choices = _resourceCatalog.Find(actor.Kind);
        if (choices.Count > 0)
        {
            var selector = new ComboBox
            {
                ItemsSource = choices,
                SelectedItem = choices.FirstOrDefault(value => value.ModelPath == actor.InteractionModel),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            selector.SelectionChanged += (_, _) =>
            {
                if (selector.SelectedItem is not ActorResourceDefinition value) return;
                actor.InteractionModel = value.ModelPath;
                Changed();
                BuildProperties();
            };
            AddField(_properties, "Модель из каталога SO", selector);
        }
        var blocked = _resourceCatalog.Items.Where(value => value.Kind == actor.Kind && !value.IsReady).ToArray();
        if (blocked.Length > 0)
        {
            var status = new TextBlock
            {
                Text = $"Недоступных связей моделей: {blocked.Length}",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            };
            ToolTip.SetTip(status, string.Join("\n", blocked.Select(value =>
                $"{value.Name}: {string.Join("; ", value.Issues)}")));
            _properties.Children.Add(status);
        }
    }

    private void BuildLootSubcategoryFilter(string? itemClass)
    {
        if (_catalog == null) return;
        var values = new[] { new LootSubcategory(null, "Все подкатегории") }
            .Concat(_catalog.Database.CatalogV2Categories
                .Where(category => category.VisibleInEditor && (itemClass == null ||
                    category.AllowedClasses.Any(value =>
                        value.ToString().Equals(itemClass, StringComparison.OrdinalIgnoreCase))))
                .Select(category => new LootSubcategory(category.Id,
                    $"[{category.Id}] {category.NameRu}")))
            .ToArray();
        LootSubcategory selected = values.FirstOrDefault(value => value.Id == _lootSubcategoryId) ?? values[0];
        _lootSubcategoryId = selected.Id;
        AddChoice(_properties, "Подкатегория", values, selected, value =>
        {
            _lootSubcategoryId = value.Id;
            BuildProperties();
        });
    }
}

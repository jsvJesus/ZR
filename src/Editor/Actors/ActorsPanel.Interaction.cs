using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Actors;

namespace Editor.Actors
{
    public sealed partial class ActorsPanel
    {
        private void BuildInteractionProperties(
            LevelActor actor)
        {
            _properties.Children.Add(new Separator());

            _properties.Children.Add(new TextBlock
            {
                Text = "Interaction",

                FontSize = 16,

                FontWeight = FontWeight.SemiBold
            });

            AddNumber(
                _properties,
                "Время взаимодействия, сек.",
                (decimal)actor.SearchSeconds,
                0m,
                300m,
                0.5m,
                value =>
                {
                    actor.SearchSeconds = (float)value;

                    Changed();
                });

            AddText(
                _properties,
                "Модель",
                actor.InteractionModel,
                value =>
                {
                    actor.InteractionModel = value.Trim();

                    Changed();
                });

            BuildActorResourceSelector(actor);

            _properties.Children.Add(new Separator());

            _properties.Children.Add(new TextBlock
            {
                Text = "Loot Table",

                FontSize = 16,

                FontWeight = FontWeight.SemiBold
            });

            if (_catalog == null)
            {
                return;
            }

            AddChoice(
                _properties,
                "Категория",
                ActorItemCatalog.Categories,
                actor.LootCategory,
                category =>
                {
                    actor.LootCategory = category;

                    Changed();

                    BuildProperties();
                });

            BuildLootSubcategoryFilter(actor.LootCategory);

            var items = _catalog
                .FindCategory(actor.LootCategory)
                .Where(item => _lootSubcategoryId == null || item.CategoryId == _lootSubcategoryId)
                .Where(item =>
                    item.Definition?.IsSpawnable == true)
                .ToArray();

            var selector = new ComboBox
            {
                ItemsSource = items,

                HorizontalAlignment =
                    HorizontalAlignment.Stretch
            };

            AddField(
                _properties,
                "Предмет",
                selector);

            _properties.Children.Add(
                CreateButton(
                    "Добавить предмет",
                    () =>
                    {
                        if (selector.SelectedItem
                            is not ActorItemDefinition item)
                        {
                            return;
                        }

                        actor.Loot.Add(
                            new LootSpawnEntry
                            {
                                TypeId = item.TypeId,
                                Category = item.Category,
                                Chance = 100,
                                MinCount = 1,
                                MaxCount = 1
                            });

                        Changed();

                        BuildProperties();
                    }));

            foreach (LootSpawnEntry entry
                     in actor.Loot.ToArray())
            {
                var section = new StackPanel
                {
                    Spacing = 4
                };

                section.Children.Add(new Separator());

                ActorItemDefinition? definition =
                    _catalog.Items.FirstOrDefault(
                        item => item.TypeId == entry.TypeId);

                section.Children.Add(new TextBlock
                {
                    Text = definition?.ToString() ??
                           entry.TypeId.ToString(),

                    FontWeight = FontWeight.SemiBold,

                    TextWrapping = TextWrapping.Wrap
                });

                BuildLootEntrySettings(
                    section,
                    entry);

                section.Children.Add(
                    CreateButton(
                        "Удалить предмет",
                        () =>
                        {
                            actor.Loot.Remove(entry);

                            Changed();

                            BuildProperties();
                        }));

                _properties.Children.Add(section);
            }
        }
    }
}

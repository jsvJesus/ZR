using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Actors;

namespace Editor.Actors
{
    public sealed partial class ActorsPanel
    {
        private const string AllLootCategories = "Все категории";
        private Guid? _allLootCategoriesActorId;
        private LootSpawnEntry? _selectedContainerEntry;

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

            // "Все категории" is a filter, not a category accepted by ActorStorage.
            bool container = actor.Kind == ActorKind.LootContainer;
            bool showAll = container && _allLootCategoriesActorId == actor.Id;
            IEnumerable<string> categories = ActorItemCatalog.Categories;
            if (container)
                categories = categories.Prepend(AllLootCategories);

            AddChoice(
                _properties,
                "Категория",
                categories,
                showAll ? AllLootCategories : actor.LootCategory,
                category =>
                {
                    _lootSubcategoryId = null;
                    _allLootCategoriesActorId = category == AllLootCategories ? actor.Id : null;
                    if (category != AllLootCategories && category != actor.LootCategory)
                    {
                        actor.LootCategory = category;
                        Changed();
                    }

                    BuildProperties();
                });

            BuildLootSubcategoryFilter(showAll ? null : actor.LootCategory);

            var items = _catalog.Items
                .Where(item => showAll || item.Category == actor.LootCategory)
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

            void AddItems(IEnumerable<ActorItemDefinition> selected)
            {
                int first = actor.Loot.Count;
                actor.Loot.AddRange(selected.Select(item => new LootSpawnEntry
                {
                    TypeId = item.TypeId,
                    Category = item.Category
                }));
                if (first == actor.Loot.Count) return;
                if (container) _selectedContainerEntry = actor.Loot[first];
                Changed();
                BuildProperties();
            }

            var addOne = CreateButton("Добавить предмет", () =>
            {
                if (selector.SelectedItem is ActorItemDefinition item)
                    AddItems([item]);
            });
            addOne.IsEnabled = false;
            selector.SelectionChanged += (_, _) =>
                addOne.IsEnabled = selector.SelectedItem is ActorItemDefinition;
            _properties.Children.Add(addOne);

            if (container)
            {
                var existing = actor.Loot.Select(entry => entry.TypeId).ToHashSet();
                var missing = items.Where(item => !existing.Contains(item.TypeId)).ToArray();
                var addAll = CreateButton($"Добавить все предметы ({missing.Length})",
                    () => AddItems(missing));
                addAll.IsEnabled = missing.Length > 0;
                ToolTip.SetTip(addAll, "Добавить недостающие предметы выбранной категории и подкатегории");
                _properties.Children.Add(addAll);
            }

            BuildInteractionLootEntries(actor, _catalog);
        }

        private void BuildInteractionLootEntries(LevelActor actor, ActorItemCatalog catalog)
        {
            string Label(LootSpawnEntry entry) =>
                catalog.Database.TryGet(entry.TypeId, out var item) && item != null
                    ? $"[{entry.TypeId}] {item.Name}"
                    : entry.TypeId.ToString();

            void ShowEntry(StackPanel panel, LootSpawnEntry entry)
            {
                panel.Children.Add(new Separator());
                panel.Children.Add(new TextBlock
                {
                    Text = Label(entry),
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                });
                BuildLootEntrySettings(panel, entry);
                panel.Children.Add(CreateButton("Удалить предмет", () =>
                {
                    int index = actor.Loot.IndexOf(entry);
                    if (index < 0) return;
                    actor.Loot.RemoveAt(index);
                    if (actor.Kind == ActorKind.LootContainer)
                        _selectedContainerEntry = actor.Loot.ElementAtOrDefault(index) ?? actor.Loot.LastOrDefault();
                    Changed();
                    BuildProperties();
                }));
            }

            // Avoid constructing several controls per catalog item after a bulk add.
            if (actor.Kind == ActorKind.LootContainer && actor.Loot.Count > 5)
            {
                var list = new ListBox
                {
                    ItemsSource = actor.Loot.Select(Label).ToArray(),
                    MaxHeight = 180,
                    SelectedIndex = Math.Max(0, actor.Loot.FindIndex(entry => entry == _selectedContainerEntry))
                };
                var details = new StackPanel { Spacing = 4 };
                void SelectEntry()
                {
                    details.Children.Clear();
                    if (list.SelectedIndex < 0 || list.SelectedIndex >= actor.Loot.Count) return;
                    var entry = actor.Loot[list.SelectedIndex];
                    _selectedContainerEntry = entry;
                    ShowEntry(details, entry);
                }
                list.SelectionChanged += (_, _) => SelectEntry();
                AddField(_properties, $"Содержимое контейнера ({actor.Loot.Count})", list);
                _properties.Children.Add(details);
                SelectEntry();
                return;
            }

            foreach (var entry in actor.Loot)
            {
                var section = new StackPanel { Spacing = 4 };
                ShowEntry(section, entry);
                _properties.Children.Add(section);
            }
        }
    }
}

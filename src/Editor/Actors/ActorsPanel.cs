using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Runtime.Viewport;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Levels.Models;

namespace Editor.Actors
{
    public sealed partial class ActorsPanel : UserControl
    {
        private readonly StackPanel _browser = new()
        {
            Spacing = 8
        };

        private readonly StackPanel _properties = new()
        {
            Spacing = 8
        };

        private readonly ListBox _actorList = new()
        {
            MaxHeight = 420
        };

        private readonly ComboBox _actorKind = new()
        {
            ItemsSource = Enum.GetValues<ActorKind>(),
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        private readonly TextBlock _catalogStatus = new()
        {
            TextWrapping = TextWrapping.Wrap
        };

        private DxViewportHost? _viewport;
        private AssetPaths? _assets;
        private LoadedLevel? _level;
        private ActorItemCatalog? _catalog;
        private ActorResourceCatalog? _resourceCatalog;

        private bool _refreshing;
        private Task? _catalogLoad;

        public Control BrowserContent => _browser;

        private ActorDocument? Document => _level?.Actors;

        public bool HasPendingChanges =>
            Document?.HasPendingChanges == true;

        private LevelActor? SelectedActor =>
            (_actorList.SelectedItem as ListBoxItem)?.Tag as LevelActor;

        public ActorsPanel()
        {
            Content = _properties;

            _browser.Children.Add(new TextBlock
            {
                Text = "Тип нового актора"
            });

            _browser.Children.Add(_actorKind);

            _browser.Children.Add(new TextBlock
            {
                Text = "Ctrl + ЛКМ — добавить\nЛКМ — выбрать",
                TextWrapping = TextWrapping.Wrap
            });

            _browser.Children.Add(_actorList);

            _browser.Children.Add(CreateButton(
                "Обновить каталог предметов",
                async () => await LoadCatalogAsync(true)));

            _browser.Children.Add(_catalogStatus);

            _actorKind.SelectionChanged += (_, _) =>
            {
                if (_viewport != null &&
                    _actorKind.SelectedItem is ActorKind kind)
                {
                    _viewport.ActorPlacementKind = kind;
                }
            };

            _actorList.SelectionChanged += (_, _) =>
            {
                if (!_refreshing)
                {
                    UpdateSelection();
                }
            };
        }

        public void Attach(
            DxViewportHost viewport,
            AssetPaths assets)
        {
            _viewport = viewport;
            _assets = assets;

            viewport.ActorPicked += RefreshList;
            viewport.ActorChanged += id => RefreshList(id);
            viewport.ActorDeleteRequested += DeleteSelected;

            RefreshMode();
        }

        public void Bind(LoadedLevel level)
        {
            _level = level;

            RefreshList(null);
            RefreshMode();
        }

        public void SetActive(bool active)
        {
            IsVisible = active;
            RefreshMode();
        }

        public void RefreshMode()
        {
            if (_viewport == null)
            {
                return;
            }

            _viewport.ActorEditingEnabled =
                IsVisible &&
                IsEnabled &&
                _level != null &&
                !_viewport.IsPlaying &&
                !_viewport.IsStarting;

            if (_actorKind.SelectedItem is ActorKind kind)
            {
                _viewport.ActorPlacementKind = kind;
            }
        }

        public async Task LoadCatalogAsync(bool reload = false)
        {
            // A requested refresh must not be dropped while an earlier load completes.
            if (_catalogLoad is { IsCompleted: false } pending)
            {
                await pending;
                if (!reload) return;
            }
            if (_assets == null ||
                (!reload && _catalog != null))
            {
                return;
            }

            var loading = ReadCatalogAsync();
            _catalogLoad = loading;
            await loading;
        }

        private async Task ReadCatalogAsync()
        {
            _catalogStatus.Text = "Загрузка каталога...";

            try
            {
                AssetPaths assets = _assets!;

                var catalogs = await Task.Run(() =>
                    (Items: ActorItemCatalog.Read(assets), Resources: ActorResourceCatalog.Read(assets)));
                _catalog = catalogs.Items;
                _resourceCatalog = catalogs.Resources;

                if (_viewport != null)
                {
                    _viewport.LootItemCatalog = _catalog;
                }

                _catalogStatus.Text =
                    $"Предметов: {_catalog.Items.Count}";

                if (_catalog.Warnings.Count > 0)
                {
                    _catalogStatus.Text +=
                        $"\nОшибок каталога: {_catalog.Warnings.Count}";
                }

                ToolTip.SetTip(
                    _catalogStatus,
                    string.Join("\n", _catalog.Warnings));

                BuildProperties();
            }
            catch (Exception exception)
            {
                _catalog = null;
                _resourceCatalog = null;
                if (_viewport != null) _viewport.LootItemCatalog = null;
                _catalogStatus.Text = exception.Message;
                ToolTip.SetTip(_catalogStatus, exception.Message);
            }
        }

        public async Task SavePendingAsync()
        {
            if (_level == null || !HasPendingChanges)
            {
                return;
            }

            await ActorStorage.SaveAsync(
                _level.Directory,
                _level.Actors);
        }

        private void RefreshList(Guid? selectedId)
        {
            _refreshing = true;

            try
            {
                var rows = Document?.Actors
                    .Select(actor => new ListBoxItem
                    {
                        Content = FormatActor(actor),
                        Tag = actor
                    })
                    .ToArray() ?? [];

                _actorList.ItemsSource = rows;

                _actorList.SelectedItem = rows.FirstOrDefault(
                    row => row.Tag is LevelActor actor &&
                           actor.Id == selectedId);
            }
            finally
            {
                _refreshing = false;
            }

            UpdateSelection();
        }

        private void UpdateSelection()
        {
            _viewport?.SelectActor(SelectedActor?.Id);
            BuildProperties();
        }

        private static string FormatActor(LevelActor actor)
        {
            string prefix = actor.Enabled ? "" : "[OFF] ";

            if (actor.Kind == ActorKind.LootSpawn)
            {
                return $"{prefix}{actor.Name} [{actor.LootCategory}]";
            }

            return $"{prefix}{actor.Name} · {actor.Kind}";
        }

        private void Changed()
        {
            Document?.Touch();

            if (_actorList.SelectedItem is ListBoxItem row &&
                row.Tag is LevelActor actor)
            {
                row.Content = FormatActor(actor);
            }
        }

        public void DeleteSelected()
        {
            if (!IsVisible ||
                !IsEnabled ||
                _viewport?.IsActorDragging == true ||
                _viewport?.ActorEditingEnabled != true ||
                SelectedActor is not { } actor ||
                Document == null)
            {
                return;
            }

            if (actor.Kind == ActorKind.LootSpawn &&
                _viewport?.SelectedLootLocationId is Guid locationId)
            {
                LootSpawnLocation? location =
                    actor.LootLocations.FirstOrDefault(
                        item => item.Id == locationId);

                if (location != null)
                {
                    DeleteLootLocation(actor, location);

                    return;
                }
            }

            Document.Remove(actor.Id);
            RefreshList(null);
        }

        private void BuildProperties()
        {
            _properties.Children.Clear();

            LevelActor? actor = SelectedActor;

            if (actor == null)
            {
                _properties.Children.Add(new TextBlock
                {
                    Text = "Выберите или разместите актор.",
                    TextWrapping = TextWrapping.Wrap
                });

                return;
            }

            _properties.Children.Add(new TextBlock
            {
                Text = actor.Kind.ToString(),
                FontSize = 16,
                FontWeight = FontWeight.SemiBold
            });

            AddText(
                _properties,
                "Название",
                actor.Name,
                value =>
                {
                    actor.Name = value;
                    Changed();
                });

            var enabled = new CheckBox
            {
                Content = "Активен",
                IsChecked = actor.Enabled
            };

            enabled.IsCheckedChanged += (_, _) =>
            {
                actor.Enabled = enabled.IsChecked == true;
                Changed();
            };

            _properties.Children.Add(enabled);

            AddNumber(
                _properties, "Position X",
                (decimal)actor.X,
                -10000000, 10000000, 0.1m,
                value =>
                {
                    actor.X = (float)value;
                    Changed();
                });

            AddNumber(
                _properties, "Position Y",
                (decimal)actor.Y,
                -10000000, 10000000, 0.1m,
                value =>
                {
                    actor.Y = (float)value;
                    Changed();
                });

            AddNumber(
                _properties, "Position Z",
                (decimal)actor.Z,
                -10000000, 10000000, 0.1m,
                value =>
                {
                    actor.Z = (float)value;
                    Changed();
                });

            float degrees = actor.Yaw * 180f / MathF.PI;

            AddNumber(
                _properties, "Rotation Y",
                (decimal)Math.IEEERemainder(degrees, 360),
                -360, 360, 1,
                value =>
                {
                    actor.Yaw =
                        (float)value * MathF.PI / 180f;

                    Changed();
                });

            if (actor.Kind == ActorKind.NpcSpawn)
            {
                BuildNpcProperties(actor);
            }

            if (actor.Kind == ActorKind.MobSpawn)
            {
                BuildActorResourceSelector(actor);
                AddText(_properties, "Модель предпросмотра", actor.InteractionModel, value =>
                {
                    actor.InteractionModel = value.Trim();
                    Changed();
                });
                AddText(
                    _properties,
                    "Template ID",
                    actor.TemplateId,
                    value =>
                    {
                        actor.TemplateId = value;
                        Changed();
                    });
            }

            if (actor.Kind == ActorKind.MobSpawn)
            {
                AddNumber(
                    _properties, "Радиус спавна, м",
                    (decimal)actor.Radius,
                    0.1m, 100, 0.5m,
                    value =>
                    {
                        actor.Radius = (float)value;
                        Changed();
                    });

                AddNumber(
                    _properties, "Количество мобов",
                    actor.Count,
                    1, 1000, 1,
                    value =>
                    {
                        actor.Count = (int)value;
                        Changed();
                    });
            }

            if (actor.Kind != ActorKind.PlayerSpawn)
            {
                AddNumber(
                    _properties, "Respawn, секунд",
                    actor.RespawnSeconds,
                    0, 604800, 1,
                    value =>
                    {
                        actor.RespawnSeconds = (int)value;
                        Changed();
                    });
            }

            if (actor.Kind == ActorKind.LootSpawn)
            {
                BuildLootLocationProperties(actor);
                BuildLootProperties(actor);
            }

            if (actor.IsSearchable || actor.IsGatherable)
            {
                BuildInteractionProperties(actor);
            }

            _properties.Children.Add(new Separator());

            _properties.Children.Add(new TextBlock
            {
                Text = "Transform",
                FontWeight = FontWeight.SemiBold
            });

            var transformTools = new Grid
            {
                ColumnDefinitions =
                    new ColumnDefinitions("*,*")
            };

            Button moveButton = CreateButton(
                "Move [1]",
                () =>
                {
                    if (_viewport != null)
                    {
                        _viewport.ActorTransformMode =
                            ObjectGizmoMode.Move;
                    }
                });

            Button rotateButton = CreateButton(
                "Rotate [2]",
                () =>
                {
                    if (_viewport != null)
                    {
                        _viewport.ActorTransformMode =
                            ObjectGizmoMode.Rotate;
                    }
                });

            moveButton.Margin = new Thickness(0, 0, 4, 0);

            Grid.SetColumn(moveButton, 0);
            Grid.SetColumn(rotateButton, 1);

            transformTools.Children.Add(moveButton);
            transformTools.Children.Add(rotateButton);

            _properties.Children.Add(transformTools);

            _properties.Children.Add(new TextBlock
            {
                Text = "Shift — привязка к шагу\nEsc — отмена перемещения",
                TextWrapping = TextWrapping.Wrap
            });

            _properties.Children.Add(CreateButton(
                "Удалить актор",
                DeleteSelected));
        }

        private void BuildLootProperties(LevelActor actor)
        {
            _properties.Children.Add(new Separator());

            Guid? locationId =
                _viewport?.SelectedLootLocationId;

            int locationIndex = actor.LootLocations.FindIndex(
                location => location.Id == locationId);

            if (locationIndex < 0)
            {
                _properties.Children.Add(new TextBlock
                {
                    Text = "Выберите Location для назначения предмета.",
                    TextWrapping = TextWrapping.Wrap
                });

                return;
            }

            LootSpawnLocation location =
                actor.LootLocations[locationIndex];

            LootSpawnEntry? entry =
                location.Loot?.FirstOrDefault();

            _properties.Children.Add(new TextBlock
            {
                Text = $"Location {locationIndex + 1}",
                FontSize = 16,
                FontWeight = FontWeight.SemiBold
            });

            if (_catalog == null)
            {
                _properties.Children.Add(new TextBlock
                {
                    Text = "Каталог предметов не загружен."
                });

                return;
            }

            var empty = new ActorItemDefinition(
                0,
                0,
                actor.LootCategory,
                "Не выбран");

            BuildLootSubcategoryFilter(actor.LootCategory);

            var items = _catalog
                .FindCategory(actor.LootCategory)
                .Where(item => _lootSubcategoryId == null || item.CategoryId == _lootSubcategoryId)
                .ToList();

            ActorItemDefinition selected = empty;

            if (entry != null)
            {
                selected = _catalog.Items.FirstOrDefault(
                    item =>
                        item.TypeId == entry.TypeId &&
                        item.Category == entry.Category)
                    ?? new ActorItemDefinition(
                        entry.TypeId,
                        0,
                        entry.Category,
                        "Отсутствует в каталоге");

                if (!items.Contains(selected))
                {
                    items.Insert(0, selected);
                }
            }

            items.Insert(0, empty);

            AddChoice(
                _properties,
                "Предмет",
                items,
                selected,
                item =>
                {
                    location.Loot ??= [];

                    if (item.TypeId == 0)
                    {
                        location.Loot.Clear();

                        Changed();
                        BuildProperties();

                        return;
                    }

                    LootSpawnEntry value =
                        location.Loot.FirstOrDefault() ??
                        new LootSpawnEntry();

                    value.TypeId = item.TypeId;
                    value.Category = item.Category;

                    location.Loot.Clear();
                    location.Loot.Add(value);

                    Changed();
                    BuildProperties();
                });

            if (entry != null)
            {
                BuildLootEntrySettings(_properties, entry);
            }
        }

        private void BuildLootEntrySettings(
            StackPanel section,
            LootSpawnEntry entry)
        {
            AddNumber(
                section,
                "Шанс появления, %",
                entry.Chance,
                0, 100, 0.1m,
                value =>
                {
                    entry.Chance = value;

                    Changed();
                });

            AddChoice(
                section,
                "Редкость",
                Enum.GetValues<LootRarity>(),
                entry.Rarity,
                value =>
                {
                    entry.Rarity = value;

                    Changed();
                });

            var minimum = CreateNumber(
                entry.MinCount,
                1,
                10000,
                1);

            var maximum = CreateNumber(
                entry.MaxCount,
                1,
                10000,
                1);

            AddField(section, "Min Count", minimum);
            AddField(section, "Max Count", maximum);

            minimum.ValueChanged += (_, _) =>
            {
                if (minimum.Value is not decimal value)
                {
                    return;
                }

                entry.MinCount = (int)value;

                if (entry.MinCount > entry.MaxCount)
                {
                    maximum.Value = value;
                }

                Changed();
            };

            maximum.ValueChanged += (_, _) =>
            {
                if (maximum.Value is not decimal value)
                {
                    return;
                }

                entry.MaxCount = (int)value;

                if (entry.MaxCount < entry.MinCount)
                {
                    minimum.Value = value;
                }

                Changed();
            };
        }

        private static void AddField(
            StackPanel panel,
            string title,
            Control control)
        {
            panel.Children.Add(new TextBlock
            {
                Text = title
            });

            panel.Children.Add(control);
        }

        private static void AddText(
            StackPanel panel,
            string title,
            string value,
            Action<string> changed)
        {
            var control = new TextBox
            {
                Text = value
            };

            control.TextChanged += (_, _) =>
                changed(control.Text ?? "");

            AddField(panel, title, control);
        }

        private static NumericUpDown CreateNumber(
            decimal value,
            decimal minimum,
            decimal maximum,
            decimal increment)
        {
            return new NumericUpDown
            {
                Minimum = minimum,
                Maximum = maximum,
                Increment = increment,
                Value = Math.Clamp(value, minimum, maximum),
                FormatString = "0.###",
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
        }

        private static void AddNumber(
            StackPanel panel,
            string title,
            decimal value,
            decimal minimum,
            decimal maximum,
            decimal increment,
            Action<decimal> changed)
        {
            var control = CreateNumber(
                value,
                minimum,
                maximum,
                increment);

            control.ValueChanged += (_, _) =>
            {
                if (control.Value is decimal number)
                {
                    changed(number);
                }
            };

            AddField(panel, title, control);
        }

        private static void AddChoice<T>(
            StackPanel panel,
            string title,
            IEnumerable<T> values,
            T selected,
            Action<T> changed)
        {
            var control = new ComboBox
            {
                ItemsSource = values.ToArray(),
                SelectedItem = selected,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            control.SelectionChanged += (_, _) =>
            {
                if (control.SelectedItem is T value)
                {
                    changed(value);
                }
            };

            AddField(panel, title, control);
        }

        private static Button CreateButton(
            string title,
            Action action)
        {
            var button = new Button
            {
                Content = title,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center
            };

            button.Click += (_, _) => action();

            return button;
        }
    }
}

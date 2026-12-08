using System.Numerics;
using Avalonia.Controls;
using Avalonia.Layout;
using ZoneReborn.World.Scene;

namespace Editor.Objects;

public sealed partial class ObjectsPanel
{
    private readonly TextBox[] _placementPosition =
        [new() { Text = "0" }, new() { Text = "0" }, new() { Text = "0" }];
    private readonly StackPanel _coordinatePlacement = new() { Spacing = 8 };
    private Button _placeAtCoordinates = null!;

    private void BuildCoordinatePlacement(StackPanel root)
    {
        VectorFields(_coordinatePlacement, "Добавить по координатам · X / Y / Z, м", _placementPosition);
        _coordinatePlacement.Children.Add(Text(
            "Координаты задают начало модели. Поверхность под объектом не требуется. " +
            "После добавления можно изменить поворот и масштаб в свойствах объекта."));
        _placeAtCoordinates = new Button
        {
            Content = "Добавить модель по координатам",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _placeAtCoordinates.Click += (_, _) =>
        {
            try { PlaceSelectedAtCoordinates(); }
            catch (Exception exception) { _assetStatus.Text = exception.Message; }
        };
        _coordinatePlacement.Children.Add(_placeAtCoordinates);
        root.Children.Add(_coordinatePlacement);
    }

    private void PlaceSelectedAtCoordinates()
    {
        if (!CanBrowseLibrary || IsDragging || _readyAsset is not { } model ||
            _level?.Objects is not { CanSave: true } scene || !ReferenceEquals(_readyScene, scene))
            return;

        var transform = new SceneObjectTransform(Read(_placementPosition), Vector3.Zero, Vector3.One);
        var instance = scene.AddObject(model.File, transform.ToWorld());
        _selectedId = instance.Id;
        ShowSection(ObjectsSection.ObjectsInScene);
        RefreshInstances();
        _viewport?.FocusObject(instance);
        _status.Text = "Объект добавлен по указанным координатам. Ctrl+Z — отменить, Ctrl+S — сохранить.";
    }
}

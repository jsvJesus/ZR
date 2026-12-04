namespace ZoneReborn.World.Characters.Locomotion;

public sealed partial class CharacterWeaponController
{
    private CharacterAction? _reloadAction;

    private float _reloadTime;

    private float _reloadSpeed = 1f;

    public CharacterAction? ReloadAction =>
        _reloadAction;

    public bool HasReloadAnimation =>
        _reloadAction != null;

    public bool IsReloadAnimationComplete =>
        _reloadAction is { } action &&
        _reloadTime >= action.Clip.Duration;

    public float ReloadAnimationProgress =>
        _reloadAction is { } action
            ? Math.Clamp(
                _reloadTime /
                Math.Max(0.001f, action.Clip.Duration),
                0f,
                1f)
            : 0f;

    public float ReloadAnimationFrame =>
        _reloadAction is { } action
            ? action.Clip.FirstFrame +
              Math.Min(
                  _reloadTime,
                  action.Clip.Duration) *
              action.Clip.FrameRate *
              action.Clip.Direction
            : 0f;

    public float ReloadAnimationWeight
    {
        get
        {
            if (_reloadAction is not { } action)
            {
                return 0f;
            }

            float blendIn = Math.Clamp(
                _reloadTime /
                Math.Max(0.001f, action.BlendIn),
                0f,
                1f);

            float blendOut = Math.Clamp(
                (action.Clip.Duration - _reloadTime) /
                Math.Max(0.001f, action.BlendOut),
                0f,
                1f);

            return Math.Min(blendIn, blendOut);
        }
    }

    public bool TryStartReloadAnimation(
        string actionName,
        float speed = 1f)
    {
        if (Definition == null ||
            State != CharacterWeaponState.Held ||
            IsChanging ||
            HasReloadAnimation ||
            string.IsNullOrWhiteSpace(actionName))
        {
            return false;
        }

        if (!_library.Actions.TryGetValue(
                actionName,
                out CharacterAction? action))
        {
            return false;
        }

        _reloadAction = action;
        _reloadTime = 0f;

        _reloadSpeed = float.IsFinite(speed)
            ? Math.Clamp(speed, 0.1f, 5f)
            : 1f;

        Relaxed = false;

        return true;
    }

    public void AdvanceReloadAnimation(float deltaTime)
    {
        if (_reloadAction is not { } action ||
            !float.IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return;
        }

        _reloadTime = Math.Min(
            action.Clip.Duration,
            _reloadTime + deltaTime * _reloadSpeed);
    }

    public void StopReloadAnimation()
    {
        _reloadAction = null;
        _reloadTime = 0f;
        _reloadSpeed = 1f;
    }
}

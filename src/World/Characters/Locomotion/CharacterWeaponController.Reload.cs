namespace ZoneReborn.World.Characters.Locomotion;

public sealed partial class CharacterWeaponController
{
    private WeaponReloadSegment[] _reloadSegments = [];

    private int _reloadSegmentIndex;

    private float _reloadSegmentTime;

    private float _reloadTotalTime;

    private float _reloadElapsedTime;

    private float _reloadSpeed = 1f;

    public int ReloadInsertedRounds
    {
        get;
        private set;
    }

    public bool HasReloadAnimation =>
        _reloadSegments.Length > 0;

    public bool IsReloadAnimationComplete =>
        HasReloadAnimation &&
        _reloadSegmentIndex >= _reloadSegments.Length;

    private WeaponReloadSegment? CurrentReloadSegment =>
        HasReloadAnimation
            ? _reloadSegments[
                Math.Min(
                    _reloadSegmentIndex,
                    _reloadSegments.Length - 1)]
            : null;

    public CharacterAction? ReloadAction =>
        CurrentReloadSegment?.Action;

    public float ReloadAnimationProgress =>
        HasReloadAnimation
            ? Math.Clamp(
                _reloadElapsedTime /
                Math.Max(0.001f, _reloadTotalTime),
                0f,
                1f)
            : 0f;

    public float ReloadAnimationFrame
    {
        get
        {
            if (CurrentReloadSegment is not { } segment)
            {
                return 0f;
            }

            if (IsReloadAnimationComplete)
            {
                return segment.LastFrame;
            }

            float frame =
                segment.FirstFrame +
                _reloadSegmentTime *
                segment.Action.Clip.FrameRate *
                segment.Direction;

            return Math.Clamp(
                frame,
                Math.Min(
                    segment.FirstFrame,
                    segment.LastFrame),
                Math.Max(
                    segment.FirstFrame,
                    segment.LastFrame));
        }
    }

    public float ReloadAnimationWeight
    {
        get
        {
            if (!HasReloadAnimation)
            {
                return 0f;
            }

            CharacterAction first =
                _reloadSegments[0].Action;

            CharacterAction last =
                _reloadSegments[^1].Action;

            float blendIn = Math.Clamp(
                _reloadElapsedTime /
                Math.Max(0.001f, first.BlendIn),
                0f,
                1f);

            float blendOut = Math.Clamp(
                (_reloadTotalTime - _reloadElapsedTime) /
                Math.Max(0.001f, last.BlendOut),
                0f,
                1f);

            return Math.Min(
                blendIn,
                blendOut);
        }
    }

    private bool CanStartReloadAnimation()
    {
        return Definition != null &&
               State == CharacterWeaponState.Held &&
               !IsChanging &&
               !HasReloadAnimation;
    }

    public bool TryStartReloadAnimation(
        string actionName,
        float speed = 1f)
    {
        if (!CanStartReloadAnimation() ||
            string.IsNullOrWhiteSpace(actionName) ||
            !_library.Actions.TryGetValue(
                actionName,
                out CharacterAction? action))
        {
            return false;
        }

        WeaponReloadSegment[] segments =
        [
            new WeaponReloadSegment(
                action,
                action.Clip.FirstFrame,
                action.Clip.LastFrame,
                0)
        ];

        return BeginReloadSequence(
            segments,
            speed);
    }

    public bool TryStartScriptedReload(
        string script,
        int rounds,
        float speed = 1f)
    {
        if (!CanStartReloadAnimation())
        {
            return false;
        }

        WeaponReloadSegment[]? segments =
            WeaponReloadScript.Build(
                _library,
                script,
                rounds);

        if (segments == null ||
            segments.Length == 0)
        {
            return false;
        }

        if (script.StartsWith(
                "script:ReloadTOZ34",
                StringComparison.Ordinal))
        {
            speed *= 1.1f;
        }

        return BeginReloadSequence(
            segments,
            speed);
    }

    private bool BeginReloadSequence(
        WeaponReloadSegment[] segments,
        float speed)
    {
        float duration =
            segments.Sum(segment => segment.Duration);

        if (!float.IsFinite(duration) ||
            duration <= 0f)
        {
            return false;
        }

        _reloadSegments = segments;
        _reloadSegmentIndex = 0;
        _reloadSegmentTime = 0f;
        _reloadElapsedTime = 0f;
        _reloadTotalTime = duration;

        _reloadSpeed = float.IsFinite(speed)
            ? Math.Clamp(speed, 0.1f, 5f)
            : 1f;

        ReloadInsertedRounds = 0;

        Relaxed = false;

        return true;
    }

    public void AdvanceReloadAnimation(float deltaTime)
    {
        if (!HasReloadAnimation ||
            IsReloadAnimationComplete ||
            !float.IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return;
        }

        float remaining =
            deltaTime * _reloadSpeed;

        while (remaining > 0f &&
               _reloadSegmentIndex <
               _reloadSegments.Length)
        {
            WeaponReloadSegment segment =
                _reloadSegments[_reloadSegmentIndex];

            float available = Math.Max(
                0f,
                segment.Duration - _reloadSegmentTime);

            float step = Math.Min(
                remaining,
                available);

            _reloadSegmentTime += step;
            _reloadElapsedTime += step;

            remaining -= step;

            if (_reloadSegmentTime <
                segment.Duration - 0.00001f)
            {
                break;
            }

            ReloadInsertedRounds +=
                segment.InsertCount;

            _reloadSegmentIndex++;

            _reloadSegmentTime = 0f;
        }

        if (IsReloadAnimationComplete)
        {
            _reloadElapsedTime =
                _reloadTotalTime;
        }
    }

    public void StopReloadAnimation()
    {
        _reloadSegments = [];
        _reloadSegmentIndex = 0;
        _reloadSegmentTime = 0f;
        _reloadTotalTime = 0f;
        _reloadElapsedTime = 0f;
        _reloadSpeed = 1f;

        ReloadInsertedRounds = 0;
    }
}

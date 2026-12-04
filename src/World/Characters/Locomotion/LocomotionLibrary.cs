using System.Globalization;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Formats;

namespace ZoneReborn.World.Characters.Locomotion;

public sealed class LocomotionLibrary
{
    public IReadOnlyDictionary<string, CharacterAction> Actions { get; }
    public CharacterAction[] MovementActions { get; }
    public CharacterAction[] StopActions { get; }
    public CharacterCameraProfiles CameraProfiles { get; }
    public CharacterAction Idle => Actions["idle_0_stay_unarmed"];

    private LocomotionLibrary(Dictionary<string, CharacterAction> actions, CharacterCameraProfiles cameraProfiles)
    {
        Actions = actions;
        CameraProfiles = cameraProfiles;

        MovementActions = actions.Values
            .Where(action =>
                action.Trigger != null &&
                !action.Stop &&
                !action.Turn &&
                action.Track == 0 &&
                !action.Name.StartsWith(
                    "reload_",
                    StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(action =>
                action.Name.EndsWith(
                    "_aim",
                    StringComparison.Ordinal))
            .ToArray();

        StopActions = actions.Values.Where(a => a.Stop).ToArray();
    }

    public static LocomotionLibrary Read(AssetPaths assets, PackedSection model, CancellationToken cancellationToken)
    {
        // The original model contains two unnamed editor clips. The supported
        // locomotion actions do not reference them; they cannot be indexed by name.
        var animationSections = model.All("animation")
            .Where(animation => !string.IsNullOrEmpty(animation.String("name")))
            .ToDictionary(a => a.String("name"), StringComparer.Ordinal);
        var clips = new Dictionary<string, CharacterClip>(StringComparer.Ordinal);
        var animations = new Dictionary<string, SourceAnimation>(StringComparer.OrdinalIgnoreCase);
        var actions = new Dictionary<string, CharacterAction>(StringComparer.Ordinal);
        string[] explicitActions =
        [
            "pose_stay_to_crouch_unarmed", "pose_crouch_to_stay_unarmed",
            // The standing 45-degree clips are on the combat turn track.
            // Their node priorities keep the upper body on the unarmed base pose.
            "turn_left45_stay_incombat", "turn_right45_stay_incombat",
            "turn_left45_crouch_unarmed", "turn_right45_crouch_unarmed",
            JumpDefinition.HardLanding
        ];
        var requiredActions = new HashSet<string>(explicitActions, StringComparer.Ordinal);
        requiredActions.UnionWith(["pose_stay_to_crouch_incombat", "pose_crouch_to_stay_incombat"]);
        foreach (string holster in new[] { "weaponback", "weaponback2", "Pistol" })
            foreach (string verb in new[] { "equipweapon", "unEquipweapon" })
                foreach (string phase in new[] { "in", "out" })
                    requiredActions.Add($"{verb}_{holster}_{phase}");
        foreach (var jump in new[] { JumpDefinition.Right, JumpDefinition.Left, JumpDefinition.Fall, JumpDefinition.Stationary })
            requiredActions.UnionWith([jump.Up, jump.Fly, jump.FlyHigh, jump.DownMove, jump.DownStop]);

        var availableCaps = new HashSet<int>
        {
            0, 1, 2, 4, 16, 17, 24
        };

        foreach (var section in model.All("action"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            string name = section.String("name");
            var match = section.Find("match");
            var trigger = ReadMatch(match?.Find("trigger"));
            int track = (int)Number(section, "track", 0);

            // Keep the original model order for both unarmed and armed action matching.
            bool compatible =
                trigger != null &&
                trigger.CapsOn.Any(cap =>
                    cap is 0 or 1 or 4 or 16) &&
                trigger.CapsOn.All(availableCaps.Contains) &&
                track == 0;

            compatible |= trigger != null && (Flag(match, "stopLeftAction") || Flag(match, "stopRightAction"))
                && trigger.CapsOn.All(availableCaps.Contains) && track == 0;
            compatible |= name.StartsWith(
                              "handgrip_",
                              StringComparison.Ordinal) &&
                          (track is 10 or 11);

            bool isReloadAction =
                name.StartsWith(
                    "reload_",
                    StringComparison.OrdinalIgnoreCase) &&
                !name.Contains(
                    "_klin",
                    StringComparison.OrdinalIgnoreCase);

            compatible |= isReloadAction;

            if (!compatible && !requiredActions.Contains(name))
            {
                continue;
            }
            string animationName = section.String("animation");
            if (isReloadAction &&
                !animationSections.ContainsKey(animationName))
            {
                continue;
            }
            if (!clips.TryGetValue(animationName, out var clip))
            {
                var a = animationSections[animationName];
                string path = AssetPathResolver.Resolve(assets.Root, a.String("nodes") + ".animation");
                if (!animations.TryGetValue(path, out var animation)) animations.Add(path, animation = AnimationReader.Read(path));
                float first = Number(a, "firstFrame", 0), last = Number(a, "lastFrame", animation.Frames);
                float fps = Number(a, "frameRate", 30);
                // Track 12 exports held tails up to five frames past the source;
                // one finger pose is authored at frame 2 in a one-frame file.
                // Sampling holds the final key while keeping the authored timing/direction.
                bool heldTail =
                    ((track is 10 or 11 or 12) || isReloadAction) &&
                    Math.Max(first, last) <= animation.Frames + 5;

                bool invalidRange =
                    !float.IsFinite(first) ||
                    !float.IsFinite(last) ||
                    !float.IsFinite(fps) ||
                    first < 0f ||
                    last < 0f ||
                    fps <= 0f ||
                    (!heldTail &&
                     (first > animation.Frames ||
                      last > animation.Frames));

                if (invalidRange)
                {
                    string message =
                        $"Invalid frame range for {animationName}. " +
                        $"First: {first}, Last: {last}, " +
                        $"Frames: {animation.Frames}, FPS: {fps}.";

                    if (isReloadAction &&
                        !requiredActions.Contains(name))
                    {
                        System.Diagnostics.Trace.TraceWarning(message);

                        continue;
                    }

                    throw new InvalidDataException(message);
                }
                var cues = a.Find("cues")?.All("entry").Select(c => new AnimationCue(Number(c, "time", 0), c.String("name")))
                    .Where(c => c.Frame >= Math.Min(first, last) && c.Frame <= Math.Max(first, last))
                    .OrderBy(c => last >= first ? c.Frame : -c.Frame).ToArray() ?? [];
                var priorities = a.Find("NodePriority")?.Children.ToDictionary(n => n.Name, n => Convert.ToInt32(n.Value), StringComparer.Ordinal)
                    ?? new Dictionary<string, int>(StringComparer.Ordinal);
                clips.Add(animationName, clip = new(animationName, animation, fps, first, last, cues, priorities));
            }
            var action = new CharacterAction(name, clip, trigger, ReadMatch(match?.Find("cancel")),
                Number(section, "blendInTime", 0.2f), Number(section, "blendOutTime", 0.2f),
                Flag(section, "isMovement"), Flag(section, "isImpacting"), Flag(section, "isIgnorGravity"),
                Flag(match, "scalePlaybackSpeed"), Flag(match, "stopLeftAction"), Flag(match, "stopRightAction"),
                Number(match, "prevActionPlayTime", 0), track, Flag(match, "feetFollowDirection"));
            if (!actions.TryAdd(name, action)) throw new InvalidDataException($"Duplicate locomotion action {name}.");
        }

        foreach (string name in requiredActions.Concat(
                     new[]
                     {
                         "idle_0_stay_unarmed",
                         "idle_0_crouch_unarmed",
                         "idle_0_stay_incombat",
                         "idle_0_crouch_incombat",
                         "idle_0_stay_bored",
                         "idle_0_crouch_bored",
                         "idle_0_stay_aim",
                         "idle_0_crouch_aim"
                     }))
        {
            if (!actions.ContainsKey(name))
            {
                throw new InvalidDataException(
                    $"Missing locomotion action {name}."
                );
            }
        }

        return new(actions, CharacterCameraProfiles.Read(assets, cancellationToken));
    }

    private static ActionMatch? ReadMatch(PackedSection? section) => section == null ? null : new(
        Number(section, "minEntitySpeed", 0), Number(section, "maxEntitySpeed", float.MaxValue),
        Number(section, "minModelYaw", -360), Number(section, "maxModelYaw", 360),
        Number(section, "minEntityAux1", -360), Number(section, "maxEntityAux1", 360),
        Caps(section.Find("capsOn")), Caps(section.Find("capsOff")));

    private static int[] Caps(PackedSection? section) => section == null ? [] : section.Text
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
    private static bool Flag(PackedSection? section, string name) => section?.Find(name)?.Value is true;
    private static float Number(PackedSection? section, string name, float fallback)
    {
        var value = section?.Find(name);
        if (value == null) return fallback;
        return value.Value is float[] array ? array.Single() : float.Parse(value.Text, CultureInfo.InvariantCulture);
    }
}

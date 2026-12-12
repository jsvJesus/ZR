using Serilog;
using Server.Persistence.Repositories;

namespace Server.Characters
{
    internal enum CharacterSaveResult
    {
        None,
        Pending,
        Saved,
        CriticalSaved,
        Failed
    }

    internal sealed class CharacterSaveBuffer
    {
        public static readonly TimeSpan AutoSaveInterval =
            TimeSpan.FromSeconds(30);

        private readonly TimeProvider _clock;

        private CharacterWorldState _savedState;

        private CharacterProgressState _savedProgress;

        private long _dirtySince;

        private PendingWrite? _pending;

        public ServerPlayerProfile Profile { get; private set; }

        public CharacterWorldState State { get; private set; }

        public CharacterProgressState Progress { get; private set; }

        public bool Failed { get; private set; }

        public bool IsSaving => _pending is not null;

        public bool IsCriticalPending =>
            _pending?.Critical == true;

        public bool IsDirty =>
            State != _savedState ||
            Progress != _savedProgress;

        public bool IsAutoSaveDue =>
            !Failed &&
            !IsSaving &&
            IsDirty &&
            _clock.GetElapsedTime(_dirtySince) >= AutoSaveInterval;

        public CharacterSaveBuffer(
            CharacterPersistenceSnapshot snapshot,
            TimeProvider? clock = null)
        {
            ArgumentNullException.ThrowIfNull(snapshot);

            snapshot.State.Validate();
            snapshot.Progress.Validate();

            _clock = clock ?? TimeProvider.System;

            Profile = snapshot.Profile;

            State = snapshot.State;
            Progress = snapshot.Progress;

            _savedState = State;
            _savedProgress = Progress;

            _dirtySince = _clock.GetTimestamp();
        }

        public void Stage(
            CharacterWorldState state,
            CharacterProgressState progress)
        {
            if (Failed || IsCriticalPending)
            {
                throw new InvalidOperationException(
                    "Character state cannot be modified.");
            }

            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(progress);

            state.Validate();
            progress.Validate();

            bool wasDirty = IsDirty;

            State = state;
            Progress = progress;

            if (!wasDirty && IsDirty)
            {
                _dirtySince = _clock.GetTimestamp();
            }
        }

        public Task<long?>? StartAutoSave(
            CharacterRepository repository,
            string leaseOwnerId,
            bool force = false)
        {
            if (Failed ||
                IsSaving ||
                !IsDirty ||
                (!force && !IsAutoSaveDue))
            {
                return null;
            }

            return StartWrite(
                repository,
                leaseOwnerId,
                State,
                Progress,
                critical: false);
        }

        public Task<long?> StartCriticalSave(
            CharacterRepository repository,
            string leaseOwnerId,
            CharacterWorldState state,
            CharacterProgressState progress)
        {
            if (Failed || IsSaving)
            {
                throw new InvalidOperationException(
                    "Character save is unavailable.");
            }

            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(progress);

            state.Validate();
            progress.Validate();

            return StartWrite(
                repository,
                leaseOwnerId,
                state,
                progress,
                critical: true);
        }

        private Task<long?> StartWrite(
            CharacterRepository repository,
            string leaseOwnerId,
            CharacterWorldState state,
            CharacterProgressState progress,
            bool critical)
        {
            ArgumentNullException.ThrowIfNull(repository);

            if (!Guid.TryParseExact(
                    leaseOwnerId,
                    "D",
                    out Guid owner) ||
                owner == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Invalid character save owner.");
            }

            long accountId = Profile.AccountId;
            long characterId = Profile.Id;
            long revision = Profile.Revision;

            Task<long?> task = Task.Run(
                async () =>
                {
                    using CancellationTokenSource timeout =
                        new(TimeSpan.FromSeconds(5));

                    return await repository.SavePersistenceAsync(
                        accountId,
                        characterId,
                        revision,
                        state,
                        progress,
                        timeout.Token,
                        leaseOwnerId);
                });

            _pending = new PendingWrite(
                Task: task,
                State: state,
                Progress: progress,
                ExpectedRevision: revision,
                Critical: critical);

            return task;
        }

        public CharacterSaveResult Complete()
        {
            if (Failed)
            {
                return CharacterSaveResult.Failed;
            }

            if (_pending is not { } pending)
            {
                return CharacterSaveResult.None;
            }

            if (!pending.Task.IsCompleted)
            {
                return CharacterSaveResult.Pending;
            }

            _pending = null;

            if (!pending.Task.IsCompletedSuccessfully ||
                pending.Task.Result is not long revision ||
                revision != pending.ExpectedRevision + 1)
            {
                Failed = true;

                string reason =
                    pending.Task.Exception?
                        .GetBaseException()
                        .GetType()
                        .Name
                    ?? "Ownership, revision or commit failure";

                Log.Error(
                    "Character save failed: Character {CharacterId}, " +
                    "Revision {Revision}, Reason {Reason}. Reload required.",
                    Profile.Id,
                    Profile.Revision,
                    reason);

                return CharacterSaveResult.Failed;
            }

            Profile = Profile with
            {
                Revision = revision,
                Level = pending.Progress.Level,
                Experience = pending.Progress.Experience,
                Reputation = pending.Progress.Reputation,
                FactionPrestige = pending.Progress.FactionPrestige,
                FactionReputation = pending.Progress.FactionReputation
            };

            _savedState = pending.State;
            _savedProgress = pending.Progress;

            if (pending.Critical)
            {
                State = pending.State;
                Progress = pending.Progress;
            }

            _dirtySince = _clock.GetTimestamp();

            Log.Information(
                "Character saved: Character {CharacterId}, " +
                "Revision {Revision}, Critical {Critical}",
                Profile.Id,
                Profile.Revision,
                pending.Critical);

            return pending.Critical
                ? CharacterSaveResult.CriticalSaved
                : CharacterSaveResult.Saved;
        }

        public async Task<bool> FlushAsync(
            CharacterRepository repository,
            string leaseOwnerId)
        {
            if (_pending is { } pending)
            {
                await ObserveAsync(pending.Task);

                Complete();
            }

            if (Failed)
            {
                return false;
            }

            Task<long?>? finalSave = StartAutoSave(
                repository,
                leaseOwnerId,
                force: true);

            if (finalSave is not null)
            {
                await ObserveAsync(finalSave);

                Complete();
            }

            return !Failed &&
                   !IsSaving &&
                   !IsDirty;
        }

        private static async Task ObserveAsync(
            Task task)
        {
            try
            {
                await task;
            }
            catch
            {
                // Complete handles failed and cancelled operations.
            }
        }

        private sealed record PendingWrite(
            Task<long?> Task,
            CharacterWorldState State,
            CharacterProgressState Progress,
            long ExpectedRevision,
            bool Critical);
    }
}

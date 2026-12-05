using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Runtime.Audio
{
    internal sealed class FmodInteractionAudio : IDisposable
    {
        private const string Library = "fmodstudio";

        private nint _system;

        private readonly Dictionary<string, nint> _events =
            new(StringComparer.OrdinalIgnoreCase);

        private sealed class AudioSettings
        {
            public string HeaderVersion { get; set; } = "";

            public Dictionary<string, string> Events
            {
                get;
                set;
            } = new();
        }

        public FmodInteractionAudio(string packsRoot)
        {
            try
            {
                Initialize(packsRoot);
            }
            catch (Exception exception)
            {
                Trace.TraceWarning(
                    "FMOD: " + exception.Message);

                Dispose();
            }
        }

        private void Initialize(string packsRoot)
        {
            string root = Path.Combine(
                packsRoot,
                "sounds");

            string configPath = Path.Combine(
                root,
                "interaction.json");

            if (!File.Exists(configPath))
            {
                return;
            }

            AudioSettings? settings =
                JsonSerializer.Deserialize<AudioSettings>(
                    File.ReadAllText(configPath),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (settings == null)
            {
                return;
            }

            string version = settings.HeaderVersion
                .Replace(
                    "0x",
                    "",
                    StringComparison.OrdinalIgnoreCase);

            if (!uint.TryParse(
                    version,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out uint headerVersion) ||
                headerVersion == 0)
            {
                return;
            }

            Check(SystemCreate(
                out _system,
                headerVersion));

            Check(SystemInitialize(
                _system,
                256,
                0,
                0,
                nint.Zero));

            string bankRoot = Path.Combine(
                root,
                "banks");

            string[] bankNames =
            [
                "MasterBank.bank",
                "MasterBank.strings.bank",
                "fd_sound_GUI.bank",
                "fd_sound_items.bank",
                "fd_sound_player.bank",
                "fd_sound_environment.bank"
            ];

            var eventPaths =
                new SortedSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (string name in bankNames)
            {
                string path = Path.Combine(
                    bankRoot,
                    name);

                if (!File.Exists(path))
                {
                    Trace.TraceWarning(
                        $"FMOD bank not found: {name}");

                    continue;
                }

                Check(LoadBankFile(
                    _system,
                    path,
                    0,
                    out nint bank));

                ReadBankEvents(
                    bank,
                    eventPaths);
            }

            File.WriteAllLines(
                Path.Combine(
                    root,
                    "available-events.txt"),
                eventPaths);

            foreach (var pair in settings.Events)
            {
                if (string.IsNullOrWhiteSpace(
                        pair.Value))
                {
                    continue;
                }

                int result = GetEvent(
                    _system,
                    pair.Value,
                    out nint description);

                if (result == 0 &&
                    description != nint.Zero)
                {
                    _events[pair.Key] =
                        description;
                }
                else
                {
                    Trace.TraceWarning(
                        $"FMOD event not found: {pair.Value}");
                }
            }
        }

        private static void ReadBankEvents(
            nint bank,
            ISet<string> destination)
        {
            if (GetEventCount(
                    bank,
                    out int count) != 0 ||
                count <= 0)
            {
                return;
            }

            var events = new nint[count];

            if (GetEventList(
                    bank,
                    events,
                    events.Length,
                    out int actual) != 0)
            {
                return;
            }

            foreach (nint description in
                     events.Take(
                         Math.Min(actual, events.Length)))
            {
                var buffer = new byte[4096];

                if (GetEventPath(
                        description,
                        buffer,
                        buffer.Length,
                        out int length) != 0)
                {
                    continue;
                }

                int size = Math.Clamp(
                    length - 1,
                    0,
                    buffer.Length);

                string path = Encoding.UTF8.GetString(
                    buffer,
                    0,
                    size);

                if (!string.IsNullOrWhiteSpace(path))
                {
                    destination.Add(path);
                }
            }
        }

        public void Play(string name)
        {
            if (_system == nint.Zero ||
                !_events.TryGetValue(
                    name,
                    out nint description))
            {
                return;
            }

            if (CreateInstance(
                    description,
                    out nint instance) != 0)
            {
                return;
            }

            try
            {
                StartInstance(instance);
            }
            finally
            {
                ReleaseInstance(instance);
            }
        }

        public void Update()
        {
            if (_system != nint.Zero)
            {
                SystemUpdate(_system);
            }
        }

        public void Dispose()
        {
            _events.Clear();

            if (_system == nint.Zero)
            {
                return;
            }

            SystemRelease(_system);

            _system = nint.Zero;
        }

        private static void Check(int result)
        {
            if (result != 0)
            {
                throw new InvalidOperationException(
                    $"FMOD error: {result}");
            }
        }

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_Create",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int SystemCreate(
            out nint system,
            uint headerVersion);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_Initialize",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int SystemInitialize(
            nint system,
            int maxChannels,
            uint studioFlags,
            uint coreFlags,
            nint extraDriverData);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_LoadBankFile",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int LoadBankFile(
            nint system,
            [MarshalAs(UnmanagedType.LPUTF8Str)]
            string fileName,
            uint flags,
            out nint bank);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_GetEvent",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetEvent(
            nint system,
            [MarshalAs(UnmanagedType.LPUTF8Str)]
            string path,
            out nint description);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_Bank_GetEventCount",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetEventCount(
            nint bank,
            out int count);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_Bank_GetEventList",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetEventList(
            nint bank,
            [Out] nint[] array,
            int capacity,
            out int count);

        [DllImport(
            Library,
            EntryPoint =
                "FMOD_Studio_EventDescription_GetPath",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetEventPath(
            nint description,
            [Out] byte[] path,
            int capacity,
            out int retrieved);

        [DllImport(
            Library,
            EntryPoint =
                "FMOD_Studio_EventDescription_CreateInstance",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int CreateInstance(
            nint description,
            out nint instance);

        [DllImport(
            Library,
            EntryPoint =
                "FMOD_Studio_EventInstance_Start",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int StartInstance(
            nint instance);

        [DllImport(
            Library,
            EntryPoint =
                "FMOD_Studio_EventInstance_Release",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int ReleaseInstance(
            nint instance);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_Update",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int SystemUpdate(
            nint system);

        [DllImport(
            Library,
            EntryPoint = "FMOD_Studio_System_Release",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int SystemRelease(
            nint system);
    }
}

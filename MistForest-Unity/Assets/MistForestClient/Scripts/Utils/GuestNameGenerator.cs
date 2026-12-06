using System;
using System.Threading.Tasks;
using MistForest.Core.Utils;
using MistForestClient.Art.UI.GuestName;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MistForestClient.Utils
{
    public class GuestNameGenerator
    {
        // GameRandom is a mutable struct: a readonly or zero-initialized instance repeats forever.
        private GameRandom _random;
        private readonly GuestNameI18n _guestNameI18n;
        private string[] _prefixes = Array.Empty<string>();
        private string[] _nouns = Array.Empty<string>();
        private Task _refreshTask = Task.CompletedTask;

        private GuestNameGenerator(GuestNameI18n guestNameI18n)
        {
            if (guestNameI18n == null)
                throw new ArgumentNullException(nameof(guestNameI18n));

            _guestNameI18n = guestNameI18n;
            _random = GameRandom.New(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0))!.Value;
        }

        /// <summary>Loads the current locale without blocking the Unity player or WebGL.</summary>
        public static async Task<GuestNameGenerator> NewAsync(GuestNameI18n guestNameI18n)
        {
            var result = new GuestNameGenerator(guestNameI18n);
            await result.RefreshAsync();
            return result;
        }

        /// <summary>Legacy synchronous entry point. Use NewAsync for UI and WebGL.</summary>
        public static GuestNameGenerator New(GuestNameI18n guestNameI18n)
        {
            var result = new GuestNameGenerator(guestNameI18n);
            var entries = result.Entries();
            var names = new string[entries.Length];
            for (int i = 0; i < entries.Length; i++)
                names[i] = entries[i].GetLocalizedString();
            result.CacheNames(names);
            return result;
        }

        /// <summary>Call when opening the dialog or after a language change. Concurrent callers share one load.</summary>
        public Task RefreshAsync()
        {
            if (_refreshTask.IsCompleted)
                _refreshTask = RefreshCoreAsync();
            return _refreshTask;
        }

        private async Task RefreshCoreAsync()
        {
            await LocalizationSettings.InitializationOperation.IntoTask();
            var entries = Entries();

            while (true)
            {
                var locale = await LocalizationSettings.SelectedLocaleAsync.IntoTask();
                var loads = new Task<string>[entries.Length];
                for (int i = 0; i < entries.Length; i++)
                {
                    // Freeze the locale for this batch, so a switch cannot mix two languages in one name.
                    var entry = new LocalizedString(
                        entries[i].TableReference,
                        entries[i].TableEntryReference
                    )
                    {
                        LocaleOverride = locale,
                        FallbackState = entries[i].FallbackState,
                    };
                    loads[i] = entry.GetLocalizedStringAsync().IntoTask();
                }

                var names = await Task.WhenAll(loads);
                var currentLocale = await LocalizationSettings.SelectedLocaleAsync.IntoTask();
                if (currentLocale != locale)
                    continue;

                CacheNames(names);
                return;
            }
        }

        private LocalizedString[] Entries() =>
            [
                _guestNameI18n.Lost,
                _guestNameI18n.MistSeeking,
                _guestNameI18n.Lurking,
                _guestNameI18n.WindListening,
                _guestNameI18n.Sylvan,
                _guestNameI18n.Nameless,
                _guestNameI18n.Wanderer,
                _guestNameI18n.Sentinel,
                _guestNameI18n.Hunter,
                _guestNameI18n.Ranger,
                _guestNameI18n.Sprite,
                _guestNameI18n.Thief,
            ];

        private void CacheNames(string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i]))
                    throw new InvalidOperationException("Guest name localization is missing.");
            }

            // Validate every combination before replacing the previous locale's complete cache.
            for (int prefix = 0; prefix < 6; prefix++)
            for (int noun = 6; noun < 12; noun++)
            {
                if (names[prefix].Length + names[noun].Length + 5 > 32)
                    throw new InvalidOperationException(
                        "A guest name translation exceeds the 32-character name limit."
                    );
            }

            _prefixes = new string[6];
            _nouns = new string[6];
            Array.Copy(names, 0, _prefixes, 0, 6);
            Array.Copy(names, 6, _nouns, 0, 6);
        }

        public string Generate()
        {
            if (_prefixes.Length == 0 || _nouns.Length == 0)
                throw new InvalidOperationException(
                    "Await NewAsync or RefreshAsync before generating a guest name."
                );

            string prefix = _prefixes[_random.NextInt(0.._prefixes.Length)!.Value];
            string noun = _nouns[_random.NextInt(0.._nouns.Length)!.Value];
            int number = _random.NextInt(1000..10000)!.Value;
            return $"{prefix}{noun}_{number}";
        }
    }
}

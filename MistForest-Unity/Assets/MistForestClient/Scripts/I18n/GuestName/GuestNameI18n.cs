using System;
using UnityEngine;
using UnityEngine.Localization;

namespace MistForestClient.Art.UI.GuestName
{
    public class GuestNameI18n : MonoBehaviour
    {
        [SerializeField]
        public LocalizedString Lost = NameString("Lost");

        [SerializeField]
        public LocalizedString MistSeeking = NameString("MistSeeking");

        [SerializeField]
        public LocalizedString Lurking = NameString("Lurking");

        [SerializeField]
        public LocalizedString WindListening = NameString("WindListening");

        [SerializeField]
        public LocalizedString Sylvan = NameString("Sylvan");

        [SerializeField]
        public LocalizedString Nameless = NameString("Nameless");

        [SerializeField]
        public LocalizedString Wanderer = NameString("Wanderer");

        [SerializeField]
        public LocalizedString Sentinel = NameString("Sentinel");

        [SerializeField]
        public LocalizedString Hunter = NameString("Hunter");

        [SerializeField]
        public LocalizedString Ranger = NameString("Ranger");

        [SerializeField]
        public LocalizedString Sprite = NameString("Sprite");

        [SerializeField]
        public LocalizedString Thief = NameString("Thief");

        private static LocalizedString NameString(string key) =>
            new(new Guid("84313b3f39c8f2f0da4481486cdc7b0d"), key);
    }
}

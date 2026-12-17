using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace SoulForest.Network
{
    // Relay region: host-side choice (auto = Relay picks the lowest-latency region) and the region in use, for display.
    public partial class GameSession
    {
        /// <summary>Region setting value meaning "Relay chooses" (QoS, default).</summary>
        public const string AutoRegion = "";
        /// <summary>Region setting value meaning "the available Europe region closest to Turkey".</summary>
        public const string NearestEuropeToTurkey = "auto-europe-tr";

        const string RegionPrefKey = "RelayRegion";
        const string NetworkPropertyKey = "_session_network"; // Multiplayer SDK's (internal) network metadata session property

        // Relay region ids ordered by approximate distance from Istanbul.
        static readonly string[] EuropeByDistanceFromTurkey =
            { "europe-central2", "europe-west3", "europe-north1", "europe-west1", "europe-west4", "europe-west2" };

        /// <summary>Saved host region setting: <see cref="AutoRegion"/>, <see cref="NearestEuropeToTurkey"/> or a Relay region id.</summary>
        public static string RegionSetting
        {
            get => PlayerPrefs.GetString(RegionPrefKey, AutoRegion);
            set => PlayerPrefs.SetString(RegionPrefKey, value ?? AutoRegion);
        }

        /// <summary>Relay region of the current session, or null when unknown / not on Relay.</summary>
        public string RelayRegion
        {
            get
            {
                if (CurrentMode == Mode.SinglePlayer) return L10n.T("Yerel (Relay yok)");
                if (session == null || !session.Properties.TryGetValue(NetworkPropertyKey, out var property)) return null;
                // The network metadata is stored as JSON; RelayRegion is set because the host enables PreserveRegion.
                var match = Regex.Match(property.Value ?? "", "\"RelayRegion\"\\s*:\\s*\"([^\"]+)\"");
                return match.Success ? match.Groups[1].Value : null;
            }
        }

        /// <summary>Lists the Relay regions (signs in first).</summary>
        public static async Task<List<Region>> ListRelayRegionsAsync()
        {
            await SignInAsync();
            return await RelayService.Instance.ListRegionsAsync();
        }

        // Resolves the saved setting to a Relay region id; null = let Relay choose.
        static async Task<string> ResolveRegionAsync()
        {
            var setting = RegionSetting;
            if (string.IsNullOrEmpty(setting)) return null;
            if (setting != NearestEuropeToTurkey) return setting;
            var ids = new List<string>();
            foreach (var region in await RelayService.Instance.ListRegionsAsync()) ids.Add(region.Id);
            var nearest = NearestEuropeRegion(ids);
            if (nearest == null) Debug.LogWarning("[Relay] Listede Avrupa bölgesi yok, otomatik seçime dönülüyor.");
            return nearest;
        }

        /// <summary>The available Europe region closest to Turkey, or null when the list has none.</summary>
        public static string NearestEuropeRegion(IReadOnlyCollection<string> available)
        {
            foreach (var id in EuropeByDistanceFromTurkey)
                foreach (var a in available)
                    if (a == id) return id;
            foreach (var a in available)
                if (a.StartsWith("europe")) return a;
            return null;
        }

        void LogRelayRegion(string requested)
        {
            var region = RelayRegion ?? "bilinmiyor";
            Debug.Log(CurrentMode == Mode.Host
                ? $"[Relay] Host bölgesi: {region} (ayar: {(string.IsNullOrEmpty(requested) ? "otomatik" : requested)})"
                : $"[Relay] Bağlanılan bölge: {region}");
        }
    }
}

// Steam Favourites Importer
// Derived from CollectionImporter.cs in Yalgrin's Steam Collection Importer
// (https://github.com/Yalgrin/playnite-steam-collection-importer-plugin, commit 2807bc9),
// LGPL-2.1. Modified by fexofenadine: reads only the Favourites collection of the Steam
// account linked in Playnite's Steam library plugin, and keeps the raw collection key.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SteamFavouritesImporter.Exceptions;

namespace SteamFavouritesImporter
{
    public static class FavouritesReader
    {
        /// <summary>Raw key of Steam's built-in Favourites collection (confirmed against real data, 2026-12).</summary>
        public const string FavouritesKey = "user-collections.favorite";

        /// <summary>Offset between a SteamID64 and the account id (SteamID3) used for userdata folder names.</summary>
        private const ulong SteamId64Base = 76561197960265728UL;

        public static readonly Guid SteamLibraryPluginId = Guid.Parse("cb91dfc9-b977-43bf-8e70-55f46e410fab");

        /// <summary>
        /// Reads the favourite app ids of the Steam account linked in Playnite's Steam library plugin.
        /// </summary>
        /// <param name="extensionsDataPath">PlayniteApi.Paths.ExtensionsDataPath</param>
        public static FavouritesResult Read(string extensionsDataPath)
        {
            var steamId3 = GetLinkedAccountId(extensionsDataPath);
            var installPath = GetSteamInstallPath();
            var file = Path.Combine(installPath, "userdata", steamId3.ToString(), "config", "cloudstorage",
                "cloud-storage-namespace-1.json");

            if (!File.Exists(file))
            {
                throw new FavouritesNotFoundException(
                    $"Steam collections file not found for linked account {steamId3}: {file}");
            }

            var entries = JsonConvert.DeserializeObject<List<List<object>>>(File.ReadAllText(file));
            var favourites = FindFavourites(entries);
            if (favourites == null)
            {
                throw new FavouritesNotFoundException(
                    $"No '{FavouritesKey}' entry in {file}. Steam's data format may have changed.");
            }

            return new FavouritesResult
            {
                AppIds = new HashSet<string>(favourites.GameIds ?? new List<string>()),
                SteamAccountId = steamId3,
                SourceFile = file
            };
        }

        private static CollectionEntry FindFavourites(List<List<object>> entries)
        {
            if (entries == null)
            {
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry == null || entry.Count != 2 || !(entry[0] is string key) || key != FavouritesKey)
                {
                    continue;
                }

                if (!(entry[1] is JObject meta))
                {
                    continue;
                }

                var isDeleted = meta["is_deleted"];
                if (isDeleted != null && isDeleted.Type == JTokenType.Boolean && isDeleted.Value<bool>())
                {
                    continue;
                }

                var value = meta["value"];
                if (value == null || value.Type != JTokenType.String)
                {
                    continue;
                }

                var collection = JsonConvert.DeserializeObject<CollectionEntry>(value.Value<string>());
                if (collection != null)
                {
                    return collection;
                }
            }

            return null;
        }

        private static ulong GetLinkedAccountId(string extensionsDataPath)
        {
            var configPath = Path.Combine(extensionsDataPath, SteamLibraryPluginId.ToString(), "config.json");
            if (!File.Exists(configPath))
            {
                throw new SteamAccountNotLinkedException($"Steam library plugin settings not found: {configPath}");
            }

            var config = JObject.Parse(File.ReadAllText(configPath));
            var userIdText = config["UserId"]?.ToString();
            if (string.IsNullOrWhiteSpace(userIdText) || !ulong.TryParse(userIdText, out var steamId64) ||
                steamId64 <= SteamId64Base)
            {
                throw new SteamAccountNotLinkedException(
                    $"Steam library plugin has no valid linked account (UserId='{userIdText}')");
            }

            return steamId64 - SteamId64Base;
        }

        private static string GetSteamInstallPath()
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "SteamLibrary");
            if (assembly == null)
            {
                throw new SteamLibraryNotFoundException("SteamLibrary not found");
            }

            var steamType = assembly.GetType("SteamLibrary.Steam");
            if (steamType == null)
            {
                throw new SteamLibraryNotFoundException("SteamLibrary.Steam not found");
            }

            var installPathMethod = steamType.GetProperty("InstallationPath")?.GetGetMethod();
            if (installPathMethod == null)
            {
                throw new SteamLibraryNotFoundException("SteamLibrary.Steam.InstallationPath not found");
            }

            if (!(installPathMethod.Invoke(null, null) is string installPath) || string.IsNullOrEmpty(installPath))
            {
                throw new SteamLibraryNotFoundException(
                    "SteamLibrary.Steam.InstallationPath returned null or not a string");
            }

            return installPath;
        }
    }

    internal class CollectionEntry
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("name")] public string Name { get; set; }
        [JsonProperty("added")] public List<string> GameIds { get; set; }
    }

    public class FavouritesResult
    {
        public HashSet<string> AppIds { get; set; }
        public ulong SteamAccountId { get; set; }
        public string SourceFile { get; set; }
    }
}

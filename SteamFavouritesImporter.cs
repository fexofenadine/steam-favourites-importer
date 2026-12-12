// Steam Favourites Importer
// Derived from SteamCollectionImporter.cs in Yalgrin's Steam Collection Importer
// (https://github.com/Yalgrin/playnite-steam-collection-importer-plugin, commit 2807bc9),
// LGPL-2.1. Modified by fexofenadine: imports only Steam's Favourites collection into Playnite's
// Favorite flag, additively. This plugin never sets Game.Favorite to false and never touches
// categories.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using SteamFavouritesImporter.Exceptions;
using SteamFavouritesImporter.Settings;

namespace SteamFavouritesImporter
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class SteamFavouritesImporter : GenericPlugin
    {
        private const string NotificationId = "fexofenadine-SteamFavouritesImporter-Notification";
        private const string LocPrefix = "LOC_fexofenadine_SteamFavouritesImporter_";
        private const int MaxPreviewNames = 25;

        private static readonly ILogger Logger = LogManager.GetLogger();

        public override Guid Id { get; } = Guid.Parse("f74377e5-95a4-46d0-a8ba-18915c9c2ba4");

        private SteamFavouritesImporterViewModel Settings { get; }

        public SteamFavouritesImporter(IPlayniteAPI api) : base(api)
        {
            Settings = new SteamFavouritesImporterViewModel(this);
            Properties = new GenericPluginProperties { HasSettings = true };
        }

        public override ISettings GetSettings(bool firstRunSettings) => Settings;

        public override UserControl GetSettingsView(bool firstRunSettings) =>
            new SteamFavouritesImporterSettingsView();

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                MenuSection = "@" + Loc("Menu_SectionName"),
                Description = Loc("Menu_ImportForAllGames"),
                Action = a => ImportInteractive(null)
            };
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            if (!args.Games.Any(IsSteamGame))
            {
                yield break;
            }

            var gameIds = args.Games.Select(g => g.Id).ToList();
            yield return new GameMenuItem
            {
                MenuSection = Loc("Menu_SectionName"),
                Description = Loc("Menu_ImportForSelectedGames"),
                Action = a => ImportInteractive(gameIds)
            };
        }

        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            if (!Settings.Settings.ImportOnLibraryUpdate)
            {
                return;
            }

            PlayniteApi.Notifications.Remove(NotificationId);
            try
            {
                var plan = BuildPlan(null);
                Apply(plan);
                PlayniteApi.Notifications.Add(new NotificationMessage(NotificationId,
                    Loc("Notification_Prefix") + " " + FormatResult(plan), NotificationType.Info));
            }
            catch (Exception e)
            {
                Logger.Error(e, "Automatic Steam favourites import failed");
                PlayniteApi.Notifications.Add(new NotificationMessage(NotificationId,
                    Loc("Notification_Prefix") + " " + DescribeError(e), NotificationType.Error));
            }
        }

        private void ImportInteractive(List<Guid> gameIds)
        {
            var caption = Loc("Menu_SectionName");
            try
            {
                var plan = BuildPlan(gameIds);
                if (plan.ToFavourite.Count == 0)
                {
                    PlayniteApi.Dialogs.ShowMessage(FormatResult(plan), caption, MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                var names = plan.ToFavourite.Select(g => g.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                var shown = string.Join(Environment.NewLine, names.Take(MaxPreviewNames).Select(n => "  • " + n));
                if (names.Count > MaxPreviewNames)
                {
                    shown += Environment.NewLine + string.Format(Loc("Preview_AndMore"), names.Count - MaxPreviewNames);
                }

                var confirm = PlayniteApi.Dialogs.ShowMessage(
                    string.Format(Loc("Preview"), plan.ToFavourite.Count) + Environment.NewLine + Environment.NewLine +
                    shown, caption, MessageBoxButton.OKCancel, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.OK)
                {
                    return;
                }

                Apply(plan);
                PlayniteApi.Dialogs.ShowMessage(FormatResult(plan), caption, MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception e)
            {
                Logger.Error(e, "Steam favourites import failed");
                PlayniteApi.Dialogs.ShowErrorMessage(DescribeError(e), caption);
            }
        }

        private ImportPlan BuildPlan(List<Guid> gameIds)
        {
            var favourites = FavouritesReader.Read(PlayniteApi.Paths.ExtensionsDataPath);
            Logger.Info($"Read {favourites.AppIds.Count} Steam favourites for account {favourites.SteamAccountId} " +
                        $"from {favourites.SourceFile}");

            var scope = gameIds == null ? null : new HashSet<Guid>(gameIds);
            var steamGames = PlayniteApi.Database.Games
                .Where(g => IsSteamGame(g) && (scope == null || scope.Contains(g.Id)))
                .ToList();

            var matched = steamGames.Where(g => favourites.AppIds.Contains(g.GameId)).ToList();
            var inLibrary = new HashSet<string>(PlayniteApi.Database.Games.Where(IsSteamGame).Select(g => g.GameId));

            return new ImportPlan
            {
                ToFavourite = matched.Where(g => !g.Favorite).ToList(),
                AlreadyFavourite = matched.Count(g => g.Favorite),
                // Only meaningful for a whole-library run.
                NotInLibrary = scope == null ? favourites.AppIds.Count(id => !inLibrary.Contains(id)) : 0
            };
        }

        private void Apply(ImportPlan plan)
        {
            if (plan.ToFavourite.Count == 0)
            {
                return;
            }

            using (PlayniteApi.Database.BufferedUpdate())
            {
                foreach (var game in plan.ToFavourite)
                {
                    // Additive only: this is the single place a game is modified, and only ever to true.
                    Logger.Info($"Favouriting {game.Name} (Steam app id {game.GameId})");
                    game.Favorite = true;
                    PlayniteApi.Database.Games.Update(game);
                }
            }
        }

        private static bool IsSteamGame(Game game) => game.PluginId == FavouritesReader.SteamLibraryPluginId;

        private string FormatResult(ImportPlan plan)
        {
            var parts = new List<string>
            {
                plan.ToFavourite.Count == 0
                    ? Loc("Result_NoChanges")
                    : string.Format(Loc("Result_Favourited"), plan.ToFavourite.Count)
            };
            if (plan.AlreadyFavourite > 0)
            {
                parts.Add(string.Format(Loc("Result_AlreadyFavourite"), plan.AlreadyFavourite));
            }

            if (plan.NotInLibrary > 0)
            {
                parts.Add(string.Format(Loc("Result_NotInLibrary"), plan.NotInLibrary));
            }

            return string.Join(" ", parts);
        }

        private string DescribeError(Exception e)
        {
            switch (e)
            {
                case SteamLibraryNotFoundException _:
                    return Loc("Error_NoSteamLibrary");
                case SteamAccountNotLinkedException _:
                    return Loc("Error_NoLinkedAccount");
                case FavouritesNotFoundException _:
                    return Loc("Error_FavouritesNotFound");
                default:
                    return Loc("Error_Generic");
            }
        }

        private string Loc(string key) => PlayniteApi.Resources.GetString(LocPrefix + key);

        private class ImportPlan
        {
            public List<Game> ToFavourite { get; set; }
            public int AlreadyFavourite { get; set; }
            public int NotInLibrary { get; set; }
        }
    }
}

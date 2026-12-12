// Steam Favourites Importer. Derived from SteamCollectionImporterSettings.cs in Yalgrin's
// Steam Collection Importer (LGPL-2.1); modified by fexofenadine (single setting).

using System.Collections.Generic;
using Playnite.SDK;
using Playnite.SDK.Data;

namespace SteamFavouritesImporter.Settings
{
    public class SteamFavouritesImporterSettings : ObservableObject
    {
        private bool _importOnLibraryUpdate;

        public bool ImportOnLibraryUpdate
        {
            get => _importOnLibraryUpdate;
            set => SetValue(ref _importOnLibraryUpdate, value);
        }
    }

    public class SteamFavouritesImporterViewModel : ObservableObject, ISettings
    {
        private readonly SteamFavouritesImporter _plugin;
        private SteamFavouritesImporterSettings _editingClone;
        private SteamFavouritesImporterSettings _settings;

        public SteamFavouritesImporterSettings Settings
        {
            get => _settings;
            private set
            {
                _settings = value;
                OnPropertyChanged();
            }
        }

        public SteamFavouritesImporterViewModel(SteamFavouritesImporter plugin)
        {
            _plugin = plugin;
            Settings = plugin.LoadPluginSettings<SteamFavouritesImporterSettings>() ??
                       new SteamFavouritesImporterSettings();
        }

        public void BeginEdit() => _editingClone = Serialization.GetClone(Settings);

        public void CancelEdit() => Settings = _editingClone;

        public void EndEdit() => _plugin.SavePluginSettings(Settings);

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}

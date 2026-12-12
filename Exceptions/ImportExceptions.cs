// Steam Favourites Importer. Derived from SteamLibraryNotFoundException.cs in Yalgrin's
// Steam Collection Importer (LGPL-2.1); modified by fexofenadine.

using System;

namespace SteamFavouritesImporter.Exceptions
{
    /// <summary>Playnite's Steam library plugin isn't loaded, so the Steam install path is unknown.</summary>
    public class SteamLibraryNotFoundException : Exception
    {
        public SteamLibraryNotFoundException(string message) : base(message)
        {
        }
    }

    /// <summary>Playnite's Steam library plugin has no linked Steam account.</summary>
    public class SteamAccountNotLinkedException : Exception
    {
        public SteamAccountNotLinkedException(string message) : base(message)
        {
        }
    }

    /// <summary>The linked account's collections file or its Favourites entry is missing.</summary>
    public class FavouritesNotFoundException : Exception
    {
        public FavouritesNotFoundException(string message) : base(message)
        {
        }
    }
}

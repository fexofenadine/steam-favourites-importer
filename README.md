# Steam Favourites Importer for Playnite

Marks your Steam **Favourites** as favourites in Playnite.

- Reads only the Favourites collection of the Steam account connected in Playnite's
  [Steam library plugin](https://playnite.link/addons.html#SteamLibrary_Builtin).
- **Only adds.** A game you've favourited in Playnite is never un-favourited, even if it
  isn't a Steam favourite. Categories and other fields are never touched.
- Shows the list of games it will change and asks before changing anything.

## Usage

- Main menu → *Extensions* → *Steam Favourites Importer* → **Import Steam favourites**
- Or right-click Steam games → *Steam Favourites Importer* → **Import Steam favourites for selected games**
- Optional (Settings → Add-ons → Steam Favourites Importer): import automatically after each
  library update. Off by default.

Steam must be installed on the same PC, and the Steam library plugin must have an account connected.

## How it works

Steam stores collections locally in
`<Steam>\userdata\<account id>\config\cloudstorage\cloud-storage-namespace-1.json`.
The built-in Favourites collection is the entry with key `user-collections.favorite`.

## Maintainer notes

The Playnite add-on database is not accepting submissions yet. A new submission portal is planned
for Playnite 11, with a Playnite 10 backport. To find out when it opens, watch:

- Playnite releases: <https://github.com/JosefNemec/Playnite/releases.atom>
- Add-on database commits (the "submissions on hold" notice lives in its README):
  <https://github.com/JosefNemec/PlayniteAddonDatabase/commits/master.atom>

The draft database entry is in [`Manifests/addon-database-entry.yaml`](Manifests/addon-database-entry.yaml).

## Credits and licence

Based on [Steam Collection Importer](https://github.com/Yalgrin/playnite-steam-collection-importer-plugin)
by [Yalgrin](https://github.com/Yalgrin), starting from commit `2807bc9` (version 0.2.0).
This is a modified version: it imports only the Favourites collection, sets Playnite's
Favourite flag instead of categories, reads only the connected account, and removes the
Steam Family Group integration. Modified files say so in their headers.

Licensed under the GNU Lesser General Public License v2.1, see [LICENSE](LICENSE).

[Playnite](https://playnite.link/) by [JosefNemec](https://github.com/JosefNemec).

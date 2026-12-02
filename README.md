# GDF Config Import

Editor-time pipeline that imports CSV or Google Sheets data into `com.gdf.config-repository` targets.

Package name: `com.gdf.config-import`
Assembly name: `GDF.ConfigImport.Editor`

## Features

- `ConfigImporter` ScriptableObject with a pluggable data source and a list of `(sheet name -> target repository)` entries. One asset covers one spreadsheet.
- All or nothing: every sheet is read and checked first; repositories are written only when the run has no errors. A broken sheet never empties or half-updates a repository, and the asset files stay untouched.
- The sheet is the source of truth for which rows exist. A field without a column keeps its previous value; an empty
  string cell is an empty string; an empty number, bool or enum cell fails the import unless the field has
  `[OptionalCell]`, so a wiped number never turns into a silent 0. `[ValueRange(min, max)]` rejects numbers outside
  their range.
- Headers match fields ignoring case, `_`, `-` and spaces: `sell_price` fills `_sellPrice`. A column or a row that
  starts with `#` is a note. A column that matches no field, two columns for one field, duplicate keys, undefined enum
  values, malformed CSV and two sheets filling one repository are errors. Private `[SerializeField]` fields of base
  classes are imported; keys and headers are trimmed. Every error names its cell: `Items / items!C12`.
- Typed IDs (`ConfigId<TSelf>` from `com.gdf.config-repository`): keys follow a format (snake_case by default), and
  every ID field or ID list must point to an existing key of its catalog, in this import or in a repository of the
  project.
- Saves stay safe: renamed and removed IDs go to a `_tombstones` tab and are baked into the repository for
  `Resolve`. A released ID (recorded in the importer's snapshot before a public build) that leaves its sheet without a
  tombstone fails the import; before a release it is a warning.
- Game rules: a repository overrides `EditorValidateImport` to check rows against other sheets (any error stops the
  import) and `EditorApplyImport` to store data of its own after the write.
- Check without writing, a report of added, changed and removed keys per repository, and no write for a repository
  that does not change, so a re-import without edits leaves git clean.
- Writes into any `ConfigRepository<TKey, TConfig>` through the non-generic `IConfigImportTarget` bridge.
- Data sources: `GoogleSheetsDataSource` (Google Sheets API with an API key, for sheets shared by link), `GoogleSheetsOAuthDataSource` (OAuth 2.0 with PKCE, for private sheets), `LocalCsvDataSource` (one CSV `TextAsset` per sheet name). Tabs are chosen by name; an unknown tab is an error, never another tab.
- Configs receive raw cell values (`0.5`, not `50%`), so numbers do not depend on how a column is formatted.
- Secrets stay out of assets: the API key and the OAuth client secret live in this machine's EditorPrefs (entered on the data source inspector) or in environment variables for CI.
- Converters (`ConfigValueConverter` ScriptableObjects) for non-primitive types: `ColorConverter`, `SpriteConverter` (finds sprites sliced from a texture), `AssetReferenceConverter` (creates the field's own reference type, finds assets inside addressable folders), `ListConverter`.
- Inspector buttons `Check`, `Reload`, `Open in browser`, `Snapshot released IDs`; menu `Tools/GDF/Reload All Configs`,
  `Check All Configs`, `Snapshot Released Config IDs`; batch-mode CLI that exits with 1 on any error.

## Requirements

- Unity `6000.0+`
- `com.gdf.config-repository >= 3.0.0`
- `com.unity.addressables` (for `AssetReferenceConverter`) and `com.unity.nuget.newtonsoft-json` (Google Sheets replies), both declared as dependencies

## Installation (UPM via Git)

Add the package and its git-hosted dependencies to `Packages/manifest.json`. Package Manager reads only version
numbers from a package's own `dependencies`, so it cannot fetch git-hosted ones by itself; skip lines the project
already has:

```json
"com.gdf.config-import": "https://github.com/AlexPyriel/ConfigImport.git#v3.0.1",
"com.gdf.config-repository": "https://github.com/AlexPyriel/ConfigRepository.git#v2.0.2"
```

`AYellowpaper.SerializedCollections` is required as well: see the `com.gdf.config-repository` README.

For development tracking (not recommended for production), use `#main` instead of a tag.

You can also install it from Unity Package Manager:

- `Window -> Package Manager -> + -> Add package from git URL...`
- `https://github.com/AlexPyriel/ConfigImport.git#v3.0.1`

## Usage

### 1. Create a `ConfigImporter` asset

`Create -> GDF -> Config Importer`. Assign a `Data Source` and add one `Sheet Entry` per repository you want to populate:

- `Sheet Name` — the tab name in the spreadsheet, or the name listed on a `LocalCsvDataSource`.
- `Target` — any `ConfigRepository<TKey, TConfig>` asset. One repository takes rows from one sheet only.
- `Key Column Name` — the column that becomes `TKey`. Defaults to `Id`.
- `Id Pattern` — the format of typed ID keys; snake_case (`^[a-z0-9][a-z0-9_]{0,63}$`) when left as is.
- `Tombstones Sheet` — the tab with renamed and removed IDs; empty until the spreadsheet has one.

The header row names the fields: a column `Hp` fills the field `Hp`, a column `_displayName` fills a private
`[SerializeField] string _displayName`. Click `Reload` in the inspector to import; on any error nothing is written
and every problem is logged with its sheet and row.

### 2. Choose a data source

- `GoogleSheetsDataSource` — sheets shared with `Anyone with the link - Viewer`. Set the spreadsheet id, enable the
  Google Sheets API in a Google Cloud project, create an API key (`APIs & Services -> Credentials`) and enter it on the
  data source inspector, or set `GDF_GOOGLE_SHEETS_API_KEY` on CI.
- `GoogleSheetsOAuthDataSource` — private sheets. Set the spreadsheet id and the OAuth client id (Desktop app type).
  Enter the client secret on the inspector, or set `GDF_GOOGLE_OAUTH_CLIENT_SECRET`, when the client has one. The
  first import opens the browser to sign in (PKCE, loopback redirect on `127.0.0.1`); the refresh token stays in
  EditorPrefs for this machine. Batch mode never opens a browser, so sign in once from the editor before running CI.
- `LocalCsvDataSource` — list a UTF-8 CSV `TextAsset` for each sheet name.

### 3. Add value converters for complex types

If a column holds a `Color`, `Sprite`, `AssetReference` (any subtype) or a `List<T>`, add the matching converter
asset (`Create -> GDF -> Config Import -> Converter -> ...`) to the importer. Converters are matched to field types
automatically.

- Colours: `#RRGGBB`, `#RRGGBBAA`, `r,g,b[,a]` in `0..1`, or `0..255` channels; an alpha of `1` or less is read as
  `0..1`, so `255,0,0,1` is opaque red.
- Lists: `;`-separated; an empty element is an empty string in a string list and an error in other lists.

### 4. CI / headless rebuild

```bash
unity -batchmode -quit -executeMethod GDF.ConfigImport.Editor.Cli.ReloadAll
```

Every importer in the project runs as one import. The process exits with `0` only when it succeeded; no importers,
any error, or a repository filled by two sheets exits with `1` and writes nothing.

`GDF.ConfigImport.Editor.Cli.CheckAll` runs every check without writing (for pull requests);
`GDF.ConfigImport.Editor.Cli.SnapshotReleasedIds` records the released IDs (for a release pipeline).

### 5. Keeping saves safe

1. Key catalogs that saves refer to by typed IDs (`ItemRepository : ConfigRepository<ItemId, ItemConfig>`); fields of
   type `ItemId` or `List<ItemId>` are checked against the catalog.
2. Before every public build, press `Snapshot released IDs` (or run the CLI): it adds the current IDs to
   `<Importer>.released-ids.txt` next to the importer. Commit the file.
3. To rename or remove a released ID, add a row to the tombstones tab:

   | old_id | catalog | kind | target |
   |---|---|---|---|
   | sword | ItemId | alias | iron_sword |
   | lamp | ItemId | removed | |

   Chains (`a → b → c`) collapse to the final ID. Extra columns, such as what a player gets for a removed item, are
   read by the repository's own check.
4. On load, the game resolves saved IDs with `ItemRepository.Resolve`.

```csharp
public sealed class ItemRepository : ConfigRepository<ItemId, ItemConfig>
{
#if UNITY_EDITOR
    protected override void EditorValidateImport(IConfigImportBatch batch, IConfigImportIssues issues)
    {
        foreach (IConfigImportTombstone tombstone in batch.Tombstones)
        {
            if (tombstone.Catalog != nameof(ItemId) || !tombstone.IsRemoved)
                continue;

            if (!batch.Contains(new ItemId(tombstone.Cell("replace_with"))))
                issues.AddError(tombstone.AddressOf("replace_with"), "a removed item needs an existing replacement");
        }
    }
#endif
}
```

## Upgrading from 3.x

- Requires `com.gdf.config-repository` 3.0.0.
- Headers are compared without case, `_` and `-`: two headers that now name one field are an error.
- An empty number, bool or enum cell fails: fill it, or mark the field `[OptionalCell]`.
- `Allow Empty` is gone: a header-only sheet removes the rows, under the removal rules (a warning for string, number
  and enum keys; tombstones and the snapshot for typed IDs).
- `ReflectionFieldMapper.PopulateFields` and `BuildFieldMap` take an optional address source; errors name cells.

## Upgrading from 1.x

- Custom data sources implement `TryFetch(sheetName, values, out rows, out error)` instead of `Fetch`.
- `LocalCsvDataSource` lists one file per sheet name; set the list again on existing assets.
- `GoogleSheetsDataSource` needs an API key; `GoogleSheetsOAuthDataSource` no longer keeps the client secret in the
  asset: enter it again on the inspector.
- Columns that match no field fail the import: rename them or prefix them with `#`.

## Assembly Definition Notes

`GDF.ConfigImport.Editor` is an editor-only assembly. There is no runtime assembly — importers write ScriptableObject data on disk; the game reads it through `com.gdf.config-repository` at runtime as usual.

## License

MIT. See `LICENSE.md`.

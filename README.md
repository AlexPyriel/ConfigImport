# GDF Config Import

Editor-time pipeline that imports CSV or Google Sheets data into `com.gdf.config-repository` targets.

Package name: `com.gdf.config-import`
Assembly names: `GDF.ConfigImport` (attributes), `GDF.ConfigImport.Editor`

## Features

- `ConfigImporter` ScriptableObject with a pluggable data source and a list of `(sheet name -> target asset)` entries.
  One asset covers one spreadsheet. A target is a repository (rows by key), a `ConfigTable<TRow>` (rows in sheet
  order) or a `ConfigSettings<TSettings>` (exactly one row).
- All or nothing: every sheet is read and checked first; repositories are written only when the run has no errors. A broken sheet never empties or half-updates a repository, and the asset files stay untouched.
- The sheet is the source of truth for which rows exist. Every serialized field has a column: a field without one
  fails the import, unless it is filled in the inspector and marked `[ManualField]`, whose value an import keeps. An
  empty string cell is an empty string; an empty number, bool or enum cell fails the import unless the field has
  `[OptionalCell]`, so a wiped number never turns into a silent 0. `[ValueRange(min, max)]` rejects numbers outside
  their range, compared in the field's type.
- Headers match fields ignoring case, `_`, `-` and spaces: `sell_price` fills `_sellPrice`. A column or a row that
  starts with `#` or `_` is a note or a service column, never data. A column that matches no field, two columns for one field, duplicate keys, undefined enum
  values, malformed CSV and two sheets filling one repository are errors. Private `[SerializeField]` fields of base
  classes are imported; keys and headers are trimmed. Every error names its cell: `Items / items!C12`.
- Typed IDs (`ConfigId<TSelf>` from `com.gdf.config-repository`): keys follow a format (snake_case by default), and
  every ID field, list or array must point to an existing key of its catalog, in this import or in a repository of the
  project. One ID is defined by one sheet: the same ID in two sheets of one catalog is an error.
- Saves stay safe: renamed and removed IDs go to a `_tombstones` tab and are baked into the repository for
  `Resolve`. A released ID (recorded in the importer's snapshot before a public build) that leaves its sheet without a
  tombstone fails the import; before a release it is a warning.
- Game rules: a `ConfigImportCheck<TAsset>` in an editor assembly of the game checks an asset's rows against other
  sheets before the write (any error stops the import) and stores data of its own after it. Other sheets are read
  typed with `TryGetConfigs<TConfig>`, from the run or, outside it, from the project's asset.
- Check without writing, a report of added, changed and removed keys per repository, and no write for a repository
  that does not change, so a re-import without edits leaves git clean.
- Writes through the editor-only bridges of `com.gdf.config-repository` (`IConfigImportTarget`,
  `IConfigRowsImportTarget`). Import and check refuse to run in Play Mode or while another run is going.
- Data sources: `GoogleSheetsDataSource` (Google Sheets API with an API key, for sheets shared by link) and
  `LocalCsvDataSource` (one CSV `TextAsset` per sheet name). Tabs are chosen by name; an unknown tab is an error, never
  another tab.
- Configs receive raw cell values (`0.5`, not `50%`), so numbers do not depend on how a column is formatted.
- Secrets stay out of assets and URLs: the API key lives in this machine's EditorPrefs (entered on the data source
  inspector) or in an environment variable for CI, travels in a request header and is masked in errors (`AIza…wxyz`).
- Lists and arrays (`List<T>`, `T[]`) are read inline, `;`-separated, with no converter.
- Converters (`ConfigValueConverter` ScriptableObjects) for non-primitive types: `ColorConverter`, `SpriteConverter` (finds sprites sliced from a texture), `AssetReferenceConverter` (creates the field's own reference type, finds assets inside addressable folders).
- Inspector buttons `Check`, `Reload`, `Open in browser`, `Snapshot released IDs`; menu `Tools/GDF/Reload All Configs`,
  `Check All Configs`, `Snapshot Released Config IDs`; batch-mode CLI that exits with 1 on any error.

## Requirements

- Unity `6000.0+`
- `com.gdf.config-repository >= 4.0.0`
- `com.unity.addressables` (for `AssetReferenceConverter`) and `com.unity.nuget.newtonsoft-json` (Google Sheets replies), both declared as dependencies

## Installation (UPM via Git)

Add the package and its git-hosted dependencies to `Packages/manifest.json`. Package Manager reads only version
numbers from a package's own `dependencies`, so it cannot fetch git-hosted ones by itself; skip lines the project
already has:

```json
"com.gdf.config-import": "https://github.com/AlexPyriel/ConfigImport.git#v5.0.0",
"com.gdf.config-repository": "https://github.com/AlexPyriel/ConfigRepository.git#v4.0.0"
```

`AYellowpaper.SerializedCollections` is required as well: see the `com.gdf.config-repository` README.

An assembly whose configs use `[OptionalCell]`, `[ValueRange]`, `[ManualField]` or `[RowCount]` references
`GDF.ConfigImport`. The attributes are compiled out of player builds.

For development tracking (not recommended for production), use `#main` instead of a tag.

You can also install it from Unity Package Manager:

- `Window -> Package Manager -> + -> Add package from git URL...`
- `https://github.com/AlexPyriel/ConfigImport.git#v5.0.0`

## Usage

### 1. Create a `ConfigImporter` asset

`Create -> GDF -> Config Importer`. Assign a `Data Source` and add one `Sheet Entry` per repository you want to populate:

- `Sheet Name` — the tab name in the spreadsheet, or the name listed on a `LocalCsvDataSource`.
- `Target` — a `ConfigRepository<TKey, TConfig>`, `ConfigTable<TRow>` or `ConfigSettings<TSettings>` asset. One asset
  takes rows from one sheet only.
- `Key Column Name` — the column that becomes `TKey`, for a repository only. Defaults to `Id`.
- `Id Pattern` — the format of typed ID keys; snake_case (`^[a-z0-9][a-z0-9_]{0,63}$`) when left as is.
- `Tombstones Sheet` — the tab with renamed and removed IDs; empty until the spreadsheet has one.

The header row names the fields: a column `Hp` fills the field `Hp`, a column `displayName` fills a private
`[SerializeField] string _displayName`. Every serialized field needs a column; mark fields filled in the inspector
`[ManualField]` (repositories and settings only). Click `Reload` in the inspector to import; on any error nothing is written
and every problem is logged with its sheet and row.

### 2. Choose a data source

- `GoogleSheetsDataSource` — sheets shared with `Anyone with the link - Viewer`. Set the spreadsheet id, enable the
  Google Sheets API in a Google Cloud project, create an API key (`APIs & Services -> Credentials`) and enter it on the
  data source inspector, or set `GDF_GOOGLE_SHEETS_API_KEY` on CI.
- `LocalCsvDataSource` — list a UTF-8 CSV `TextAsset` for each sheet name.

### 3. Add value converters for complex types

If a column holds a `Color`, `Sprite` or `AssetReference` (any subtype), add the matching converter
asset (`Create -> GDF -> Config Import -> Converter -> ...`) to the importer. Converters are matched to field types
automatically.

- Colours: `#RRGGBB`, `#RRGGBBAA`, `r,g,b[,a]` in `0..1`, or `0..255` channels; an alpha of `1` or less is read as
  `0..1`, so `255,0,0,1` is opaque red.
- Lists and arrays need no converter: `;`-separated numbers, enums, typed IDs or converter types; an empty element is
  an empty string in a string list and an error in other lists.

### 4. Sheets without keys

A sheet whose rows have no ID of their own fills a `ConfigTable<TRow>`; a sheet of one row fills a
`ConfigSettings<TSettings>`. Typed IDs in the rows are checked against their catalog as usual:

```csharp
[Serializable]
public sealed class WeaponRow
{
    public ItemId Item;
    public float Rate;
}

[RowCount(1, 50)]
public sealed class WeaponsTable : ConfigTable<WeaponRow> { }
```

A rule such as "one row per item" is the game's own check (see below).

### 5. CI / headless rebuild

```bash
unity -batchmode -quit -executeMethod GDF.ConfigImport.Editor.Cli.ReloadAll
```

Every importer in the project runs as one import. The process exits with `0` only when it succeeded; no importers,
any error, or a repository filled by two sheets exits with `1` and writes nothing.

`GDF.ConfigImport.Editor.Cli.CheckAll` runs every check without writing (for pull requests);
`GDF.ConfigImport.Editor.Cli.SnapshotReleasedIds` records the released IDs (for a release pipeline).

### 6. Keeping saves safe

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
   read by the game's own check.
4. On load, the game resolves saved IDs with `ItemRepository.Resolve`.

The check lives in an editor assembly of the game; the importer finds it by its asset type:

```csharp
sealed class ItemsImportCheck : ConfigImportCheck<ItemRepository>
{
    protected override void Validate(ItemRepository asset, IConfigImportBatch batch, IConfigImportIssues issues)
    {
        foreach (IConfigImportTombstone tombstone in batch.Tombstones)
        {
            if (tombstone.Catalog != nameof(ItemId) || !tombstone.IsRemoved)
                continue;

            if (!batch.Contains(new ItemId(tombstone.Cell("replace_with"))))
                issues.AddError(tombstone.AddressOf("replace_with"), "a removed item needs an existing replacement");
        }
    }
}
```

## Upgrading from 4.x

- Requires `com.gdf.config-repository` 4.0.0.
- A field without a column fails: add the column, or mark the field `[ManualField]` when it is filled in the inspector.
- Headers that start with `_` are service columns now: rename `_displayName` to `displayName`.
- `[OptionalCell]` and `[ValueRange]` live in `GDF.ConfigImport`: add `using GDF.ConfigImport;` and a reference to the
  `GDF.ConfigImport` assembly in the configs' asmdef.
- Move `EditorValidateImport` / `EditorApplyImport` overrides into a `ConfigImportCheck<TRepository>` in an editor
  assembly; `IConfigImportSheet.Repository` is `Asset`.
- `GoogleSheetsOAuthDataSource` is gone: share the sheet by link and use `GoogleSheetsDataSource` with an API key.
- Delete `ListConverter` assets: lists are read without them.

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

- `GDF.ConfigImport` holds only the cell attributes (`[OptionalCell]`, `[ValueRange]`, `[ManualField]`,
  `[RowCount]`). It has no engine references, and the attributes are `[Conditional("UNITY_EDITOR")]`, so player builds
  carry none of them.
- `GDF.ConfigImport.Editor` is an editor-only assembly: importers write ScriptableObject data on disk; the game reads it
  through `com.gdf.config-repository` at runtime as usual.

## License

MIT. See `LICENSE.md`.

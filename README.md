# GDF Config Import

Editor-time pipeline that imports CSV or Google Sheets data into `com.gdf.config-repository` targets.

Package name: `com.gdf.config-import`
Assembly name: `GDF.ConfigImport.Editor`

## Features

- `ConfigImporter` ScriptableObject with a pluggable data source and a list of `(sheet name -> target repository)` entries. One asset covers one spreadsheet.
- All or nothing: every sheet is read and checked first; repositories are written only when the run has no errors. A broken sheet never empties or half-updates a repository, and the asset files stay untouched.
- The sheet is the source of truth for which rows exist. A field without a column keeps its previous value; an empty cell takes the field's default (its initializer); an empty string cell is an empty string.
- Strict mapping: a column that matches no serialized field is an error (start a header with `#` for a note column); private `[SerializeField]` fields of base classes are imported; keys and headers are trimmed; duplicate keys, undefined enum values, malformed CSV and two sheets filling one repository are errors.
- Writes into any `ConfigRepository<TKey, TConfig>` through the non-generic `IConfigImportTarget` bridge.
- Data sources: `GoogleSheetsDataSource` (Google Sheets API with an API key, for sheets shared by link), `GoogleSheetsOAuthDataSource` (OAuth 2.0 with PKCE, for private sheets), `LocalCsvDataSource` (one CSV `TextAsset` per sheet name). Tabs are chosen by name; an unknown tab is an error, never another tab.
- Configs receive raw cell values (`0.5`, not `50%`), so numbers do not depend on how a column is formatted.
- Secrets stay out of assets: the API key and the OAuth client secret live in this machine's EditorPrefs (entered on the data source inspector) or in environment variables for CI.
- Converters (`ConfigValueConverter` ScriptableObjects) for non-primitive types: `ColorConverter`, `SpriteConverter` (finds sprites sliced from a texture), `AssetReferenceConverter` (creates the field's own reference type, finds assets inside addressable folders), `ListConverter`.
- Inspector buttons `Reload` and `Open in browser`; menu `Tools/GDF/Reload All Configs`; a batch-mode CLI that exits with 1 on any error.

## Requirements

- Unity `6000.0+`
- `com.gdf.config-repository >= 1.2.0`
- `com.unity.addressables` (for `AssetReferenceConverter`) and `com.unity.nuget.newtonsoft-json` (Google Sheets replies), both declared as dependencies

## Installation (UPM via Git)

Add the package and its git-hosted dependencies to `Packages/manifest.json`. Package Manager reads only version
numbers from a package's own `dependencies`, so it cannot fetch git-hosted ones by itself; skip lines the project
already has:

```json
"com.gdf.config-import": "https://github.com/AlexPyriel/ConfigImport.git#v2.0.0",
"com.gdf.config-repository": "https://github.com/AlexPyriel/ConfigRepository.git#v1.2.0"
```

`AYellowpaper.SerializedCollections` is required as well: see the `com.gdf.config-repository` README.

For development tracking (not recommended for production), use `#main` instead of a tag.

You can also install it from Unity Package Manager:

- `Window -> Package Manager -> + -> Add package from git URL...`
- `https://github.com/AlexPyriel/ConfigImport.git#v2.0.0`

## Usage

### 1. Create a `ConfigImporter` asset

`Create -> GDF -> Config Importer`. Assign a `Data Source` and add one `Sheet Entry` per repository you want to populate:

- `Sheet Name` — the tab name in the spreadsheet, or the name listed on a `LocalCsvDataSource`.
- `Target` — any `ConfigRepository<TKey, TConfig>` asset. One repository takes rows from one sheet only.
- `Key Column Name` — the column that becomes `TKey`. Defaults to `Id`.
- `Allow Empty` — lets a sheet with only a header clear the repository. Off by default.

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

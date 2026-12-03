# Changelog

## [5.0.0] - 2026-12-03

Breaking release: every field has a column or is filled in the inspector, tables and settings are import targets,
game checks move into editor classes, lists and arrays need no converter, and the OAuth data source is gone.

### Added

- Tables and settings: a sheet can fill a `ConfigTable<TRow>` (rows in sheet order, optional `[RowCount(min, max)]`)
  or a `ConfigSettings<TSettings>` (exactly one row) from `com.gdf.config-repository` 4.0.0.
- `[ManualField]`: a field filled in the inspector; the sheet has no column for it and an import keeps its value.
  Not allowed in table rows.
- `ConfigImportCheck<TAsset>`: a game's own rules for one kind of asset, in an editor assembly of the game;
  `Validate` before the write, `Apply` after it. Found automatically.
- `IConfigImportBatch.TryGetConfigs<TConfig>`: typed rows of another sheet, from the run or, outside it, from the asset.
- `IConfigImportSheet.AddressOf(int entry, string column)` for tables and settings.
- Lists and arrays (`List<T>`, `T[]`) of numbers, enums, typed IDs and converter types are read inline, `;`-separated.
- The same typed ID in two sheets that define it is an error.
- Import and check refuse to run in Play Mode or while another run is going.

### Changed (breaking)

- A serialized field without a column fails the import, instead of keeping its previous value; mark inspector-filled
  fields `[ManualField]`.
- A column or row starting with `_` is a service column or row, like `#`. A header `_displayName` no longer fills
  `_displayName`; write `displayName`.
- `[ValueRange]` compares in the field's type: a `float` equal to the range end is inside.
- `[OptionalCell]` and `[ValueRange]` move here from `com.gdf.config-repository`, into the runtime assembly
  `GDF.ConfigImport` (attributes only, not in player builds). Config assemblies reference `GDF.ConfigImport`.
- `IConfigImportBatch`, `IConfigImportSheet`, `IConfigImportTombstone` and `IConfigImportIssues` move here (namespace
  `GDF.ConfigImport`); `IConfigImportSheet.Repository` becomes `Asset`. For an alias chain ending in a removal,
  `IConfigImportTombstone.Cell` reads the final removed row.
- `GoogleSheetsDataSource` sends the API key in the `X-goog-api-key` header, never in the URL, and masks it in errors.
- Requires `com.gdf.config-repository` 4.0.0.

### Removed

- `GoogleSheetsOAuthDataSource` and its sign-in (PKCE, loopback, refresh tokens, client secret).
- `ListConverter`: lists are read inline.
- `EditorValidateImport` / `EditorApplyImport` on repositories: use `ConfigImportCheck<TAsset>`.

## [4.0.0] - 2026-12-02

Breaking release: typed ID catalogs with reference checks, tombstones and released IDs that keep saves safe, game
checks before the write, a check that writes nothing, and cell addresses in every error.

### Added

- Typed ID keys, fields and lists (`ConfigId<TSelf>`): key format (`Id Pattern`), references checked against every
  repository of the ID type in the run or the project.
- `Tombstones Sheet`: renamed and removed IDs, with chains collapsed, baked into the repositories for `Resolve`;
  extra columns reach repository checks.
- Released IDs snapshot (`<Importer>.released-ids.txt`, `SnapshotReleasedIds`): a released ID that leaves its sheet
  without a tombstone fails the import; earlier it is a warning.
- Repository checks: `EditorValidateImport` before the write, `EditorApplyImport` after it.
- `CheckAll` / `ConfigImporter.Check`: every check and the change report, nothing written. `ImportResult` gains
  `DryRun`, `Warnings` and `Changes` (`RepositoryChanges` per repository).
- `[ValueRange]` and `[OptionalCell]` support; `#` note rows; inspector buttons, menu items and CLI methods for check
  and snapshot.

### Changed (breaking)

- Requires `com.gdf.config-repository` 3.0.0.
- Headers match fields ignoring case, `_`, `-` and spaces; two headers for one field are an error.
- An empty number, bool or enum cell is an error unless the field has `[OptionalCell]`.
- Errors name their cell (`Items / items!C12`); `ReflectionFieldMapper.BuildFieldMap` and `PopulateFields` take an
  optional label or address source.
- A repository the run does not change is not written; rows that leave a sheet with string, number or enum keys are
  reported as warnings.

### Removed

- `SheetEntry.AllowEmpty`: a header-only sheet goes through the removal rules.

## [3.0.1] - 2026-11-30

Patch release: the 3.0.0 changelog section opens with its summary. No code changes.

### Changed

- The 3.0.0 section of this changelog starts with a one-line summary of that release.
- README install examples point to the patch tags.

## [3.0.0] - 2026-11-30

Breaking release: requires `com.gdf.config-repository` 2.0.0 with its `GDF.ConfigRepository` namespace; the ConfigImport
API does not change.

### Changed (breaking)

- Requires `com.gdf.config-repository` 2.0.0, whose namespace is `GDF.ConfigRepository`. The package's own API does
  not change.

## [2.0.0] - 2026-11-29

Breaking release: new data source contract, Google Sheets API instead of the `gviz` endpoint, and strict all-or-nothing
imports.

### Changed

- `IDataSource.TryFetch(sheetName, ECellValues, out rows, out error)` replaces `Fetch`; sources return rows.
- `GoogleSheetsDataSource` reads through the Google Sheets API with an API key kept outside the asset
  (`GDF_GOOGLE_SHEETS_API_KEY` or EditorPrefs); configs get raw cell values.
- `GoogleSheetsOAuthDataSource` signs in with PKCE on `127.0.0.1`; the client secret is kept outside the asset
  (`GDF_GOOGLE_OAUTH_CLIENT_SECRET` or EditorPrefs) and is optional.
- `LocalCsvDataSource` maps each sheet name to its own CSV file.
- `CsvParser.TryParse` replaces `Parse` and reports malformed input.
- `ReflectionFieldMapper.BuildFieldMap` and `PopulateFields` take error lists and default values.
- `ConfigImportRunner` runs importers; the menu and CLI use it.
- `SheetEntry.AllowEmpty`.
- Depends on `com.gdf.config-repository >= 1.2.0`, `com.unity.addressables` and `com.unity.nuget.newtonsoft-json`;
  no longer depends on `com.gdf.addressable-asset-loader`.

### Fixed

- A failed import no longer clears or partly rewrites repositories; asset files stay untouched.
- An unknown tab is an error instead of silently returning the first tab.
- Errors (empty sheet, missing key column, bad key, no importers) fail the run and the CLI exit code.
- Typed `AssetReference` fields no longer crash the import; a converter or cell exception is a cell error.
- Formatted values (percentages, thousands separators, merged headers) no longer reach configs.
- Unknown columns, base-class private fields and fields without columns are handled instead of silently zeroed.
- An empty cell keeps the field initializer.
- Duplicate keys are an error.
- An unclosed quote or a row wider than the header is an error with its line number.
- Each local CSV sheet reads its own file.
- Being offline no longer deletes the OAuth sign-in; batch mode no longer waits for a browser.
- A silent connection no longer freezes the editor during sign-in.
- Sprites sliced from a texture are found.
- Undefined enum numbers (`999`) are rejected; flags accept combinations of defined bits.
- Spaces around keys and headers are trimmed.
- An empty list element no longer shifts the elements after it.
- The client secret and API key no longer live in assets.
- Two sheets filling one repository are an error.
- HTTP replies are decoded as UTF-8 explicitly.
- Google requests go through `UnityWebRequest`, which falls back to IPv4: on a network with broken IPv6 the old
  `HttpWebRequest` path timed out on every sheet.
- `255,0,0,1` is opaque.
- Assets inside addressable folders are found.

## [1.0.0] - 2026-11-01

Initial public release.

- `ConfigImporter` ScriptableObject: holds a data source + a list of `(sheetName, target, keyColumnName)` entries. One asset = one spreadsheet / data set, N targets.
- Writes directly into any `ConfigRepository<TKey, TConfig>` through the `IConfigImportTarget` bridge (requires `com.gdf.config-repository >= 1.1.0`).
- Pluggable `IDataSource`: `GoogleSheetsDataSource` (public `gviz/csv` endpoint), `GoogleSheetsOAuthDataSource` (OAuth2 Installed-App flow with token persistence in `EditorPrefs`), `LocalCsvDataSource` (`TextAsset` in the project).
- RFC 4180 CSV parser (quoted fields, embedded commas, multi-line cells, escaped quotes).
- Reflection-based column -> field mapping; column header must match the field name.
- Pluggable `ConfigValueConverter` ScriptableObjects for complex types. Ships with: `ColorConverter` (HEX / `R,G,B` / `R,G,B,A`), `SpriteConverter` (`AssetDatabase.FindAssets`), `AssetReferenceConverter` (Addressables by address), `ListConverter` (`;`-separated primitives).
- Inspector buttons: `Reload` (one spreadsheet) and `Open in browser` (opens the data source URL in the default browser).
- `Tools/GDF/Reload All Configs` menu runs every `ConfigImporter` asset in the project.
- Static CLI entry point `GDF.ConfigImport.Editor.Cli.ReloadAll` for `unity -batchmode -executeMethod`.
- Structured `ImportResult` (`Success`, `RowsImported`, `Skipped`, `Errors`) returned by every reload call.
- EditMode tests: CSV parser (RFC 4180 edge cases), field mapper, each default converter, and an end-to-end `LocalCsvDataSource` fixture.

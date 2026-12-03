using System;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// A game's own rules for one kind of asset, checked on every import that fills it: rows against other sheets, one
    /// row per item, the extra columns of the tombstones. Declare a sealed subclass with a public parameterless
    /// constructor in an editor assembly of the game; the importer finds it by itself.
    /// </summary>
    /// <example>
    /// <code>
    /// sealed class WeaponsImportCheck : ConfigImportCheck&lt;WeaponsTable&gt;
    /// {
    ///     protected override void Validate(WeaponsTable asset, IConfigImportBatch batch, IConfigImportIssues issues) { … }
    /// }
    /// </code>
    /// </example>
    /// <typeparam name="TAsset">Repository, table or settings type the check belongs to.</typeparam>
    public abstract class ConfigImportCheck<TAsset> : IConfigImportCheck
        where TAsset : ScriptableObject
    {
        Type IConfigImportCheck.AssetType => typeof(TAsset);

        /// <summary>
        /// Checks an asset of the run before anything is written. Report problems with their cell addresses; any error
        /// stops the whole import.
        /// </summary>
        /// <param name="asset">Asset the run fills.</param>
        /// <param name="batch">Everything the run will write.</param>
        /// <param name="issues">Receives the problems.</param>
        protected virtual void Validate(TAsset asset, IConfigImportBatch batch, IConfigImportIssues issues)
        {
        }

        /// <summary>
        /// Stores data of the game's own after the run wrote the asset, for example what a player gets for a removed
        /// item, read from the extra columns of the tombstones. Called only when the whole import succeeded.
        /// </summary>
        /// <param name="asset">Asset the run filled.</param>
        /// <param name="batch">Everything the run wrote.</param>
        protected virtual void Apply(TAsset asset, IConfigImportBatch batch)
        {
        }

        void IConfigImportCheck.Validate(ScriptableObject asset, IConfigImportBatch batch, IConfigImportIssues issues)
        {
            Validate((TAsset)asset, batch, issues);
        }

        void IConfigImportCheck.Apply(ScriptableObject asset, IConfigImportBatch batch)
        {
            Apply((TAsset)asset, batch);
        }
    }
}

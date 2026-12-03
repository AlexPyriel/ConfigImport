using System;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>Non-generic face of <see cref="ConfigImportCheck{TAsset}"/>, so the runner can call any check.</summary>
    internal interface IConfigImportCheck
    {
        /// <summary>Type of the assets the check belongs to.</summary>
        public Type AssetType { get; }

        /// <summary>Runs the check of one asset before anything is written.</summary>
        public void Validate(ScriptableObject asset, IConfigImportBatch batch, IConfigImportIssues issues);

        /// <summary>Lets the check store data of its own after the run wrote the asset.</summary>
        public void Apply(ScriptableObject asset, IConfigImportBatch batch);
    }
}

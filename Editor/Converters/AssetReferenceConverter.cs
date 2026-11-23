using System;
using System.Collections.Generic;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Converts a cell holding an Addressables address into an <see cref="AssetReference"/> of the field's own type
    /// (<see cref="AssetReferenceGameObject"/>, <see cref="AssetReferenceSprite"/>, …). Addresses of assets inside an
    /// addressable folder (<c>folder/sub/asset.prefab</c>) are found too. Unknown addresses are a conversion error.
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Converter/Asset Reference", fileName = "AssetReferenceConverter", order = 2)]
    public sealed class AssetReferenceConverter : ConfigValueConverter
    {
        /// <inheritdoc />
        public override Type TargetType => typeof(AssetReference);

        /// <inheritdoc />
        public override bool TryConvert(Type fieldType, string raw, out object result, out string error)
        {
            result = null;
            error = null;
            Type referenceType = fieldType ?? typeof(AssetReference);
            if (!typeof(AssetReference).IsAssignableFrom(referenceType))
            {
                error = $"AssetReferenceConverter expects an AssetReference field, got {referenceType.Name}.";
                return false;
            }

            string address = raw?.Trim();
            if (string.IsNullOrEmpty(address))
            {
                error = "AssetReference cell is empty.";
                return false;
            }

            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                error = "Addressables settings are not initialized in this project. Open Window -> Asset Management -> Addressables -> Groups.";
                return false;
            }

            string guid = FindGuidByAddress(settings, address);
            if (guid == null)
            {
                error = $"Addressable address '{address}' was not found in the project settings.";
                return false;
            }

            try
            {
                result = Activator.CreateInstance(referenceType, guid);
                return true;
            }
            catch (Exception exception)
            {
                error = $"Could not create {referenceType.Name} for '{address}': {exception.Message}";
                return false;
            }
        }

        private static string FindGuidByAddress(AddressableAssetSettings settings, string address)
        {
            // GetAllAssets expands addressable folders into their assets, addressed as "folder/relative/path".
            List<AddressableAssetEntry> entries = new List<AddressableAssetEntry>();
            settings.GetAllAssets(entries, false);
            foreach (AddressableAssetEntry entry in entries)
            {
                if (entry != null && entry.address == address)
                    return entry.guid;
            }

            return null;
        }
    }
}

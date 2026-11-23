using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Resolves a sprite by its name, including sprites sliced from a texture (sprite mode Multiple), which are
    /// sub-assets of the texture. When several sprites share the name the first match is used and a warning is
    /// logged. Intended for authoring workflows where a designer types the sprite name in the spreadsheet.
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Converter/Sprite", fileName = "SpriteConverter", order = 1)]
    public sealed class SpriteConverter : ConfigValueConverter<Sprite>
    {
        /// <inheritdoc />
        protected override bool TryConvertTyped(string raw, out Sprite result, out string error)
        {
            result = null;
            error = null;
            string name = raw?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                error = "Sprite cell is empty.";
                return false;
            }

            List<Sprite> matches = new List<Sprite>();
            HashSet<string> visited = new HashSet<string>();
            // "t:Sprite" finds every texture that holds sprites; a sliced sprite's own name is not searchable.
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!visited.Add(path))
                    continue;

                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite sprite && sprite.name == name)
                        matches.Add(sprite);
                }
            }

            if (matches.Count == 0)
            {
                error = $"No Sprite named '{name}' was found.";
                return false;
            }

            if (matches.Count > 1)
                Debug.LogWarning($"[SpriteConverter] {matches.Count} sprites are named '{name}'; using the first match.");

            result = matches[0];
            return true;
        }
    }
}

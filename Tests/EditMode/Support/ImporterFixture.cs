using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Builds a <see cref="ConfigImporter"/> over a <see cref="FakeDataSource"/> and cleans everything up.</summary>
    internal sealed class ImporterFixture
    {
        private readonly List<Object> _created = new();

        internal ImporterFixture()
        {
            Source = Track(ScriptableObject.CreateInstance<FakeDataSource>());
            Importer = Track(ScriptableObject.CreateInstance<ConfigImporter>());
            SerializedObject so = new(Importer);
            so.FindProperty("_dataSourceAsset").objectReferenceValue = Source;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal FakeDataSource Source { get; }

        internal ConfigImporter Importer { get; }

        internal T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        internal T Repository<T>() where T : ScriptableObject => Track(ScriptableObject.CreateInstance<T>());

        /// <summary>Adds a sheet entry; <paramref name="allowEmpty"/> is set only when the importer has that option.</summary>
        internal void AddSheet(string sheetName, Object target, string keyColumn = "Id", bool allowEmpty = false)
        {
            SerializedObject so = new(Importer);
            SerializedProperty sheets = so.FindProperty("_sheets");
            sheets.arraySize++;
            SerializedProperty entry = sheets.GetArrayElementAtIndex(sheets.arraySize - 1);
            entry.FindPropertyRelative("SheetName").stringValue = sheetName;
            entry.FindPropertyRelative("Target").objectReferenceValue = target;
            entry.FindPropertyRelative("KeyColumnName").stringValue = keyColumn;
            SerializedProperty allow = entry.FindPropertyRelative("AllowEmpty");
            if (allow != null)
                allow.boolValue = allowEmpty;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal void AddConverter(ConfigValueConverter converter)
        {
            Track(converter);
            SerializedObject so = new(Importer);
            SerializedProperty converters = so.FindProperty("_converters");
            converters.arraySize++;
            converters.GetArrayElementAtIndex(converters.arraySize - 1).objectReferenceValue = converter;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static string Describe(ImportResult result) =>
            result.Errors == null ? string.Empty : string.Join(" / ", result.Errors);

        internal void Dispose()
        {
            foreach (Object obj in _created)
                if (obj != null && !AssetDatabase.Contains(obj))
                    Object.DestroyImmediate(obj);
        }
    }
}

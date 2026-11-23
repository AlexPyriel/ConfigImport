using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>CI-10: a local CSV source maps each sheet name to its own file.</summary>
    public sealed class LocalCsvSheetsTests
    {
        private LocalCsvDataSource _source;
        private TextAsset _english;
        private TextAsset _russian;

        [SetUp]
        public void SetUp()
        {
            _source = ScriptableObject.CreateInstance<LocalCsvDataSource>();
            _english = new TextAsset("Key,Value\nhello,Hello");
            _russian = new TextAsset("Key,Value\nhello,Privet");
            SerializedObject so = new(_source);
            SerializedProperty sheets = so.FindProperty("_sheets");
            Assert.That(sheets, Is.Not.Null, "The source has a list of sheet files.");
            sheets.arraySize = 2;
            sheets.GetArrayElementAtIndex(0).FindPropertyRelative("SheetName").stringValue = "en";
            sheets.GetArrayElementAtIndex(0).FindPropertyRelative("Csv").objectReferenceValue = _english;
            sheets.GetArrayElementAtIndex(1).FindPropertyRelative("SheetName").stringValue = "ru";
            sheets.GetArrayElementAtIndex(1).FindPropertyRelative("Csv").objectReferenceValue = _russian;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_source);
            Object.DestroyImmediate(_english);
            Object.DestroyImmediate(_russian);
        }

        [Test]
        public void EachSheet_ReadsItsOwnFile()
        {
            Assert.That(SheetsTestReader.Cell(_source, "en", 1, 1), Is.EqualTo("Hello"));
            Assert.That(SheetsTestReader.Cell(_source, "ru", 1, 1), Is.EqualTo("Privet"));
        }

        [Test]
        public void UnknownSheet_IsAnError()
        {
            Assert.That(SheetsTestReader.Fails(_source, "de"), Is.True);
        }
    }
}

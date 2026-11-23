using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Regression tests for converter audit items (CI-04, 13, 20, 21) on real assets in a temporary folder.</summary>
    public sealed class ConverterAuditTests
    {
        private const string TEMP_FOLDER = "Assets/__ConfigImportConverterTemp";

        private readonly List<Object> _created = new();
        private readonly List<string> _addressableGuids = new();

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            if (!AssetDatabase.IsValidFolder(TEMP_FOLDER))
                AssetDatabase.CreateFolder("Assets", "__ConfigImportConverterTemp");
        }

        [TearDown]
        public void TearDown()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            foreach (string guid in _addressableGuids)
                settings?.RemoveAssetEntry(guid);

            foreach (Object obj in _created)
                if (obj != null)
                    Object.DestroyImmediate(obj);

            AssetDatabase.DeleteAsset(TEMP_FOLDER);
        }

        // CI-04
        [Test]
        public void TypedAssetReference_IsCreatedWithTheFieldType()
        {
            string guid = CreateAddressablePrefab("ci_prefab");
            ImporterFixture fixture = new();
            try
            {
                ReferenceRepository repository = fixture.Repository<ReferenceRepository>();
                fixture.AddConverter(ScriptableObject.CreateInstance<AssetReferenceConverter>());
                fixture.Source.Set("refs", "Id,Prefab\na,ci_prefab");
                fixture.AddSheet("refs", repository);

                ImportResult result = default;
                Assert.DoesNotThrow(() => result = fixture.Importer.Reload());

                Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
                repository.TryGet("a", out ReferenceConfig a);
                Assert.That(a.Prefab, Is.TypeOf<AssetReferenceGameObject>());
                Assert.That(a.Prefab.AssetGUID, Is.EqualTo(guid));
            }
            finally
            {
                fixture.Dispose();
            }
        }

        // CI-13
        [Test]
        public void SpriteSlicedFromATexture_IsFound()
        {
            string path = TEMP_FOLDER + "/Sheet.png";
            Texture2D texture = new(8, 4);
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable CS0618 // spritesheet is the simplest way to slice in a test
            importer.spritesheet = new[]
            {
                new SpriteMetaData { name = "ci_slice_left", rect = new Rect(0, 0, 4, 4) },
                new SpriteMetaData { name = "ci_slice_right", rect = new Rect(4, 0, 4, 4) },
            };
#pragma warning restore CS0618
            importer.SaveAndReimport();
            SpriteConverter converter = Track(ScriptableObject.CreateInstance<SpriteConverter>());

            bool found = converter.TryConvert(typeof(Sprite), "ci_slice_right", out object sprite, out string error);

            Assert.That(found, Is.True, error);
            Assert.That(((Sprite)sprite).name, Is.EqualTo("ci_slice_right"));
        }

        // CI-20
        [Test]
        public void ByteColorWithOpaqueAlphaOne_StaysOpaque()
        {
            ColorConverter converter = Track(ScriptableObject.CreateInstance<ColorConverter>());

            Assert.That(converter.TryConvert(typeof(Color), "255,0,0,1", out object color, out _), Is.True);
            Assert.That(((Color)color).a, Is.EqualTo(1f).Within(1e-3));
        }

        // CI-21
        [Test]
        public void AssetInsideAnAddressableFolder_IsFound()
        {
            AssetDatabase.CreateFolder(TEMP_FOLDER, "Pack");
            string folder = TEMP_FOLDER + "/Pack";
            ScriptableObject item = ScriptableObject.CreateInstance<FakeDataSource>();
            AssetDatabase.CreateAsset(item, folder + "/Item.asset");
            string itemGuid = AssetDatabase.AssetPathToGUID(folder + "/Item.asset");
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            Assume.That(settings, Is.Not.Null, "The host project has Addressables settings.");
            string folderGuid = AssetDatabase.AssetPathToGUID(folder);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(folderGuid, settings.DefaultGroup);
            entry.address = "ci_pack";
            _addressableGuids.Add(folderGuid);
            AssetReferenceConverter converter = Track(ScriptableObject.CreateInstance<AssetReferenceConverter>());

            bool found = converter.TryConvert(typeof(AssetReference), "ci_pack/Item.asset", out object reference, out string error);

            Assert.That(found, Is.True, error);
            Assert.That(((AssetReference)reference).AssetGUID, Is.EqualTo(itemGuid));
        }

        private string CreateAddressablePrefab(string address)
        {
            GameObject go = new("CiPrefab");
            string path = TEMP_FOLDER + "/CiPrefab.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            string guid = AssetDatabase.AssetPathToGUID(path);
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, settings.DefaultGroup);
            entry.address = address;
            _addressableGuids.Add(guid);
            return guid;
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}

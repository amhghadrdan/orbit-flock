using System.IO;
using UnityEditor;
using UnityEngine;

namespace OrbitFlock.Editor
{
    public sealed class ThemeSetup : AssetPostprocessor
    {
        private const string UiSpritesDir = "Assets/ChickenShooter/UI/Sprites/";
        private const string VfxSpritesDir = "Assets/ChickenShooter/Art/VFX/";
        private const string ThemeAssetPath = "Assets/ChickenShooter/Resources/UiTheme.asset";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(UiSpritesDir) && !assetPath.StartsWith(VfxSpritesDir))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            string file = Path.GetFileNameWithoutExtension(assetPath);
            importer.spriteBorder = file switch
            {
                "UiRoundedFill" or "UiRoundedOutline" or "UiButtonPlate" => new Vector4(16, 16, 16, 16),
                "UiPill" => new Vector4(20, 20, 20, 20),
                "UiBarFill" => new Vector4(10, 10, 10, 10),
                _ => Vector4.zero
            };
        }

        [MenuItem("Orbit Flock/Rebuild UI Theme Asset")]
        public static void SyncAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            Directory.CreateDirectory("Assets/ChickenShooter/Resources");
            UiThemeSO theme = AssetDatabase.LoadAssetAtPath<UiThemeSO>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiThemeSO>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            theme.DisplayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/ChickenShooter/UI/Fonts/Ubuntu-B.ttf");
            theme.BodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/ChickenShooter/UI/Fonts/Ubuntu-M.ttf");
            theme.MonoFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/ChickenShooter/UI/Fonts/UbuntuMono-B.ttf");

            theme.RoundedFill = LoadSprite(UiSpritesDir + "UiRoundedFill.png");
            theme.RoundedOutline = LoadSprite(UiSpritesDir + "UiRoundedOutline.png");
            theme.ButtonPlate = LoadSprite(UiSpritesDir + "UiButtonPlate.png");
            theme.Pill = LoadSprite(UiSpritesDir + "UiPill.png");
            theme.BarFill = LoadSprite(UiSpritesDir + "UiBarFill.png");
            theme.SliderKnob = LoadSprite(UiSpritesDir + "UiSliderKnob.png");

            theme.MissileIcon = LoadSprite(UiSpritesDir + "UiMissileIcon.png");
            theme.BossIcon = LoadSprite(UiSpritesDir + "UiBossIcon.png");
            theme.BoltIcon = LoadSprite(UiSpritesDir + "UiBoltIcon.png");
            theme.PauseIcon = LoadSprite(UiSpritesDir + "UiPauseIcon.png");
            theme.AudioIcon = LoadSprite(UiSpritesDir + "UiAudioIcon.png");

            theme.FeatherParticle = LoadSprite(VfxSpritesDir + "FeatherParticle.png");
            theme.GlowParticle = LoadSprite(VfxSpritesDir + "GlowParticle.png");
            theme.EggShardParticle = LoadSprite(VfxSpritesDir + "EggShardParticle.png");

            theme.ChickenBaseSprite = LoadSprite("Assets/ChickenShooter/Art/ChickenBase.png");
            theme.ChickenArmorSprite = LoadSprite("Assets/ChickenShooter/Art/ChickenArmor.png");
            theme.ChickenAlienSprite = LoadSprite("Assets/ChickenShooter/Art/ChickenAlien.png");
            theme.FoodSprite = LoadSprite("Assets/ChickenShooter/Art/Ration.png");
            theme.GiftSprite = LoadSprite("Assets/ChickenShooter/Art/Gift.png");

            theme.BloomShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ChickenShooter/Shaders/SpaceBloom.shader");
            theme.FlashShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ChickenShooter/Shaders/SpriteFlash.shader");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("UiTheme.asset synchronized successfully.");
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

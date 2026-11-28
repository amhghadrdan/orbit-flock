using UnityEngine;

namespace OrbitFlock
{
    [CreateAssetMenu(menuName = "Orbit Flock/UI Theme")]
    public sealed class UiThemeSO : ScriptableObject
    {
        [Header("Fonts")]
        public Font DisplayFont;
        public Font BodyFont;
        public Font MonoFont;

        [Header("9-Slice Surfaces")]
        public Sprite RoundedFill;
        public Sprite RoundedOutline;
        public Sprite ButtonPlate;
        public Sprite Pill;
        public Sprite BarFill;
        public Sprite SliderKnob;

        [Header("Icons")]
        public Sprite MissileIcon;
        public Sprite BossIcon;
        public Sprite BoltIcon;
        public Sprite PauseIcon;
        public Sprite AudioIcon;

        [Header("VFX Sprites")]
        public Sprite FeatherParticle;
        public Sprite GlowParticle;
        public Sprite EggShardParticle;

        [Header("Enemy & Pickup Sprites")]
        public Sprite ChickenBaseSprite;
        public Sprite ChickenArmorSprite;
        public Sprite ChickenAlienSprite;
        public Sprite FoodSprite;
        public Sprite GiftSprite;

        [Header("Shaders")]
        public Shader BloomShader;
        public Shader FlashShader;
    }
}

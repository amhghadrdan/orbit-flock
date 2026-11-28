using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static OrbitFlock.FlightUi;

namespace OrbitFlock
{
    public sealed class MenuController : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Sprite ship;

        private GameManager game;
        private Transform skyRoot;
        private Transform distantStarsLayer, nearStarsLayer;
        private Mesh distantMesh, nearMesh;
        private Material starMaterial, exhaustMaterial;
        private Transform patrolShip;
        private ParticleSystem patrolExhaust;
        private float exhaustTimer;
        private readonly Image[] sectorIcons = new Image[3];

        private void Start()
        {
            game = GameManager.Instance;
            game.Audio.PlayMenuMusic();

            CreateLivingSpaceBackdrop();

            RectTransform page = Page(canvas);

            // Title hero block (top-left)
            Image tagPill = Pill(page, "Hero badge", 56, 38, 252, 26, new Color32(16, 42, 68, 225));
            Label(tagPill.transform, "GALACTIC ARCADE SHOOTER", 0, 0, 252, 26, 11, Cyan, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleCenter, false);
            Label(page, "ORBIT FLOCK", 54, 68, 460, 66, 56, Paper, DisplayFont);
            Label(page, "Three star sectors. Twenty-two waves. Defend the skies.", 58, 134, 456, 28, 16, Muted, BodyFont);

            // Main command card (left column)
            Image card = GlassPanel(page, "Command panel", 56, 182, 438, 412, PanelGlass, BorderGlow);
            Transform panel = card.transform;

            Color checkpointDot = game.HasCheckpoint ? SectorColor(game.CheckpointLevel) : Muted;
            Image statusPill = Pill(panel, "Save status", 24, 22, 390, 38, TrackBg);
            SpriteBox(statusPill.transform, "Status dot", 14, 14, 10, 10, Theme?.Pill, checkpointDot, false);
            Label(statusPill.transform, game.CheckpointLabel, 34, 0, 342, 38, 13,
                game.HasCheckpoint ? Paper : Muted, BodyFont, FontStyle.Normal, TextAnchor.MiddleLeft, false);

            bool hasSave = game.HasCheckpoint;
            Button start = Button(panel, "New Game", 24, 78, 390, 54,
                hasSave ? CardSurface : CyanDeep,
                Paper,
                hasSave ? BorderGlow : Cyan,
                NewGame, 19);

            Button resume = Button(panel, "Continue", 24, 144, 390, 54,
                hasSave ? new Color32(23, 134, 116, 255) : TrackBg,
                hasSave ? Paper : Muted,
                hasSave ? Mint : Line,
                Continue, 19);
            resume.interactable = hasSave;

            Button(panel, "Quit", 24, 210, 390, 44, TrackBg, Muted, Line, Exit, 16);

            Block(panel, "Audio divider", 24, 274, 390, 1, Line);
            Label(panel, "AUDIO MIX", 24, 286, 200, 22, 12, Muted, MonoFont);
            Slider(panel, "Music", 24, 316, 390, game.Audio.MusicVolume, Cyan, game.Audio.SetMusicVolume);
            Slider(panel, "Effects", 24, 358, 390, game.Audio.EffectsVolume, Amber, game.Audio.SetEffectsVolume);

            // Sector showcase (right top) leaving lower-right sky & planet visible
            BuildSectorShowcase(page);

            // Bottom controls footer bar
            Image footer = GlassPanel(page, "Controls bar", 56, 654, 1168, 44, PodGlass, Line);
            Keycap(footer.transform, "WASD / ARROWS", "Move", 22, 1, 132, 240);
            Keycap(footer.transform, "SPACE", "Fire Laser", 316, 1, 78, 220);
            Keycap(footer.transform, "X", "Super Missile", 596, 1, 40, 200);
            Keycap(footer.transform, "ESC", "Pause", 870, 1, 56, 180);

            int totalRounds = game.Campaign.Sum(level => level.Rounds.Length);
            Label(footer.transform, $"{totalRounds} ROUNDS TOTAL", 990, 1, 156, 42, 12, Amber, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleRight, false);

            if (EventSystem.current != null)
            {
                GameObject defaultButton = (hasSave ? resume : start).gameObject;
                EventSystem.current.firstSelectedGameObject = defaultButton;
                EventSystem.current.SetSelectedGameObject(defaultButton);
            }
        }

        private void BuildSectorShowcase(RectTransform page)
        {
            Label(page, "CAMPAIGN SECTORS", 542, 42, 340, 24, 12, Muted, MonoFont);
            Sprite[] sprites =
            {
                Theme?.ChickenBaseSprite,
                Theme?.ChickenArmorSprite,
                Theme?.ChickenAlienSprite
            };
            string[] formationNames = { "Grid Formation", "V-Wing Formation", "Tight Clusters" };

            for (int i = 0; i < game.Campaign.Length && i < 3; ++i)
            {
                LevelDataSO level = game.Campaign[i];
                Color accent = SectorColor(level.Number);
                bool isSavedSector = game.CheckpointLevel == level.Number;
                float top = 74f + i * 96f;

                Image row = GlassPanel(page, $"Sector {level.Number} card", 542, top, 682, 84,
                    PodGlass, isSavedSector ? accent : Line);
                Transform card = row.transform;

                // Left accent pill
                Image badge = Pill(card, "Sector tag", 16, 23, 64, 38, new Color(accent.r, accent.g, accent.b, 0.18f));
                Label(badge.transform, $"LVL {level.Number}", 0, 0, 64, 38, 13, accent, MonoFont,
                    FontStyle.Normal, TextAnchor.MiddleCenter, false);

                // Enemy icon slot
                Image iconSlot = SpriteBox(card, "Enemy slot", 94, 16, 52, 52, Theme?.RoundedFill, CardSurface, true);
                if (sprites[i] != null)
                    sectorIcons[i] = Icon(iconSlot.transform, "Enemy preview", sprites[i], 6, 6, 40, 40, Color.white);

                Label(card, level.Theme, 162, 14, 300, 30, 22, Paper, DisplayFont);
                string bossName = level.Boss != null ? level.Boss.Name : "Sector Boss";
                Label(card, $"{level.Rounds.Length} Rounds  ·  {formationNames[i]}  ·  Boss: {bossName}",
                    162, 46, 400, 22, 13, Muted, BodyFont);

                if (isSavedSector)
                {
                    Image activeBadge = Pill(card, "Saved badge", 566, 28, 98, 28, accent);
                    Label(activeBadge.transform, "SAVED RUN", 0, 0, 98, 28, 11, DeepSpace, MonoFont,
                        FontStyle.Normal, TextAnchor.MiddleCenter, false);
                }
                else
                {
                    Label(card, $"{level.Rounds.Length} WAVES", 566, 26, 98, 32, 13, accent, MonoFont,
                        FontStyle.Normal, TextAnchor.MiddleRight);
                }
            }
        }

        private void CreateLivingSpaceBackdrop()
        {
            skyRoot = new GameObject("Menu Sky Visuals").transform;
            starMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
            distantStarsLayer = CreateMenuStars("Menu Distant Stars", 68, 0.013f, -8, 17, new Color(0.55f, 0.72f, 0.95f, 0.35f), out distantMesh);
            nearStarsLayer = CreateMenuStars("Menu Near Stars", 32, 0.024f, -7, 43, new Color(0.45f, 0.88f, 1.0f, 0.58f), out nearMesh);

            if (ship != null)
            {
                var cruiser = new GameObject("Menu Cruiser");
                cruiser.transform.SetParent(skyRoot, false);
                SpriteRenderer sr = cruiser.AddComponent<SpriteRenderer>();
                sr.sprite = ship;
                sr.sortingOrder = -3;
                patrolShip = cruiser.transform;
                patrolShip.localScale = Vector3.one * 0.95f;

                var emitter = new GameObject("Menu Exhaust");
                emitter.transform.SetParent(skyRoot, false);
                patrolExhaust = emitter.AddComponent<ParticleSystem>();
                patrolExhaust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = patrolExhaust.main;
                main.loop = true;
                main.maxParticles = 64;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule emission = patrolExhaust.emission;
                emission.enabled = false;
                ParticleSystem.ShapeModule shape = patrolExhaust.shape;
                shape.enabled = false;
                ParticleSystem.ColorOverLifetimeModule fade = patrolExhaust.colorOverLifetime;
                fade.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(Cyan, 0f), new GradientColorKey(Mint, 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
                fade.color = grad;
                exhaustMaterial = new Material(Shader.Find("Sprites/Default"));
                exhaustMaterial.mainTexture = Theme != null && Theme.GlowParticle != null
                    ? Theme.GlowParticle.texture
                    : Texture2D.whiteTexture;
                ParticleSystemRenderer psr = emitter.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = exhaustMaterial;
                psr.sortingOrder = -4;
                patrolExhaust.Play();
            }
        }

        private Transform CreateMenuStars(string name, int count, float size, int order, int seed, Color tint, out Mesh mesh)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(skyRoot, false);
            var random = new System.Random(seed);
            var vertices = new Vector3[count * 8];
            var colors = new Color32[vertices.Length];
            var indices = new int[count * 12];
            var c32 = (Color32)tint;

            for (int index = 0; index < count; ++index)
            {
                float x = (float)random.NextDouble() * 17f - 8.5f;
                float y = (float)random.NextDouble() * 10f - 5f;
                float radius = size * (0.85f + (float)random.NextDouble());
                for (int copy = 0; copy < 2; ++copy)
                {
                    int offset = (index * 2 + copy) * 4;
                    float cy = y + copy * 10f;
                    vertices[offset] = new Vector3(x - radius, cy - radius);
                    vertices[offset + 1] = new Vector3(x - radius, cy + radius);
                    vertices[offset + 2] = new Vector3(x + radius, cy + radius);
                    vertices[offset + 3] = new Vector3(x + radius, cy - radius);
                    for (int v = 0; v < 4; ++v)
                        colors[offset + v] = c32;
                    int first = (index * 2 + copy) * 6;
                    indices[first] = indices[first + 3] = offset;
                    indices[first + 1] = offset + 1;
                    indices[first + 2] = indices[first + 4] = offset + 2;
                    indices[first + 5] = offset + 3;
                }
            }

            mesh = new Mesh { name = name, vertices = vertices, colors32 = colors, triangles = indices };
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = starMaterial;
            renderer.sortingOrder = order;
            return layer.transform;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (distantStarsLayer != null)
                distantStarsLayer.localPosition = Vector3.down * Mathf.Repeat(t * 0.14f, 10f);
            if (nearStarsLayer != null)
                nearStarsLayer.localPosition = Vector3.down * Mathf.Repeat(t * 0.34f, 10f);

            for (int i = 0; i < sectorIcons.Length; ++i)
            {
                if (sectorIcons[i] != null)
                    sectorIcons[i].rectTransform.anchoredPosition = new Vector2(6f, -6f + Mathf.Sin(t * 2.2f + i * 1.4f) * 2.2f);
            }

            if (patrolShip != null)
            {
                float x = 3.25f + Mathf.Sin(t * 0.55f) * 2.15f;
                float y = -2.05f + Mathf.Sin(t * 1.1f) * 0.42f;
                float vx = Mathf.Cos(t * 0.55f) * 2.15f * 0.55f;
                patrolShip.position = new Vector3(x, y, 0f);
                patrolShip.rotation = Quaternion.Euler(0f, 0f, -vx * 8f);

                if (patrolExhaust != null && t >= exhaustTimer)
                {
                    exhaustTimer = t + 0.04f;
                    Vector3 down = patrolShip.up * -0.40f;
                    Vector3 side = patrolShip.right * 0.15f;
                    EmitExhaust(patrolShip.position + down - side, patrolShip.up * -1.7f);
                    EmitExhaust(patrolShip.position + down + side, patrolShip.up * -1.7f);
                }
            }
        }

        private void EmitExhaust(Vector3 pos, Vector3 vel)
        {
            patrolExhaust.Emit(new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startColor = Cyan,
                startSize = 0.14f,
                startLifetime = 0.28f
            }, 1);
        }

        private void OnDestroy()
        {
            Destroy(distantMesh);
            Destroy(nearMesh);
            Destroy(starMaterial);
            Destroy(exhaustMaterial);
        }

        private static Color SectorColor(int number) => number == 1 ? Mint : number == 2 ? Amber : Rose;

        public void NewGame()
        {
            game.Audio.SaveSettings();
            game.NewGame();
        }

        public void Continue()
        {
            game.Audio.SaveSettings();
            game.ContinueGame();
        }

        public void Exit()
        {
            game.Audio.SaveSettings();
            Application.Quit();
        }
    }
}

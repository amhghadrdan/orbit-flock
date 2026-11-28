using UnityEngine;

namespace OrbitFlock
{
    internal sealed class FlightEffects : MonoBehaviour
    {
        private const int RingSegments = 64;
        private readonly Vector3[] ringPoints = new Vector3[RingSegments];
        private CombatWorld world;
        private StageController stage;
        private Transform ship;
        private Transform view;
        private Vector3 restingCameraPosition;
        private ParticleSystem sparkParticles, featherParticles, shardParticles;
        private LineRenderer shockwave;
        private Material starMaterial, sparkMaterial, featherMaterial, shardMaterial;
        private Mesh distantStars, nearStars;
        private Transform distantLayer, nearLayer;
        private Vector2 pulseOrigin;
        private float pulseAge = 1f;
        private float exhaustAt;
        private float shake;
        private Color accent;
        private Color featherTint;

        internal void Initialize(CombatWorld simulation, Transform player, int sector)
        {
            world = simulation;
            stage = GetComponent<StageController>();
            ship = player;
            accent = sector == 1 ? FlightUi.Mint : sector == 2 ? FlightUi.Amber : FlightUi.Rose;
            featherTint = sector == 1
                ? new Color(1.05f, 0.88f, 0.92f, 1f)
                : sector == 2
                    ? new Color(0.88f, 0.96f, 1.08f, 1f)
                    : new Color(0.95f, 0.78f, 1.12f, 1f);

            view = Camera.main.transform;
            restingCameraPosition = view.localPosition;

            Shader spriteShader = Shader.Find("Sprites/Default");
            starMaterial = new Material(spriteShader) { mainTexture = Texture2D.whiteTexture };
            sparkMaterial = CreateParticleMaterial(spriteShader, FlightUi.Theme?.GlowParticle);
            featherMaterial = CreateParticleMaterial(spriteShader, FlightUi.Theme?.FeatherParticle);
            shardMaterial = CreateParticleMaterial(spriteShader, FlightUi.Theme?.EggShardParticle);

            sparkParticles = CreateParticleSystem("Spark particles", sparkMaterial, 0.02f, false, 320);
            featherParticles = CreateParticleSystem("Feather particles", featherMaterial, 0.24f, true, 160);
            shardParticles = CreateParticleSystem("Shard particles", shardMaterial, 0.34f, true, 128);

            shockwave = CreateShockwave();
            distantLayer = CreateStars("Distant stars", 78, 0.012f, -8, sector * 31, out distantStars);
            nearLayer = CreateStars("Near stars", 38, 0.023f, -7, sector * 67, out nearStars);
            world.EnemyDestroyed += Burst;
            world.MissileLaunched += BeginShockwave;
        }

        private void LateUpdate()
        {
            if (world == null || Time.deltaTime == 0f)
                return;

            distantLayer.localPosition = Vector3.down * Mathf.Repeat(Time.time * 0.17f, 10f);
            nearLayer.localPosition = Vector3.down * Mathf.Repeat(Time.time * 0.45f, 10f);
            if (stage.CanMove && Time.time >= exhaustAt)
            {
                exhaustAt = Time.time + 0.03f;
                Vector2 basePos = ship.position;
                float jitter = Random.Range(-0.015f, 0.015f);
                Color nozzleColor = Color.Lerp(FlightUi.Cyan, FlightUi.Amber, Random.value * 0.35f) * 1.15f;
                nozzleColor.a = 0.9f;
                Emit(sparkParticles, basePos + new Vector2(-0.155f + jitter, -0.43f), new Vector2(0f, -2.35f),
                    nozzleColor, 0.16f, 0.22f);
                Emit(sparkParticles, basePos + new Vector2(0.155f - jitter, -0.43f), new Vector2(0f, -2.35f),
                    nozzleColor, 0.16f, 0.22f);
            }

            if (shockwave.enabled)
                UpdateShockwave();

            if (shake > 0f)
            {
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.56f);
                float t = Time.time * 59f;
                view.localPosition = restingCameraPosition + new Vector3(Mathf.Sin(t), Mathf.Cos(t * 0.81f)) * shake;
            }
        }

        private static Material CreateParticleMaterial(Shader shader, Sprite sprite)
        {
            return new Material(shader)
            {
                mainTexture = sprite != null ? sprite.texture : Texture2D.whiteTexture
            };
        }

        private ParticleSystem CreateParticleSystem(string name, Material mat, float gravity, bool spin, int maxParticles)
        {
            var emitter = new GameObject(name);
            emitter.transform.SetParent(transform, false);
            ParticleSystem system = emitter.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            if (spin)
            {
                ParticleSystem.RotationOverLifetimeModule rot = system.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-220f * Mathf.Deg2Rad, 220f * Mathf.Deg2Rad);
            }

            ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 5;
            system.Play();
            return system;
        }

        private LineRenderer CreateShockwave()
        {
            var effect = new GameObject("Missile shockwave");
            effect.transform.SetParent(transform, false);
            LineRenderer ring = effect.AddComponent<LineRenderer>();
            ring.sharedMaterial = starMaterial;
            ring.positionCount = RingSegments;
            ring.sortingOrder = 6;
            ring.loop = true;
            ring.enabled = false;
            return ring;
        }

        private Transform CreateStars(string name, int count, float size, int order, int seed, out Mesh mesh)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            var random = new System.Random(seed);
            var vertices = new Vector3[count * 8];
            var colors = new Color32[vertices.Length];
            var indices = new int[count * 12];

            for (int index = 0; index < count; ++index)
            {
                float x = (float)random.NextDouble() * 17f - 8.5f;
                float y = (float)random.NextDouble() * 10f - 5f;
                float radius = size * (1f + (float)random.NextDouble());
                var shade = (Color32)Color.Lerp(new Color(0.55f, 0.69f, 0.88f, 0.40f), accent, order == -7 ? 0.34f : 0.14f);
                for (int copy = 0; copy < 2; ++copy)
                {
                    int offset = (index * 2 + copy) * 4;
                    float centerY = y + copy * 10f;
                    vertices[offset] = new Vector3(x - radius, centerY - radius);
                    vertices[offset + 1] = new Vector3(x - radius, centerY + radius);
                    vertices[offset + 2] = new Vector3(x + radius, centerY + radius);
                    vertices[offset + 3] = new Vector3(x + radius, centerY - radius);
                    for (int vertex = 0; vertex < 4; ++vertex)
                        colors[offset + vertex] = shade;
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

        private void Burst(ActorKind kind, Vector2 position)
        {
            if (kind == ActorKind.Chicken)
            {
                // Feather Splat burst
                for (int i = 0; i < 12; ++i)
                {
                    float angle = i * (2f * Mathf.PI / 12f) + Random.Range(-0.22f, 0.22f);
                    float speed = Random.Range(1.3f, 3.1f);
                    var motion = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                    Emit(featherParticles, position, motion, featherTint, Random.Range(0.20f, 0.30f),
                        Random.Range(0.52f, 0.78f), Random.Range(0f, 360f));
                }
                // Warm impact spark flash
                for (int i = 0; i < 6; ++i)
                {
                    float angle = i * (2f * Mathf.PI / 6f);
                    var motion = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.2f;
                    Emit(sparkParticles, position, motion, accent * 1.3f, 0.16f, 0.28f);
                }
                shake = Mathf.Max(shake, 0.03f);
            }
            else if (kind == ActorKind.Egg)
            {
                Color shell = new Color32(255, 232, 198, 255);
                for (int i = 0; i < 7; ++i)
                {
                    float angle = i * (2f * Mathf.PI / 7f) + Random.Range(-0.25f, 0.25f);
                    var motion = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.2f, 2.5f);
                    Emit(shardParticles, position, motion, shell, Random.Range(0.11f, 0.16f), 0.42f, Random.Range(0f, 360f));
                }
            }
            else
            {
                Color rock = new Color32(175, 185, 205, 255);
                for (int i = 0; i < 9; ++i)
                {
                    float angle = i * (2f * Mathf.PI / 9f) + Random.Range(-0.2f, 0.2f);
                    var motion = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.5f, 3.0f);
                    Emit(shardParticles, position, motion, rock, Random.Range(0.14f, 0.22f), 0.48f, Random.Range(0f, 360f));
                }
                shake = Mathf.Max(shake, 0.045f);
            }
        }

        private static void Emit(ParticleSystem target, Vector2 position, Vector2 velocity, Color color,
            float size, float lifetime, float rotationDeg = 0f)
        {
            target.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = lifetime,
                rotation = rotationDeg
            }, 1);
        }

        private void BeginShockwave(Vector2 origin)
        {
            pulseOrigin = origin;
            pulseAge = 0f;
            shockwave.enabled = true;
            shake = 0.16f;
        }

        private void UpdateShockwave()
        {
            pulseAge += Time.deltaTime;
            float progress = pulseAge / 0.46f;
            if (progress >= 1f)
            {
                shockwave.enabled = false;
                return;
            }

            float radius = Mathf.Lerp(0.35f, 15.5f, progress);
            for (int index = 0; index < ringPoints.Length; ++index)
            {
                float angle = index * (2f * Mathf.PI / RingSegments);
                ringPoints[index] = pulseOrigin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            shockwave.SetPositions(ringPoints);
            shockwave.widthMultiplier = Mathf.Lerp(0.16f, 0.025f, progress);
            Color color = Color.Lerp(FlightUi.Cyan * 1.4f, accent, progress);
            color.a = 1f - progress;
            shockwave.startColor = shockwave.endColor = color;
        }

        private void OnDestroy()
        {
            if (world != null)
            {
                world.EnemyDestroyed -= Burst;
                world.MissileLaunched -= BeginShockwave;
            }
            if (view != null)
                view.localPosition = restingCameraPosition;
            Destroy(distantStars);
            Destroy(nearStars);
            Destroy(starMaterial);
            Destroy(sparkMaterial);
            Destroy(featherMaterial);
            Destroy(shardMaterial);
        }
    }
}

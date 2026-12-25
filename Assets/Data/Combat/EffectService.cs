using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Fire, smoke, sparks, lights and trails of the shots. Everything can be called from any place,
    /// and does nothing when there is no combat on the scene
    /// </summary>
    public class EffectService : MonoBehaviour
    {
        private const int MaxLights = 3;

        private class Trail
        {
            public Transform Item;
            public Vector3 Scale;
            public float Age;
            public float Life;
        }

        private class Flash
        {
            public Light Light;
            public float Intensity;
            public float Age;
            public float Life;
        }

        public static EffectService Instance { get; private set; }

        private readonly List<Trail> _trails = new List<Trail>();
        private readonly List<Flash> _lights = new List<Flash>();
        private GrainCloud _sparks;
        private GrainCloud _puffs;

        private static Vector2[] _fire, _smoke, _spark, _acid, _plasma, _brass, _white;

        private void Awake()
        {
            Instance = this;

            _fire = GetColors("flash", "fire_light", "fire_light", "fire", "fire", "fire_dark", "smoke_dark");
            _smoke = GetColors("smoke", "smoke_dark");
            _spark = GetColors("flash", "fire_light", "fire", "fire_dark");
            _acid = GetColors("flash", "acid", "acid", "acid_dark");
            _plasma = GetColors("plasma_light", "plasma");
            _brass = GetColors("brass");
            _white = GetColors("flash");

            _sparks = new GrainCloud(transform, "Sparks", CombatArt.GetCube("flash"), 500);
            _puffs = new GrainCloud(transform, "Puffs", CreateBall(), 420);

            CombatService.Exploded += OnExploded;
        }

        private void OnDestroy()
        {
            CombatService.Exploded -= OnExploded;
            _sparks.Destroy();
            _puffs.Destroy();
            if (Instance == this) Instance = null;
        }

        private static Vector2[] GetColors(params string[] colors)
        {
            return colors.Select(CombatArt.GetUv).ToArray();
        }

        /// <summary>
        /// Few faces are enough, the pixels hide the corners
        /// </summary>
        private static Mesh CreateBall()
        {
            const int sides = 8;
            const int rings = 5;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            for (var ring = 0; ring <= rings; ring++)
            {
                var up = Mathf.PI * ring / rings;
                for (var side = 0; side < sides; side++)
                {
                    var around = Mathf.PI * 2 * side / sides;
                    vertices.Add(new Vector3(Mathf.Sin(up) * Mathf.Cos(around), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(around)) * .5f);

                    if (ring == rings) continue;
                    var next = (side + 1) % sides;
                    var a = ring * sides + side;
                    var b = ring * sides + next;
                    triangles.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }

            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.normals = vertices.Select(x => x.normalized).ToArray();
            return mesh;
        }

        private void Update()
        {
            var delta = Time.deltaTime;
            _sparks.Update(delta, (point, size, uv) => { });
            _puffs.Update(delta, (point, size, uv) => { });

            for (var i = _trails.Count - 1; i >= 0; i--)
            {
                var trail = _trails[i];
                trail.Age += delta;
                if (trail.Age >= trail.Life)
                {
                    Destroy(trail.Item.gameObject);
                    _trails.RemoveAt(i);
                    continue;
                }

                var width = 1 - trail.Age / trail.Life;
                trail.Item.localScale = new Vector3(trail.Scale.x * width, trail.Scale.y * width, trail.Scale.z);
            }

            foreach (var flash in _lights)
            {
                flash.Age += delta;
                flash.Light.enabled = flash.Age < flash.Life;
                flash.Light.intensity = flash.Intensity * Mathf.Clamp01(1 - flash.Age / flash.Life);
            }
        }

        #region Shots

        /// <summary>
        /// Line of a shot. The colors are the names of the palette, as flash, plasma, fire_light and acid
        /// </summary>
        public static void Tracer(Vector3 from, Vector3 to, string color = "fire_light", float width = .05f, float life = .07f)
        {
            if (Instance == null || (to - from).sqrMagnitude < .01f) return;

            var item = CombatArt.Create(Instance.transform, "Tracer", CombatArt.GetCube(color), false).transform;
            item.SetPositionAndRotation((from + to) / 2, Quaternion.LookRotation(to - from));
            item.localScale = new Vector3(width, width, (to - from).magnitude);
            Instance._trails.Add(new Trail { Item = item, Scale = item.localScale, Life = life });
        }

        /// <summary>
        /// Electric shot, that isn't a straight line
        /// </summary>
        public static void Bolt(Vector3 from, Vector3 to, string color = "plasma", float width = .06f)
        {
            var parts = Mathf.Max(2, Mathf.CeilToInt((to - from).magnitude / .45f));
            var last = from;
            for (var i = 1; i <= parts; i++)
            {
                var next = Vector3.Lerp(from, to, (float)i / parts);
                if (i < parts) next += Random.insideUnitSphere * .22f;
                Tracer(last, next, color, width, .12f);
                last = next;
            }
            Sparks(to, Vector3.up, 6, color == "plasma");
        }

        public static void Muzzle(Vector3 point, Vector3 direction, float size = .25f, bool isPlasma = false)
        {
            if (Instance == null) return;

            var colors = isPlasma ? _plasma : _spark;
            for (var i = 0; i < 4; i++)
            {
                Instance._puffs.Add(new GrainCloud.Grain
                {
                    Position = point + direction * (size * i * .35f),
                    Velocity = direction * 1.5f,
                    Axis = Vector3.up,
                    Size = size * (1 - i * .2f),
                    Growth = -size * 6,
                    Life = .09f,
                    Colors = colors
                });
            }
            Light(point, isPlasma ? new Color(.4f, .85f, 1) : new Color(1, .75f, .35f), 2.5f, 2.2f, .07f);
        }

        public static void Shell(Vector3 point, Vector3 direction)
        {
            if (Instance == null) return;

            Instance._sparks.Add(new GrainCloud.Grain
            {
                Position = point,
                Velocity = direction * Random.Range(1f, 2f) + Vector3.up * Random.Range(2f, 3f),
                Axis = Random.onUnitSphere,
                Spin = 900,
                Size = .05f,
                Gravity = 13,
                Life = 2.5f,
                Bounces = true,
                Colors = _brass
            });
        }

        public static void Sparks(Vector3 point, Vector3 direction, int amount, bool isPlasma = false)
        {
            if (Instance == null) return;

            for (var i = 0; i < amount; i++)
            {
                Instance._sparks.Add(new GrainCloud.Grain
                {
                    Position = point,
                    Velocity = (direction.normalized + Random.insideUnitSphere) * Random.Range(2f, 5f),
                    Axis = Random.onUnitSphere,
                    Spin = 700,
                    Size = Random.Range(.03f, .06f),
                    Gravity = 9,
                    Life = Random.Range(.2f, .5f),
                    Bounces = true,
                    Colors = isPlasma ? _plasma : _spark
                });
            }
        }

        #endregion Shots

        #region Fire

        /// <summary>
        /// One tongue of fire, as of a flamethrower or of something burning
        /// </summary>
        public static void Fire(Vector3 point, Vector3 velocity, float size, float life = .45f)
        {
            if (Instance == null) return;

            Instance._puffs.Add(new GrainCloud.Grain
            {
                Position = point,
                Velocity = velocity + Random.insideUnitSphere * .4f,
                Axis = Random.onUnitSphere,
                Size = size * Random.Range(.4f, .8f),
                Growth = size / life * .7f,
                Gravity = -2,
                Drag = 2.2f,
                Life = life * Random.Range(.7f, 1.2f),
                Colors = _fire
            });
        }

        public static void Smoke(Vector3 point, float size)
        {
            if (Instance == null) return;

            Instance._puffs.Add(new GrainCloud.Grain
            {
                Position = point,
                Velocity = Vector3.up * Random.Range(.4f, 1.1f) + Random.insideUnitSphere * .3f,
                Axis = Random.onUnitSphere,
                Size = size,
                Growth = -size * .6f,
                Life = Random.Range(.8f, 1.5f),
                Colors = _smoke
            });
        }

        /// <summary>
        /// Only the drawing of an explosion. CombatService.Explode also hurts, and calls this by itself
        /// </summary>
        public static void Explosion(Vector3 point, float radius, DamageType type = DamageType.Explosion)
        {
            if (Instance == null) return;

            if (type == DamageType.Melee)
            {
                Dust(point, radius);
                return;
            }

            var isAcid = type == DamageType.Acid;
            var isPlasma = type == DamageType.Electric;
            var colors = isAcid ? _acid : isPlasma ? _plasma : _fire;

            Instance._puffs.Add(new GrainCloud.Grain
            {
                Position = point, Axis = Vector3.up, Size = radius * .7f, Growth = radius * 2, Life = .05f, Colors = _white
            });

            var amount = Mathf.Clamp(Mathf.RoundToInt(radius * 11), 8, 30);
            for (var i = 0; i < amount; i++)
            {
                var side = Random.onUnitSphere;
                side.y = Mathf.Abs(side.y) * .8f;
                Instance._puffs.Add(new GrainCloud.Grain
                {
                    Position = point + side * (radius * .2f),
                    Velocity = side * (radius * Random.Range(1.5f, 4.5f)),
                    Axis = Random.onUnitSphere,
                    Size = Mathf.Min(.75f, radius * Random.Range(.14f, .34f)),
                    Growth = -radius * Random.Range(.1f, .4f),
                    Drag = 3.5f,
                    Life = Random.Range(.2f, .5f),
                    Colors = colors
                });
            }

            Sparks(point, Vector3.up, amount, isPlasma);
            if (!isAcid && !isPlasma)
            {
                for (var i = 0; i < amount / 3; i++)
                    Smoke(point + Random.insideUnitSphere * (radius * .5f), Mathf.Min(.4f, radius * Random.Range(.12f, .25f)));
            }

            GoreService.Pool(point, radius * .55f, isAcid ? "acid" : "scorch");
            Light(point + Vector3.up * .5f, isAcid ? new Color(.7f, 1, .2f) : isPlasma ? new Color(.4f, .85f, 1) : new Color(1, .6f, .2f), radius * 3, 5, .3f);
            CombatCamera.Shake(point, radius * .09f);
            CombatSound.Play(isAcid ? "burst" : "explosion", point, Mathf.Clamp(radius * .4f, .4f, 1));
        }

        /// <summary>
        /// Something heavy that hits the floor
        /// </summary>
        private static void Dust(Vector3 point, float radius)
        {
            for (var i = 0; i < 18; i++)
            {
                var side = Quaternion.Euler(0, i * 20, 0) * Vector3.forward;
                Instance._puffs.Add(new GrainCloud.Grain
                {
                    Position = point + side * (radius * .4f),
                    Velocity = side * (radius * 3),
                    Axis = Random.onUnitSphere,
                    Size = Random.Range(.15f, .3f),
                    Growth = -.3f,
                    Drag = 3,
                    Life = .5f,
                    Colors = _smoke
                });
            }
            Sparks(point, Vector3.up, 12);
            CombatCamera.Shake(point, radius * .1f);
            CombatSound.Play("slam", point);
        }

        private static void OnExploded(Vector3 point, float radius, Damage damage)
        {
            Explosion(point, radius, damage.Type);
        }

        #endregion Fire

        /// <summary>
        /// There are only a few lights, and the oldest one is used again
        /// </summary>
        public static void Light(Vector3 point, Color color, float range, float intensity, float life)
        {
            if (Instance == null) return;

            var flash = Instance._lights.FirstOrDefault(x => x.Age >= x.Life);
            if (flash == null && Instance._lights.Count < MaxLights)
            {
                var item = new GameObject("Light");
                item.transform.SetParent(Instance.transform, false);
                flash = new Flash { Light = item.AddComponent<Light>() };
                Instance._lights.Add(flash);
            }
            flash ??= Instance._lights.OrderByDescending(x => x.Age).First();

            flash.Light.transform.position = point;
            flash.Light.color = color;
            flash.Light.range = range;
            flash.Light.intensity = flash.Intensity = intensity;
            flash.Light.enabled = true;
            flash.Age = 0;
            flash.Life = life;
        }
    }
}

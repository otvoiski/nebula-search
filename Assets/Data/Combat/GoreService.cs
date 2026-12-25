using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Blood, stains and pieces of bodies. The pieces have a simple physics of their own, without colliders,
    /// so hundreds of them don't get in the way of the player nor of the game speed
    /// </summary>
    public class GoreService : MonoBehaviour
    {
        public const int MaxPieces = 170;

        private const float Gravity = 13f;
        private const float PieceLife = 75f;
        private const float KickDistance = .45f;

        private static readonly string[] _organs = { "Bone", "Ribs", "Guts", "Eye", "Brain", "Heart" };

        private class Piece
        {
            public Transform Item;
            public Vector3 Velocity;
            public Vector3 Axis;
            public float Spin;
            public float Radius;
            public float Bleeding;
            public string Blood;
            public float Age;
            public bool IsResting;
            public Vector3 Scale;
        }

        public static GoreService Instance { get; private set; }

        private readonly List<Piece> _pieces = new List<Piece>();
        private GrainCloud _drops;
        private FloorStains _stains;
        private Transform _player;

        public int PieceCount => _pieces.Count;
        public int StainCount => _stains.Total;
        public int DropCount => _drops.Count;

        private void Awake()
        {
            Instance = this;
            _drops = new GrainCloud(transform, "Drops", CombatArt.GetCube("blood"), 900);
            _stains = new FloorStains(transform);
            CombatService.Exploded += OnExploded;
        }

        private void Start()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) _player = player.transform;
        }

        private void OnDestroy()
        {
            CombatService.Exploded -= OnExploded;
            _drops.Destroy();
            _stains.Destroy();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _drops.Update(Time.deltaTime, _stains.Add);
            UpdatePieces(Time.deltaTime);
            _stains.Upload();
        }

        /// <summary>
        /// The blood and the pieces stay on the ground when the ship goes up
        /// </summary>
        public static void SetDepth(float depth)
        {
            if (Instance != null) Instance.transform.localPosition = Vector3.down * depth;
        }

        #region Blood

        /// <summary>
        /// Blood that goes to one direction, and stains the floor where it falls
        /// </summary>
        public static void Spray(Vector3 point, Vector3 direction, int amount, float force, string blood = "blood")
        {
            if (Instance == null) return;

            var colors = GetBloodColors(blood);
            for (var i = 0; i < amount; i++)
            {
                var velocity = (direction.normalized + Random.insideUnitSphere * .55f) * (force * Random.Range(.4f, 1.3f));
                velocity.y = Mathf.Abs(velocity.y) + Random.Range(.5f, 2.5f);

                var size = Random.Range(.035f, .10f);
                Instance._drops.Add(new GrainCloud.Grain
                {
                    Position = point + Random.insideUnitSphere * .08f,
                    Velocity = velocity,
                    Axis = Random.onUnitSphere,
                    Spin = Random.Range(-500f, 500f),
                    Size = size,
                    Gravity = Gravity,
                    Life = 4f,
                    Stain = size * Random.Range(1f, 2.4f),
                    Colors = colors[Random.Range(0, colors.Length)]
                });
            }
        }

        public static void Stain(Vector3 point, float size, string color)
        {
            if (Instance != null) Instance._stains.Add(point, size, CombatArt.GetUv(color));
        }

        /// <summary>
        /// Pool of blood with others around it
        /// </summary>
        public static void Pool(Vector3 point, float size, string blood)
        {
            var dark = blood == "acid" ? "acid_dark" : "gore";
            var amount = Mathf.CeilToInt(6 + size * size * 10);
            for (var i = 0; i < amount; i++)
            {
                var side = Random.insideUnitCircle * size;
                Stain(point + new Vector3(side.x, 0, side.y), Mathf.Min(size, .7f) * Random.Range(.25f, .6f), i % 3 == 0 ? dark : blood);
            }
        }

        private static Vector2[][] GetBloodColors(string blood)
        {
            var others = blood == "acid" ? new[] { "acid", "acid", "acid_dark" } : new[] { blood, blood, "gore", "meat" };
            return others.Select(x => new[] { CombatArt.GetUv(x) }).ToArray();
        }

        #endregion Blood

        #region Pieces

        /// <summary>
        /// Let go of an object, that flies and stays on the floor
        /// </summary>
        public static void Throw(Transform item, Vector3 velocity, float radius, float bleeding = 1f, string blood = "blood")
        {
            if (Instance == null)
            {
                Destroy(item.gameObject);
                return;
            }

            item.SetParent(Instance.transform, true);
            Instance._pieces.Add(new Piece
            {
                Item = item,
                Velocity = velocity,
                Axis = Random.onUnitSphere,
                Spin = Random.Range(200f, 900f),
                Radius = radius,
                Bleeding = bleeding,
                Blood = blood,
                Scale = item.localScale
            });

            if (Instance._pieces.Count > MaxPieces) Instance.Remove(0);
        }

        /// <summary>
        /// Meat, bones and organs
        /// </summary>
        public static void ThrowChunks(Vector3 point, Vector3 direction, int amount, float force, string blood = "blood", bool isBurnt = false)
        {
            if (Instance == null) return;

            for (var i = 0; i < amount; i++)
            {
                var mesh = i % 3 == 1 ? _organs[Random.Range(0, _organs.Length)] : $"Meat{Random.Range(0, 3)}";
                var chunk = CombatArt.Create(Instance.transform, mesh, CombatArt.GetMesh(mesh));
                chunk.transform.SetPositionAndRotation(point + Random.insideUnitSphere * .15f, Random.rotation);
                chunk.transform.localScale = Vector3.one * Random.Range(.9f, 1.5f);
                if (isBurnt) chunk.GetComponent<Renderer>().sharedMaterial = CombatArt.Burnt;

                Throw(chunk.transform, GetVelocity(direction, force), .07f, isBurnt ? 0 : 1.2f, blood);
            }
        }

        /// <summary>
        /// Away from the hit, with some of them to any side
        /// </summary>
        private static Vector3 GetVelocity(Vector3 direction, float force)
        {
            var side = Random.insideUnitCircle.normalized * Random.Range(.4f, 1.6f);
            var velocity = direction * (force * Random.Range(.4f, 1.2f)) + new Vector3(side.x, 0, side.y) * Mathf.Sqrt(force);
            velocity.y = Mathf.Abs(velocity.y) * .4f + Random.Range(2f, 5f);
            return velocity;
        }

        /// <summary>
        /// Every part of the body goes to a side
        /// </summary>
        public static void TearApart(EnemyBody body, Damage damage, int chunks, string blood)
        {
            if (Instance == null) return;

            var center = damage.Point;
            center.y = Mathf.Max(center.y, CombatService.FloorHeight + .3f);
            var isBurnt = damage.Type == DamageType.Fire || damage.Type == DamageType.Electric;
            var force = damage.Type switch
            {
                DamageType.Explosion => damage.Force * 1.6f + 2,
                DamageType.Blade => 1.2f,
                DamageType.Fire => .8f,
                _ => damage.Force + 1.2f
            };

            foreach (var part in body.TakeAll())
            {
                if (isBurnt) part.GetComponent<Renderer>().sharedMaterial = CombatArt.Burnt;

                var outside = part.position - body.transform.position;
                outside.y = 0;
                var size = part.GetComponent<Renderer>().bounds.extents;
                var radius = Mathf.Min(size.x, size.y, size.z) * .8f;
                Throw(part, GetVelocity(damage.Direction, force) + outside * 3, radius, isBurnt ? 0 : 2.5f, blood);
            }

            // The fire leaves less blood
            var amount = isBurnt ? chunks / 2 : chunks;
            ThrowChunks(center, damage.Direction, amount, force, blood, isBurnt);
            Spray(center, damage.Direction + Vector3.up * .4f, amount * (isBurnt ? 2 : 9), force + 1.5f, blood);
            Pool(body.transform.position, .18f + chunks * .035f, isBurnt ? "scorch" : blood);
        }

        private void UpdatePieces(float delta)
        {
            for (var i = _pieces.Count - 1; i >= 0; i--)
            {
                var piece = _pieces[i];
                piece.Age += delta;
                if (piece.Age > PieceLife)
                {
                    Remove(i);
                    continue;
                }

                // They get small before they disappear
                if (piece.Age > PieceLife - 1) piece.Item.localScale = piece.Scale * (PieceLife - piece.Age);

                if (piece.IsResting) Kick(piece);
                else Fly(piece, delta);
            }
        }

        private void Fly(Piece piece, float delta)
        {
            piece.Velocity.y -= Gravity * delta;
            var position = piece.Item.position + piece.Velocity * delta;
            piece.Item.Rotate(piece.Axis, piece.Spin * delta, Space.World);

            if (piece.Bleeding > 0)
            {
                piece.Bleeding -= delta;
                if (Random.value < delta * 26) Spray(position, piece.Velocity, 1, 1f, piece.Blood);
            }

            var floor = CombatService.FloorHeight + transform.localPosition.y + piece.Radius;
            if (position.y < floor && piece.Velocity.y < 0)
            {
                position.y = floor;
                var speed = -piece.Velocity.y;
                if (piece.Bleeding > 0) Stain(position, piece.Radius * Random.Range(1f, 1.8f) + .04f, piece.Blood);
                if (speed > 3) CombatSound.Play("splat", position, .35f);

                piece.Velocity = new Vector3(piece.Velocity.x * .55f, speed * .35f, piece.Velocity.z * .55f);
                piece.Spin *= .5f;
                piece.IsResting = speed < 1.5f;

                // On the floor the shadow is hidden under it
                if (piece.IsResting) piece.Item.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            piece.Item.position = position;
        }

        /// <summary>
        /// The player pushes the pieces when walking over them
        /// </summary>
        private void Kick(Piece piece)
        {
            if (_player == null) return;

            var offset = piece.Item.position - _player.position;
            offset.y = 0;
            if (offset.sqrMagnitude < KickDistance * KickDistance)
                Push(piece, offset.normalized * Random.Range(1f, 2.5f) + Vector3.up * Random.Range(1f, 2f));
        }

        private static void Push(Piece piece, Vector3 velocity)
        {
            piece.Velocity = velocity;
            piece.Spin = Random.Range(200f, 700f);
            piece.IsResting = false;
        }

        private void OnExploded(Vector3 point, float radius, Damage damage)
        {
            foreach (var piece in _pieces)
            {
                var offset = piece.Item.position - point;
                offset.y = 0;
                if (offset.magnitude < radius)
                    Push(piece, offset.normalized * Random.Range(2f, 5f) + Vector3.up * Random.Range(2f, 5f));
            }
        }

        private void Remove(int index)
        {
            Destroy(_pieces[index].Item.gameObject);
            _pieces.RemoveAt(index);
        }

        #endregion Pieces
    }
}

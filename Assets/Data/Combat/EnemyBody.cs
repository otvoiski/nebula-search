using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Body made of parts that move by code and can come off
    /// </summary>
    public class EnemyBody : MonoBehaviour
    {
        private const float FlashTime = .05f;

        // With a hit on each frame, the enemy would be always white
        private const float FlashDelay = .2f;

        private class Part
        {
            public Transform Item;
            public Renderer Renderer;
            public CombatArt.PartModel Model;
            public float Side;
        }

        private readonly List<Part> _parts = new List<Part>();
        private Transform _upper;
        private Material _material;
        private float _step;
        private float _flash;
        private float _lastFlash = -1;
        private int _legs;
        private bool _isFlashing;

        /// <summary>
        /// Distance walked on each frame, that moves the legs
        /// </summary>
        public float Speed { get; set; }

        /// <summary>
        /// 0 at rest, 1 on the strongest point of the attack
        /// </summary>
        public float Attack { get; set; }

        /// <summary>
        /// Extra size of the soft parts, before they burst
        /// </summary>
        public float Swelling { get; set; }

        public int Count => _parts.Count;

        /// <summary>
        /// 1 with all the legs
        /// </summary>
        public float Legs => _legs == 0 ? 1 : (float)_parts.Count(IsLeg) / _legs;

        public static EnemyBody Create(Transform parent, string name, float scale, bool isElite = false)
        {
            var body = new GameObject("Body").AddComponent<EnemyBody>();
            body.transform.SetParent(parent, false);
            body._material = isElite ? CombatArt.Elite : CombatArt.Material;
            body.transform.localScale = Vector3.one * scale;

            // The upper parts move together, and the legs stay on the floor
            body._upper = new GameObject("Upper").transform;
            body._upper.SetParent(body.transform, false);

            foreach (var model in CombatArt.GetBody(name).Parts)
            {
                var part = new Part { Model = model, Side = Mathf.Sign(model.Position.x) };
                part.Item = CombatArt.Create(IsLeg(part) ? body.transform : body._upper, model.Name, CombatArt.GetMesh(model.Mesh)).transform;
                part.Item.localPosition = model.Position;
                part.Renderer = part.Item.GetComponent<Renderer>();
                part.Renderer.sharedMaterial = body._material;
                body._parts.Add(part);
            }

            body._legs = body._parts.Count(IsLeg);
            body._step = Random.value * 10;
            return body;
        }

        private static bool IsLeg(Part part)
        {
            return part.Model.Moves == "Leg" || part.Model.Moves == "Stride";
        }

        public bool Has(string moves)
        {
            return _parts.Any(x => x.Model.Moves == moves);
        }

        private void Update()
        {
            UpdateFlash();

            _step += Speed * Time.deltaTime * 3.2f / transform.localScale.x;
            var walk = Mathf.Clamp01(Speed);
            _upper.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(_step)) * .035f * walk) + Vector3.forward * (Attack * .12f);

            foreach (var part in _parts)
                Move(part, walk);
        }

        private void Move(Part part, float walk)
        {
            var angle = _step + part.Model.Phase * Mathf.PI * 2;
            var swing = Mathf.Sin(angle) * walk;
            var idle = Mathf.Sin(Time.time * 2.2f + part.Model.Phase * 5);

            switch (part.Model.Moves)
            {
                case "Leg":
                    part.Item.localRotation = Quaternion.Euler(0, swing * 24, Mathf.Max(0, Mathf.Cos(angle)) * walk * 16 * part.Side);
                    break;

                case "Stride":
                    part.Item.localRotation = Quaternion.Euler(swing * 32, 0, 0);
                    break;

                case "Arm":
                    part.Item.localRotation = Quaternion.Euler(-swing * 20 + idle * 4 - Attack * 95, 0, 0);
                    break;

                case "Wing":
                    part.Item.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 55 + part.Model.Phase) * 38 * part.Side);
                    break;

                case "Head":
                    part.Item.localRotation = Quaternion.Euler(idle * 5 + Attack * 22, idle * 6, 0);
                    break;

                case "Jaw":
                    part.Item.localRotation = Quaternion.Euler((idle + 1) * 5 + Attack * 30, 0, 0);
                    break;

                case "Tail":
                    part.Item.localRotation = Quaternion.Euler(-Attack * 25, Mathf.Sin(_step * .5f + Time.time) * 12, 0);
                    break;

                case "Sac":
                    part.Item.localScale = Vector3.one * (1 + idle * .05f + Swelling * .35f);
                    break;

                case "Body" when Swelling > 0:
                    part.Item.localScale = Vector3.one * (1 + Swelling * .3f);
                    break;
            }
        }

        public void Flash(float time = FlashTime)
        {
            if (Time.time - _lastFlash < FlashDelay && time <= FlashTime) return;
            _lastFlash = Time.time;
            _flash = Mathf.Max(_flash, time);
            SetFlashing(true);
        }

        private void UpdateFlash()
        {
            if (!_isFlashing) return;

            _flash -= Time.deltaTime;
            if (_flash <= 0) SetFlashing(false);
        }

        private void SetFlashing(bool isFlashing)
        {
            if (_isFlashing == isFlashing) return;
            _isFlashing = isFlashing;

            foreach (var part in _parts)
                part.Renderer.sharedMaterial = isFlashing ? CombatArt.Flash : _material;
        }

        /// <summary>
        /// Take off one part, the armor first. Returns null when only the ones that keep it alive are left
        /// </summary>
        public Transform TakeLoose(out string moves)
        {
            moves = null;
            var loose = _parts
                .Where(x => x.Model.Loose && x.Model.Moves != "Head")
                .OrderByDescending(x => x.Model.Moves == "Armor")
                .ThenBy(_ => Random.value)
                .FirstOrDefault();
            if (loose == null) return null;

            moves = loose.Model.Moves;
            _parts.Remove(loose);
            return Release(loose);
        }

        /// <summary>
        /// Take off everything
        /// </summary>
        public List<Transform> TakeAll()
        {
            var items = _parts.Select(Release).ToList();
            _parts.Clear();
            return items;
        }

        private Transform Release(Part part)
        {
            part.Renderer.sharedMaterial = _material;
            part.Item.SetParent(null, true);
            return part.Item;
        }
    }
}

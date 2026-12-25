using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Model of an object of the map that is close to the player
    /// </summary>
    public class WorldObjectView : MonoBehaviour
    {
        private const float ShakeTime = .18f;

        private MeshFilter _mesh;
        private Collider _collider;
        private float _shake;
        private Vector3 _scale;

        public WorldObject Object { get; private set; }

        public static WorldObjectView Create(WorldObject item, Transform parent)
        {
            var model = WorldModels.Create(item.Model, parent);
            model.transform.SetPositionAndRotation(item.Position, Quaternion.Euler(0, item.Angle, 0));
            model.transform.localScale = Vector3.one * item.Scale;

            var view = model.AddComponent<WorldObjectView>();
            view.Object = item;
            view._scale = model.transform.localScale;
            view._mesh = model.GetComponent<MeshFilter>();
            view.CreateCollider(item);
            if (item.Node != null) item.Node.Changed += view.Refresh;
            view.Refresh();

            // Only what shakes needs to be updated
            view.enabled = false;
            return view;
        }

        private void CreateCollider(WorldObject item)
        {
            var radius = WorldModels.GetRadius(item.Model);
            if (radius <= 0) return;

            // Tall enough so the player never climbs it
            var capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = Mathf.Max(2, radius * 2 + 1);
            capsule.center = Vector3.up * capsule.height / 2;
            _collider = capsule;
        }

        private void OnDestroy()
        {
            if (Object?.Node != null) Object.Node.Changed -= Refresh;
        }

        private void Update()
        {
            _shake -= Time.deltaTime;
            var power = Mathf.Max(0, _shake / ShakeTime);
            var wave = Mathf.Sin(power * Mathf.PI * 2) * .12f * power;
            transform.localScale = Vector3.Scale(_scale, new Vector3(1 + wave, 1 - wave, 1 + wave));
            if (_shake <= 0) enabled = false;
        }

        /// <summary>
        /// Small answer to a hit
        /// </summary>
        public void Shake()
        {
            _shake = ShakeTime;
            enabled = true;
        }

        public void Refresh()
        {
            switch (Object.Kind)
            {
                case WorldObjectKind.Resource:
                    // It gets smaller while it's collected
                    var isEmpty = Object.Node.Amount == 0;
                    var rest = Mathf.Lerp(.65f, 1, (float)Object.Node.Amount / Object.Node.MaxAmount);
                    _scale = Vector3.one * Object.Scale * rest;
                    transform.localScale = _scale;
                    gameObject.SetActive(!isEmpty);
                    break;

                case WorldObjectKind.Crate:
                    _mesh.sharedMesh = WorldModels.GetMesh(Object.IsUsed ? "CrateOpen" : "Crate");
                    break;

                case WorldObjectKind.Beacon:
                    _mesh.sharedMesh = WorldModels.GetMesh(Object.IsUsed ? "BeaconOn" : "Beacon");
                    SetLight(Object.IsUsed, new Color(.3f, 1f, .6f));
                    break;

                case WorldObjectKind.Monolith:
                    SetLight(true, Object.IsUsed ? new Color(.4f, .9f, 1f) : new Color(.7f, .3f, 1f));
                    break;

                case WorldObjectKind.Log:
                    _mesh.sharedMesh = WorldModels.GetMesh(Object.IsUsed ? "BlackBoxOff" : "BlackBox");
                    break;
            }
        }

        private void SetLight(bool isOn, Color color)
        {
            var item = GetComponentInChildren<Light>(true);
            if (item == null)
            {
                item = new GameObject("Light").AddComponent<Light>();
                item.transform.SetParent(transform, false);
                item.transform.localPosition = Vector3.up * 2;
                item.range = 7;
                item.intensity = 1.6f;
                item.shadows = LightShadows.None;
            }

            item.color = color;
            item.gameObject.SetActive(isOn);
        }
    }
}

using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Ball of fire or smoke that grows, changes its color and disappears
    /// </summary>
    public class PuffEffectService : MonoBehaviour
    {
        private static readonly int _colorId = Shader.PropertyToID("_Color");
        private static readonly int _emissionId = Shader.PropertyToID("_EmissionColor");
        private static UnityEngine.Material _material;
        private static UnityEngine.Material _solidMaterial;

        private Vector3 _speed;
        private Color _from;
        private Color _to;
        private float _startSize;
        private float _endSize;
        private float _duration;
        private float _time;

        /// <summary>
        /// Color without light, that always exists on the build
        /// </summary>
        public static UnityEngine.Material Material
        {
            get
            {
                if (_material == null) _material = new UnityEngine.Material(Shader.Find("Sprites/Default"));
                return _material;
            }
        }

        /// <summary>
        /// It has depth, so it gets the black outline of the game
        /// </summary>
        private static UnityEngine.Material SolidMaterial
        {
            get
            {
                if (_solidMaterial == null) _solidMaterial = Resources.Load<UnityEngine.Material>("Effects/Puff");
                return _solidMaterial;
            }
        }

        public static GameObject CreateShape(PrimitiveType type, string name, Color color, Vector3 position, Vector3 scale)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;

            // Destroy only works at the end of the frame, and it can't be hit until there
            var itemCollider = item.GetComponent<Collider>();
            itemCollider.enabled = false;
            Destroy(itemCollider);

            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = SolidMaterial;
            SetColor(item.GetComponent<Renderer>(), color);
            return item;
        }

        public static void Play(Vector3 position, Vector3 speed, Color from, Color to, float startSize, float endSize, float duration)
        {
            var puff = CreateShape(PrimitiveType.Sphere, "Puff", from, position, Vector3.one * startSize).AddComponent<PuffEffectService>();
            puff._speed = speed;
            puff._from = from;
            puff._to = to;
            puff._startSize = startSize;
            puff._endSize = endSize;
            puff._duration = duration;
        }

        /// <summary>
        /// Fire to all sides
        /// </summary>
        public static void Burst(Vector3 position, float radius)
        {
            for (var i = 0; i < 14; i++)
            {
                var direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y);
                Play(position, direction * (radius * Random.Range(1.2f, 2.4f)), new Color(1f, .8f, .3f), new Color(.25f, .1f, .08f),
                    radius * .3f, radius * .1f, Random.Range(.3f, .55f));
            }
        }

        private static void SetColor(Renderer renderer, Color color)
        {
            // Change only this object, the material is shared
            color.a = 1;
            var block = new MaterialPropertyBlock();
            block.SetColor(_colorId, color);
            block.SetColor(_emissionId, color * .7f);
            renderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            _time += Time.deltaTime / _duration;
            if (_time >= 1)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += _speed * Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Lerp(_startSize, _endSize, _time);
            SetColor(GetComponent<Renderer>(), Color.Lerp(_from, _to, _time));
        }
    }
}

using Assets.Data.World;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Creates everything of the combat by code, on the scene that has a player
    /// </summary>
    public class CombatHandler : MonoBehaviour
    {
        private static Transform _root;

        /// <summary>
        /// Parent of the enemies, shots and pieces. It's created again if the scene changed
        /// </summary>
        public static Transform Root
        {
            get
            {
                if (_root == null) _root = new GameObject("Combat").transform;
                return _root;
            }
        }

        private void Start()
        {
            var player = GameObject.FindWithTag("Player");
            var view = GameObject.Find(ViewHandler.NAME);
            if (player == null || view == null || Camera.main == null) return;

            CombatArt.Preload();
            Root.gameObject.AddComponent<CombatSound>();
            Root.gameObject.AddComponent<GoreService>();
            Root.gameObject.AddComponent<EffectService>();
            Camera.main.gameObject.AddComponent<CombatCamera>();

            var combat = player.AddComponent<PlayerCombatService>();
            player.AddComponent<FoodService>();
            var hud = CombatHudService.Create(view.transform.Find("MainScreen/HUD"), combat);

            // Lives with the interface, because the messages need it
            hud.gameObject.AddComponent<LossService>();
            Root.gameObject.AddComponent<WaveService>();
            Root.gameObject.AddComponent<AlertService>();
            Root.gameObject.AddComponent<RoamService>();
            Root.gameObject.AddComponent<CombatProgress>();
        }
    }
}

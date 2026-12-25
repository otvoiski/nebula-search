using System.Collections.Generic;
using Assets.Data.Combat;
using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// Part of the interface that shows the map with its places. Used on the corner and on the whole map
    /// </summary>
    public class MapView : MonoBehaviour
    {
        private const float MarkSize = 18;
        private const float WholeMap = WorldMap.Size * 2;

        private readonly List<Image> _marks = new List<Image>();
        private RawImage _image;
        private RectTransform _content;
        private Image _player;
        private float _size;
        private float _range;
        private float _playerSize;
        private int _used;

        /// <summary>
        /// The range is how many units of the world fit on the size
        /// </summary>
        public static MapView Create(Transform parent, string name, float size, float range)
        {
            var view = PixelUi.Create(parent, name).gameObject.AddComponent<MapView>();
            view._size = size;
            view._range = range;

            // Both are multiples of the icon. The whole map has much more around the player
            view._playerSize = range < WholeMap ? 20 : 30;
            view._image = PixelUi.Create(view.transform, "Image").gameObject.AddComponent<RawImage>();
            view._image.raycastTarget = false;
            view._content = PixelUi.Create(view.transform, "Marks");
            view._player = PixelUi.CreateIcon(view.transform, "Player", PixelUi.GetSprite("World/MapPlayer"));
            return view;
        }

        public void Show(MapTexture map, Vector3 center)
        {
            map.Update();

            var part = _range / (WorldMap.Size * 2);
            var middle = MapTexture.GetPoint(center);
            _image.texture = map.Texture;
            _image.uvRect = new Rect(middle.x - part / 2, middle.y - part / 2, part, part);

            _used = 0;
            var world = WorldService.Instance;
            foreach (var point in world.Map.Points)
            {
                if (point.Kind == PointKind.Beacon || !world.Discovery.IsSeen(point.Position.x, point.Position.z)) continue;
                AddMark(GetIcon(point.Kind), point.Position, center);
            }

            // The beacons are always there, because they are the way
            foreach (var beacon in world.Map.Beacons)
                AddMark(beacon.IsUsed ? "MapBeaconOn" : "MapBeacon", beacon.Position, center);

            var supply = WorldEventService.Instance.Supply;
            if (supply != null && !supply.IsUsed) AddMark("MapSupply", supply.Position, center);

            var ship = ShipService.Instance;
            if (!ship.IsInOrbit) AddMark("MapShip", ship.Center, center);

            // On the border, because the radar only knows the side
            var alert = AlertService.Instance;
            if (alert != null && alert.IsComing) AddMark("MapHorde", center + alert.Side * (_range * .42f), center);

            for (var i = _used; i < _marks.Count; i++) _marks[i].gameObject.SetActive(false);

            var player = world.Player;
            _player.gameObject.SetActive(player != null && Place(_player.rectTransform, player.position, center, _playerSize, true));
            if (player != null)
                _player.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 - player.eulerAngles.y);
        }

        private static string GetIcon(PointKind kind)
        {
            switch (kind)
            {
                case PointKind.Nest: return "MapNest";
                case PointKind.SmallWreck:
                case PointKind.BigWreck: return "MapWreck";
                case PointKind.Monolith: return "MapMonolith";
                case PointKind.Meteor:
                case PointKind.CrystalGarden:
                case PointKind.MushroomRing: return "MapOre";
                default: return "MapPoint";
            }
        }

        private void AddMark(string icon, Vector3 position, Vector3 center)
        {
            if (_used == _marks.Count) _marks.Add(PixelUi.CreateIcon(_content, "Mark", null));
            var mark = _marks[_used];
            var isInside = Place(mark.rectTransform, position, center, MarkSize);
            mark.gameObject.SetActive(isInside);
            if (!isInside) return;
            mark.sprite = PixelUi.GetSprite($"World/{icon}");
            _used++;
        }

        /// <summary>
        /// False when it's out of the image, unless it needs to stay on the border
        /// </summary>
        private bool Place(RectTransform item, Vector3 position, Vector3 center, float size, bool isAlwaysShown = false)
        {
            // Whole numbers keep the pixels sharp
            var x = Mathf.Round((center.x - position.x) / _range * _size);
            var y = Mathf.Round((center.z - position.z) / _range * _size);
            var limit = (_size - size) / 2;
            if (isAlwaysShown)
            {
                // It turns, so the corners need more space
                limit = Mathf.Floor((_size - size * 1.42f) / 2);
                x = Mathf.Clamp(x, -limit, limit);
                y = Mathf.Clamp(y, -limit, limit);
            }
            else if (Mathf.Abs(x) > limit || Mathf.Abs(y) > limit) return false;

            item.anchorMin = item.anchorMax = item.pivot = new Vector2(.5f, .5f);
            item.anchoredPosition = new Vector2(x, y);
            item.sizeDelta = new Vector2(size, size);
            return true;
        }
    }
}

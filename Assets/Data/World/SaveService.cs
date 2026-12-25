using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using UnityEngine.InputSystem;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// Writes and reads the game. F5 saves and F9 loads the newest file
    /// </summary>
    public class SaveService : MonoBehaviour
    {
        public const string ManualFile = "game.json";
        public const string AutoFile = "auto.json";
        private const string OldAutoFile = "auto-old.json";
        private const float AutoInterval = 150;

        private static readonly List<ISaveable> _saveables = new List<ISaveable>();
        private static readonly Dictionary<string, string> _waiting = new Dictionary<string, string>();

        private InputAction _saveKey;
        private InputAction _loadKey;
        private float _timer;
        private bool _isFirstAuto = true;

        public static SaveService Instance { get; private set; }

        /// <summary>
        /// Folder of the files, that the tests change to not touch the game of the player
        /// </summary>
        public static string Folder { get; set; }

        public bool IsLoading { get; private set; }

        /// <summary>
        /// After everything was read
        /// </summary>
        public event Action Loaded;

        private static string GetPath(string file) => Path.Combine(Folder ?? Path.Combine(Application.persistentDataPath, "Saves"), file);

        public static bool HasSave => GetNewest() != null;

        /// <summary>
        /// Add someone with data to save. If the game was already loaded, its data comes now
        /// </summary>
        public static void Register(ISaveable item)
        {
            if (!_saveables.Contains(item)) _saveables.Add(item);
            if (!_waiting.TryGetValue(item.SaveKey, out var json)) return;
            _waiting.Remove(item.SaveKey);
            item.Load(json);
        }

        public static void Unregister(ISaveable item) => _saveables.Remove(item);

        private void Awake()
        {
            Instance = this;
            _waiting.Clear();
            _saveKey = new InputAction("Save", InputActionType.Button, "<Keyboard>/f5");
            _loadKey = new InputAction("Load", InputActionType.Button, "<Keyboard>/f9");
            _saveKey.performed += _ => SaveGame();
            _loadKey.performed += _ => LoadGame();
        }

        private void Start()
        {
            if (!Application.isBatchMode && HasSave)
                Toast.ShowToast(ToastType.Info, Locale.Translate["Save"]["Title"], Locale.Translate["Save"]["CanLoad"]);
        }

        private void OnEnable()
        {
            _saveKey.Enable();
            _loadKey.Enable();
        }

        private void OnDisable()
        {
            _saveKey.Disable();
            _loadKey.Disable();
        }

        private void OnDestroy()
        {
            _saveKey.Dispose();
            _loadKey.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // The tests never write on the folder of the player
            if (Application.isBatchMode || IsLoading) return;

            _timer += Time.deltaTime;
            if (_timer < AutoInterval) return;
            _timer = 0;
            AutoSave();
        }

        #region Files

        public bool SaveGame() => SaveGame(ManualFile);

        public bool SaveGame(string file)
        {
            if (IsLoading) return false;

            try
            {
                Write(file, JsonUtility.ToJson(Create()));
                Toast.ShowToast(ToastType.Success, Locale.Translate["Save"]["Title"], Locale.Translate["Save"]["Saved"]);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Toast.Exception(e);
                return false;
            }
        }

        private void AutoSave()
        {
            try
            {
                // Keep the last one of the other time that the game was opened
                if (_isFirstAuto && File.Exists(GetPath(AutoFile))) File.Copy(GetPath(AutoFile), GetPath(OldAutoFile), true);
                _isFirstAuto = false;
                Write(AutoFile, JsonUtility.ToJson(Create()));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Another file is written first, so a problem never destroys the saved game
        /// </summary>
        private static void Write(string file, string text)
        {
            var path = GetPath(file);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".new", text);
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + ".new", path);
        }

        private static string GetNewest()
        {
            return new[] { ManualFile, AutoFile }
                .Where(x => File.Exists(GetPath(x)))
                .OrderByDescending(x => File.GetLastWriteTimeUtc(GetPath(x)))
                .FirstOrDefault();
        }

        public bool LoadGame() => LoadGame(GetNewest());

        public bool LoadGame(string file)
        {
            if (IsLoading) return false;

            if (file == null || !File.Exists(GetPath(file)))
            {
                Toast.ShowToast(ToastType.Warning, Locale.Translate["Save"]["Title"], Locale.Translate["Save"]["Missing"]);
                return false;
            }

            try
            {
                var save = JsonUtility.FromJson<SaveModel>(File.ReadAllText(GetPath(file)));
                if (save == null || save.Version != SaveModel.CurrentVersion || save.Seed != WorldService.Instance.Map.Seed)
                {
                    Toast.ShowToast(ToastType.Error, Locale.Translate["Save"]["Title"], Locale.Translate["Save"]["Old"]);
                    return false;
                }

                StartCoroutine(Read(save));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Toast.Exception(e);
                return false;
            }
        }

        #endregion Files

        private static Transform FindMap()
        {
            // There can be another one inside of the interface
            return WorldService.Instance.gameObject.scene.GetRootGameObjects().First(x => x.name == "Map").transform;
        }

        #region Save

        private static SaveModel Create()
        {
            var world = WorldService.Instance;
            var save = new SaveModel
            {
                Date = DateTime.Now.ToString("s"),
                Seed = world.Map.Seed,
                Day = DayService.Instance.Day,
                Time = DayService.Instance.Time,
                Player = world.Player.position,
                Xp = GameHandler.Progress.Xp,
                Seen = world.Discovery.Save(),
                Objectives = ObjectiveService.Instance.Save(),
                Totals = GameHandler.Progress.Totals.Select(x => new SaveModel.Amount { Name = x.Key, Value = x.Value }).ToList(),
                Inventory = GameHandler.Inventory.Items.Select(x => new SaveModel.Amount { Name = $"{x.Key}", Value = x.Value }).ToList(),
                Extras = _saveables.Select(x => new SaveModel.Extra { Key = x.SaveKey, Json = x.Save() }).ToList()
            };

            // Only what changed, the rest comes from the seed
            foreach (var item in world.Map.GetCreatedObjects())
            {
                if (item.Node != null && !item.Node.IsTemporary && item.Node.Amount < item.Node.MaxAmount)
                    save.Nodes.Add(new SaveModel.Node { Id = item.Id, Amount = item.Node.Amount, Day = item.Node.DepletedDay, Chunk = WorldMap.GetChunkNumber(item.Position) });
                if (item.IsUsed) save.Used.Add(item.Id);
            }

            foreach (var machine in FindMap().GetComponentsInChildren<MachineService>())
            {
                save.Machines.Add(new SaveModel.Machine
                {
                    Item = machine.Type.name,
                    Position = machine.transform.position,
                    Angle = machine.transform.eulerAngles.y,
                    ProcessTime = machine.ProcessTime,
                    Buffer = machine.Buffer,
                    Amount = machine.Amount,
                    Extras = machine.GetComponents<ISaveable>().Select(x => new SaveModel.Extra { Key = x.SaveKey, Json = x.Save() }).ToList()
                });
            }

            return save;
        }

        #endregion Save

        #region Load

        private IEnumerator Read(SaveModel save)
        {
            IsLoading = true;

            var world = WorldService.Instance;
            WorldEventService.Instance.End();
            DayService.Instance.Set(save.Day, save.Time);
            GameHandler.Progress.Set(save.Xp, save.Totals.Select(x => new KeyValuePair<string, int>(x.Name, x.Value)));
            GameHandler.Inventory.Set(ReadInventory(save));
            ObjectiveService.Instance.Load(save.Objectives);
            world.Discovery.Load(save.Seen);
            ReadMap(save, world.Map);
            world.Reload();
            world.MovePlayer(save.Player);

            var map = FindMap();
            foreach (var machine in map.GetComponentsInChildren<MachineService>())
            {
                // They still exist until the end of the frame, and the new ones can't connect to them
                machine.gameObject.SetActive(false);
                Destroy(machine.gameObject);
            }

            var machines = CreateMachines(save, map);

            // The machines set their values on the Start
            yield return null;
            foreach (var (machine, saved) in machines)
            {
                if (machine == null) continue;
                machine.ProcessTime = saved.ProcessTime;
                machine.Buffer = saved.Buffer;
                machine.Amount = saved.Amount;
                foreach (var item in machine.GetComponents<ISaveable>())
                {
                    var extra = saved.Extras.FirstOrDefault(x => x.Key == item.SaveKey);
                    if (extra != null) item.Load(extra.Json);
                }
            }

            _waiting.Clear();
            foreach (var extra in save.Extras)
            {
                var item = _saveables.FirstOrDefault(x => x.SaveKey == extra.Key);
                if (item != null) item.Load(extra.Json);
                else _waiting[extra.Key] = extra.Json;
            }

            _timer = 0;
            IsLoading = false;
            Toast.ShowToast(ToastType.Success, Locale.Translate["Save"]["Title"], Locale.Translate["Save"]["Loaded"]);
            Loaded?.Invoke();
        }

        private static IEnumerable<KeyValuePair<Material, int>> ReadInventory(SaveModel save)
        {
            foreach (var item in save.Inventory)
                if (System.Enum.TryParse<Material>(item.Name, out var material))
                    yield return new KeyValuePair<Material, int>(material, item.Value);
        }

        private static void ReadMap(SaveModel save, WorldMap map)
        {
            // The chunks need to exist to receive the resources
            foreach (var chunk in save.Nodes.Select(x => x.Chunk).Distinct()) map.GetObjects(WorldMap.GetChunk(chunk));

            var nodes = save.Nodes.ToDictionary(x => x.Id);
            var used = new HashSet<int>(save.Used);
            foreach (var item in map.GetCreatedObjects().Concat(map.PointObjects))
            {
                item.IsUsed = used.Contains(item.Id);
                if (item.Node == null || item.Node.IsTemporary) continue;
                if (nodes.TryGetValue(item.Id, out var node)) item.Node.Set(node.Amount, node.Day);
                else if (item.Node.Amount < item.Node.MaxAmount) item.Node.Set(item.Node.MaxAmount, 0);
            }
        }

        private static List<(MachineService, SaveModel.Machine)> CreateMachines(SaveModel save, Transform map)
        {
            var machines = new List<(MachineService, SaveModel.Machine)>();
            var types = Resources.LoadAll<MachineModel>("Items").GroupBy(x => x.name).ToDictionary(x => x.Key, x => x.First());
            foreach (var saved in save.Machines)
            {
                if (!types.TryGetValue(saved.Item, out var type) || type.Prefab == null) continue;

                // The Awake needs the type, so it only turns on after having it
                var holder = new GameObject("Holder");
                holder.SetActive(false);
                var item = Instantiate(type.Prefab, saved.Position, Quaternion.Euler(0, saved.Angle, 0), holder.transform);
                var service = item.GetComponent<MachineService>();
                if (service == null) service = item.AddComponent<MachineService>();
                service.Type = type;
                service.enabled = true;
                item.transform.SetParent(map, true);
                Destroy(holder);
                machines.Add((service, saved));
            }

            return machines;
        }

        #endregion Load
    }
}

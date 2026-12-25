using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// The file of the saved game
    /// </summary>
    [Serializable]
    public class SaveModel
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string Date;
        public int Seed;
        public int Day;
        public float Time;
        public Vector3 Player;
        public int Xp;
        public string Seen;
        public ObjectiveService.Saved Objectives;
        public List<Amount> Totals = new List<Amount>();
        public List<Amount> Inventory = new List<Amount>();
        public List<Node> Nodes = new List<Node>();
        public List<int> Used = new List<int>();
        public List<Machine> Machines = new List<Machine>();
        public List<Extra> Extras = new List<Extra>();

        [Serializable]
        public class Amount
        {
            public string Name;
            public int Value;
        }

        [Serializable]
        public class Node
        {
            public int Id;
            public int Chunk;
            public int Amount;
            public int Day;
        }

        [Serializable]
        public class Machine
        {
            public string Item;
            public Vector3 Position;
            public float Angle;
            public float ProcessTime;
            public int Buffer;
            public int Amount;
            public List<Extra> Extras = new List<Extra>();
        }

        [Serializable]
        public class Extra
        {
            public string Key;
            public string Json;
        }
    }
}

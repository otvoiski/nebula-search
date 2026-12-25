using System;
using System.Collections.Generic;

namespace Assets.Data.Model
{
    /// <summary>
    /// What a machine makes, from what, and in how many seconds
    /// </summary>
    [Serializable]
    public class RecipeModel
    {
        public int Time;
        public List<MachineModel.ResourcesToBuildObject> Inputs = new List<MachineModel.ResourcesToBuildObject>();
        public List<MachineModel.ResourcesToBuildObject> Outputs = new List<MachineModel.ResourcesToBuildObject>();
    }
}

using System.Collections.Generic;
using System.Reflection;
using ICities;

[assembly: AssemblyVersion("3.0.0.0")]

// Our own mod Select takes the place of Move It, and brings a small file with the names that other mods look for in Move It. This is such a
// file with only what matters to our mod. There is no part for our objects in it.
namespace MoveIt
{
    public class SelectInstead : IUserMod
    {
        public string Name { get { return "The names of Move It"; } }
        public string Description { get { return "For the tests"; } }
    }

    public abstract class Instance
    {
        protected Instance(InstanceID id) { this.id = id; }
        public InstanceID id { get; set; }
    }

    public class MoveableProp : Instance { public MoveableProp(InstanceID id) : base(id) { } }

    public abstract class Action { public static HashSet<Instance> selection = new HashSet<Instance>(); }

    public class MoveItTool : ToolBase { }
}

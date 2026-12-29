namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Is the game's current tool while the panel is open, so none of its own tools answers to the mouse in the city. What the mouse does is
    /// decided by the <see cref="Hand"/>.
    /// </summary>
    public sealed class ObjectTool : ToolBase
    {
        protected override void Awake()
        {
            base.Awake();
            // Unity turns a new tool on at once, and that would put away the one the player is using.
            enabled = false;
        }

        protected override void OnToolLateUpdate() { OverrideInfoMode = false; }

        /// <summary>Lets no other tool answer to the mouse in the city.</summary>
        /// <param name="tool">The one that was used the last time, or null.</param>
        public static void Take(ref ObjectTool tool)
        {
            ToolController tools = ToolsModifierControl.toolController;
            if (tools == null) return;
            if (tool == null) tool = tools.gameObject.AddComponent<ObjectTool>();
            WorldInfoPanel.HideAllWorldInfoPanels();
            tools.CurrentTool = tool;
        }

        /// <summary>Whether the player has taken another tool since then.</summary>
        public bool IsLost { get { ToolController tools = ToolsModifierControl.toolController; return tools != null && tools.CurrentTool != this; } }

        /// <summary>Gives the mouse back to the game.</summary>
        public void Leave() { if (!IsLost) ToolsModifierControl.SetTool<DefaultTool>(); }
    }
}

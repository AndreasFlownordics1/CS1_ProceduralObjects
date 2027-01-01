using ICities;

/// <summary>A mod that does nothing. The game makes parts of all mods again when it is turned on or off.</summary>
public class AnotherMod : IUserMod
{
    public string Name { get { return "Another mod"; } }
    public string Description { get { return "For the tests"; } }
}

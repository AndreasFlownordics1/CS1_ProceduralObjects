using ICities;

namespace CS1ProceduralObjects
{
    /// <summary>The game tells us here when a city is read and saved. It does so on the thread of the simulation.</summary>
    public class Storing : SerializableDataExtensionBase
    {
        private IStorage _city;

        public override void OnCreated(ISerializableData serializableData)
        {
            base.OnCreated(serializableData);
            _city = new GameStorage(serializableData);
        }

        public override void OnLoadData() { City.Read(_city); }

        public override void OnSaveData() { City.Write(_city); }

        /// <summary>The game makes all of these again when any mod is turned on or off in an open city. Changes are put in the city's data first, to be sure.</summary>
        public override void OnReleased()
        {
            City.Write(_city);
            base.OnReleased();
        }
    }

    /// <summary>What the game keeps for mods in the open city. A name that nobody writes to stays as it was, also when the city is saved.</summary>
    internal sealed class GameStorage : IStorage
    {
        private readonly ISerializableData _data;

        public GameStorage(ISerializableData data) { _data = data; }

        public string[] Names() { return _data.EnumerateData(); }
        public byte[] Load(string name) { return _data.LoadData(name); }
        public void Save(string name, byte[] data) { _data.SaveData(name, data); }
        public void Erase(string name) { _data.EraseData(name); }
    }
}

namespace GameSvr.Scripting
{
    public interface IValueProvider
    {
        IReadOnlyCollection<ValueTableDefinition> GetAll();

        bool TryGet(string tableKey, string section, string key, out string value);
    }
}

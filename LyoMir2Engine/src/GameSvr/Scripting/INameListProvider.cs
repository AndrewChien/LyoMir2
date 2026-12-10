namespace GameSvr.Scripting
{
    public interface INameListProvider
    {
        IReadOnlyCollection<NameListDefinition> GetAll();

        NameListDefinition GetByKey(string key);
    }
}

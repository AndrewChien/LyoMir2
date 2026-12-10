namespace GameSvr.Scripting
{
    public interface ITextFileProvider
    {
        IReadOnlyCollection<TextFileDefinition> GetAll();

        TextFileDefinition GetByKey(string key);
    }
}

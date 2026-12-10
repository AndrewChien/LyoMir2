namespace GameSvr.Scripting
{
    public interface IRecipeProvider
    {
        IReadOnlyCollection<RecipeDefinition> GetAll();

        RecipeDefinition GetByKey(string key);
    }
}

using SystemModule.Actors;

namespace ScriptSystem
{
    public interface IScriptParsers
    {
        IReadOnlyDictionary<string, int> ConditionCommandMap { get; }

        IReadOnlyDictionary<string, int> ExecutionCommandMap { get; }

        IReadOnlyDictionary<string, int> ConditionAliasMap { get; }

        IReadOnlyDictionary<string, int> ExecutionAliasMap { get; }

        void LoadScript(INormNpc NPC, string sPatch, string scriptName);

        void LoadScriptFile(INormNpc NPC, string sPatch, string sScritpName, bool boFlag);
    }
}

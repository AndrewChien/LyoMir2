using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/犀牛武士.txt
    /// Key：Drops/犀牛武士
    /// </summary>
    public sealed class Drops_犀牛武士_996abe14 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/犀牛武士");


            registry.Drops.Register(table);
        }
    }
}

using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/光明之龟.txt
    /// Key：Drops/光明之龟
    /// </summary>
    public sealed class Drops_光明之龟_2d587b2b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/光明之龟");


            registry.Drops.Register(table);
        }
    }
}

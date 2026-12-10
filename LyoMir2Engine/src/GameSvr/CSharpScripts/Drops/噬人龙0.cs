using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/噬人龙0.txt
    /// Key：Drops/噬人龙0
    /// </summary>
    public sealed class Drops_噬人龙0_94ef507e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/噬人龙0");


            registry.Drops.Register(table);
        }
    }
}

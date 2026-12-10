using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/噬人龙.txt
    /// Key：Drops/噬人龙
    /// </summary>
    public sealed class Drops_噬人龙_19743f38 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/噬人龙");


            registry.Drops.Register(table);
        }
    }
}

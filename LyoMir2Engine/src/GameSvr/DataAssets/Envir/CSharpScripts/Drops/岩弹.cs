using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/岩弹.txt
    /// Key：Drops/岩弹
    /// </summary>
    public sealed class Drops_岩弹_8b7e6ddf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/岩弹");


            registry.Drops.Register(table);
        }
    }
}

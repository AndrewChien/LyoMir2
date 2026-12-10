using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/爆炸龟.txt
    /// Key：Drops/爆炸龟
    /// </summary>
    public sealed class Drops_爆炸龟_1f9257fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/爆炸龟");


            registry.Drops.Register(table);
        }
    }
}

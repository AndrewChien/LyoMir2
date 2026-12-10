using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法飞燕.txt
    /// Key：Drops/魔法飞燕
    /// </summary>
    public sealed class Drops_魔法飞燕_e6f97363 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法飞燕");


            registry.Drops.Register(table);
        }
    }
}

using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫盗贼0.txt
    /// Key：Drops/地宫盗贼0
    /// </summary>
    public sealed class Drops_地宫盗贼0_da3bc062 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫盗贼0");


            registry.Drops.Register(table);
        }
    }
}

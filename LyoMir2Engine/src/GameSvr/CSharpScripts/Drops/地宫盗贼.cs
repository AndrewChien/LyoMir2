using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫盗贼.txt
    /// Key：Drops/地宫盗贼
    /// </summary>
    public sealed class Drops_地宫盗贼_3d4e39f8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫盗贼");


            registry.Drops.Register(table);
        }
    }
}

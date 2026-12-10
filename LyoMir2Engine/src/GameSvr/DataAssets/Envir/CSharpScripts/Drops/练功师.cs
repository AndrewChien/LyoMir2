using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/练功师.txt
    /// Key：Drops/练功师
    /// </summary>
    public sealed class Drops_练功师_91e32d02 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/练功师");


            registry.Drops.Register(table);
        }
    }
}

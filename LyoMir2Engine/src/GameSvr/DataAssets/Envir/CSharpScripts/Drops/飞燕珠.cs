using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕珠.txt
    /// Key：Drops/飞燕珠
    /// </summary>
    public sealed class Drops_飞燕珠_3968084d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕珠");


            registry.Drops.Register(table);
        }
    }
}

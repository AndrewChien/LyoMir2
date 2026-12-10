using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕珠0.txt
    /// Key：Drops/飞燕珠0
    /// </summary>
    public sealed class Drops_飞燕珠0_8ac51aab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕珠0");


            registry.Drops.Register(table);
        }
    }
}

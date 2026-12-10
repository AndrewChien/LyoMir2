using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/愤怒的狒狒.txt
    /// Key：Drops/愤怒的狒狒
    /// </summary>
    public sealed class Drops_愤怒的狒狒_0f0dc96f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/愤怒的狒狒");


            registry.Drops.Register(table);
        }
    }
}

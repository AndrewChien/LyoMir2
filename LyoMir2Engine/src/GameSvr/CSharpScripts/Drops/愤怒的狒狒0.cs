using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/愤怒的狒狒0.txt
    /// Key：Drops/愤怒的狒狒0
    /// </summary>
    public sealed class Drops_愤怒的狒狒0_cdb44444 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/愤怒的狒狒0");


            registry.Drops.Register(table);
        }
    }
}

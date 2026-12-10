using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/MedicalRat.txt
    /// Key：Drops/MedicalRat
    /// </summary>
    public sealed class Drops_MedicalRat_231e0f42 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/MedicalRat");


            registry.Drops.Register(table);
        }
    }
}

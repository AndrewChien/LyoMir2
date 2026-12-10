using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火法师.txt
    /// Key：Drops/业火法师
    /// </summary>
    public sealed class Drops_业火法师_245d607f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火法师");


            registry.Drops.Register(table);
        }
    }
}

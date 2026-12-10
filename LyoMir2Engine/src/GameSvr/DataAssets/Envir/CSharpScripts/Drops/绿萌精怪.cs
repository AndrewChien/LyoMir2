using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/绿萌精怪.txt
    /// Key：Drops/绿萌精怪
    /// </summary>
    public sealed class Drops_绿萌精怪_eae1bbcb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/绿萌精怪");


            registry.Drops.Register(table);
        }
    }
}

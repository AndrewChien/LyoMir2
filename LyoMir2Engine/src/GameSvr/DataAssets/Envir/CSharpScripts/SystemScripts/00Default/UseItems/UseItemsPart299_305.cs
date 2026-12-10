using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    [ScriptModule("SystemScripts/00Default/UseItems/Part299_305", false)]
    public sealed class UseItemsPart299_305 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerUseItem(299, OnUseItem299);
            registry.RegisterOnPlayerUseItem(300, OnUseItem300);
            registry.RegisterOnPlayerUseItem(301, OnUseItem301);
            registry.RegisterOnPlayerUseItem(302, OnUseItem302);
            registry.RegisterOnPlayerUseItem(303, OnUseItem303);
            registry.RegisterOnPlayerUseItem(304, OnUseItem304);
            registry.RegisterOnPlayerUseItem(305, OnUseItem305);
        }

        private static ScriptHookResult OnUseItem299(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.内尔族的灵药))
            {
                context.Api.GiveItem(player, "内尔族的灵药", 1);
                context.Api.Hint(player, "不能重复使用");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.内尔族的灵药, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem300(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "InDun_SD_SecR_1", 25, 31);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem301(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.黄金宗师祝福))
            {
                context.Api.GiveItem(player, "摩鲁的药剂(赤)", 1);
                context.Api.Hint(player, "不能与黄金古代宗师的祝福同时使用");
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.摩鲁的赤色药剂))
            {
                context.Api.GiveItem(player, "摩鲁的药剂(赤)", 1);
                context.Api.Hint(player, "不可重复使用该药剂");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.摩鲁的赤色药剂, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem302(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.摩鲁的青色药剂))
            {
                context.Api.GiveItem(player, "摩鲁的药剂(青)", 1);
                context.Api.Hint(player, "不能重复使用药剂或与黄金古代宗师的祝福同时使用");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.摩鲁的青色药剂, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem303(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.摩鲁的黄色药剂))
            {
                context.Api.GiveItem(player, "摩鲁的药剂(黄)", 1);
                context.Api.Hint(player, "不能重复使用药剂或与黄金古代宗师的祝福同时使用");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.摩鲁的黄色药剂, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem304(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            var hasDark = context.Api.HasBuff(player, BuffType.暗影侵袭);

            if (!hasDark && context.Api.HasBuff(player, BuffType.黄金宗师祝福))
            {
                context.Api.GiveItem(player, "古代宗师祝福", 1);
                context.Api.Hint(player, "不能与黄金古代宗师的祝福同时使用");
                return ScriptHookResult.Handled;
            }

            if (!hasDark && context.Api.HasBuff(player, BuffType.古代宗师祝福))
            {
                context.Api.GiveItem(player, "古代宗师祝福", 1);
                context.Api.Hint(player, "不能重复使用该物品");
                return ScriptHookResult.Handled;
            }

            context.Api.RemoveBuff(player, BuffType.暗影侵袭);
            context.Api.RemoveBuff(player, BuffType.黄金宗师祝福);
            context.Api.AddBuffFromSetBuffs(player, BuffType.古代宗师祝福, player, seconds: 1800);
            context.Api.Hint(player, "暗影侵袭蔓延出的力量暂时被完全压制");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem305(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            var hasDark = context.Api.HasBuff(player, BuffType.暗影侵袭);

            if (!hasDark && context.Api.HasBuff(player, BuffType.古代宗师祝福))
            {
                context.Api.GiveItem(player, "黄金古代宗师的祝福", 1);
                context.Api.Hint(player, "不能与古代宗师的祝福同时使用");
                return ScriptHookResult.Handled;
            }

            if (!hasDark && context.Api.HasBuff(player, BuffType.黄金宗师祝福))
            {
                context.Api.GiveItem(player, "黄金古代宗师的祝福", 1);
                context.Api.Hint(player, "不能重复使用该物品");
                return ScriptHookResult.Handled;
            }

            context.Api.RemoveBuff(player, BuffType.暗影侵袭);
            context.Api.RemoveBuff(player, BuffType.古代宗师祝福);
            context.Api.AddBuffFromSetBuffs(player, BuffType.黄金宗师祝福, player, seconds: 1800);
            context.Api.Hint(player, "暗影侵袭蔓延出的力量暂时被完全压制");
            return ScriptHookResult.Handled;
        }
    }
}

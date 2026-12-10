using GameSvr.Scripting;
using LomScripts.NPCs.MapQuestDef;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：MapQuest_def/QManage.txt 的 @OnTimer9 假人基础循环。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/TimerHooks")]
    public sealed class TimerHooks : IScriptModule
    {
        private const string OfflineRobotNameList = "QuestDiary/LEGM2.CC假人系统/假人名单列表.txt";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerTimer(9, OnTimer9);
        }

        private static ScriptHookResult OnTimer9(ScriptContext context, TPlayObject player, int timerIndex)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (!context.Api.NameListContains(OfflineRobotNameList, player.m_sCharName))
            {
                context.Api.ExpireTimer(player, 9);
                return ScriptHookResult.Handled;
            }

            var playerState = context.PlayerState ?? context.ForPlayer(player);
            if (playerState == null || !playerState.TryRead(out var hotState) || hotState.Level <= 0 || !hotState.HasWorkingAbility)
            {
                return ScriptHookResult.Handled;
            }

            var hp = hotState.Health;
            var mp = hotState.Mana;
            context.Api.SetMValue(player, 50, hp);
            context.Api.SetMValue(player, 51, mp);

            var mainHeal = context.Api.GetGlobalInt("主号回血数", 0);
            if (mainHeal > 0)
            {
                if (hp < hotState.MaxHealth)
                {
                    playerState.ChangeHealth('+', mainHeal);
                }

                if (mp < hotState.MaxMana)
                {
                    playerState.ChangeMana('+', mainHeal);
                }
            }

            var hero = context.Api.GetAttachedHero(player);
            var heroState = context.ForPlayer(hero);
            var heroHeal = context.Api.GetGlobalInt("英雄回血数", 0);
            if (heroState != null && heroHeal > 0 && heroState.TryRead(out var heroHotState) && heroHotState.HasWorkingAbility)
            {
                if (heroHotState.Health < heroHotState.MaxHealth)
                {
                    heroState.ChangeHealth('+', heroHeal);
                }

                if (heroHotState.Mana < heroHotState.MaxMana)
                {
                    heroState.ChangeMana('+', heroHeal);
                }
            }

            HandleGlobalMoveCommands(context, player);
            HandlePerSecondExp(context, player);
            OfflineRobotSupport.HandleScheduledBroadcasts(context, player);

            if (context.Api.GetGlobalInt("踢出所有假人", 0) == 1)
            {
                context.Api.Kick(player);
                return ScriptHookResult.Handled;
            }

            QManagePages.GiveMainTaoistAmulet(context, player);

            if (!playerState.TryRead(out hotState))
            {
                return ScriptHookResult.Handled;
            }

            hp = hotState.Health;
            var homeHp = context.Api.GetGlobalInt("假人回城血", 0);
            if (homeHp > 0 && hp > 1 && hp < homeHp)
            {
                playerState.RestoreHealthToMaximum();
                playerState.RestoreManaToMaximum();
                OfflineRobotSupport.MoveHome(context, player);
                context.Api.DelayDefaultNpcPageMilliseconds(player, QManagePages.NpcFileName, 5000, "@假人延时下地图");
                return ScriptHookResult.Handled;
            }

            var randomHp = context.Api.GetGlobalInt("假人随机血", 0);
            if (randomHp > 0 && hp < randomHp)
            {
                playerState.ChangeHealth('=', 10000);
                playerState.ChangeMana('=', 10000);
                playerState.RandomTeleport(hotState.MapName);
            }

            return ScriptHookResult.Handled;
        }

        private static void HandleGlobalMoveCommands(ScriptContext context, TPlayObject player)
        {
            if (context.Api.GetGlobalInt("新手等级", 0) == 1 && context.Api.GetDValue(player, 56) == 0)
            {
                var mapName = context.Api.GetGlobalVar("新手地图", string.Empty);
                if (!string.IsNullOrWhiteSpace(mapName))
                {
                    context.Api.SetDValue(player, 56, 1);
                    context.Api.Teleport(player, mapName, 0, 0);
                    context.Api.DelayDefaultNpcPageMilliseconds(player, QManagePages.NpcFileName, 5000, "@关闭指定地图");
                }
            }

            if (context.Api.GetGlobalInt("假人回家", 0) == 1)
            {
                context.Api.Teleport(player, "jiaren", 0, 0);
                context.Api.DelayDefaultNpcPageMilliseconds(player, QManagePages.NpcFileName, 5000, "@关闭假人回家");
            }

            if (context.Api.GetGlobalInt("假人外出", 0) == 1)
            {
                OfflineRobotSupport.MoveRandomMap(context, player);
                context.Api.DelayDefaultNpcPageMilliseconds(player, QManagePages.NpcFileName, 5000, "@关闭假人外出");
            }
        }

        private static void HandlePerSecondExp(ScriptContext context, TPlayObject player)
        {
            if (context.Api.GetGlobalInt("是否允许泡点", 0) != 5)
            {
                return;
            }

            var exp = context.Api.GetGlobalInt("每秒经验数", 0);
            if (exp > 0)
            {
                context.Api.ChangeExp(player, '+', exp);
            }
        }

    }
}

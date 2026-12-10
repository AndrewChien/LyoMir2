using System.Collections;
using SystemModule;

namespace GameSvr
{
    public partial class RobotPlayObject
    {
        public override void Run()
        {
            try
            {
                if (!m_boGhost && m_boDeath)
                {
                    TryAutoReviveAfterDeath();
                    base.Run();
                    return;
                }

                if (!m_boGhost && !m_boDeath && !m_boFixedHideMode &&
                    !m_boStoneMode && m_wStatusTimeArr[Grobal2.POISON_STONE] == 0)
                {
                    int now = HUtil32.GetTickCount();
                    if (now - m_dwWalkTick > m_nWalkSpeed)
                    {
                        m_dwWalkTick = now;
                        ClearInvalidSharedRobotCoreTarget();
                        RunSharedRobotCoreDecision();
                        MaintainSharedRobotHostState(now);
                    }
                }
            }
            catch (Exception ex)
            {
                M2Share.LogException(
                    "Robot.Runtime",
                    "Robot.RunFailed",
                    ex,
                    $"假人运行失败: 角色={m_sCharName}");
            }
            base.Run();
        }

        private void ClearInvalidSharedRobotCoreTarget()
        {
            if (!m_boAIStart || m_ManagedEnvir != m_PEnvir)
            {
                DelTargetCreat();
                return;
            }

            if (m_TargetCret != null &&
                (m_TargetCret.m_boDeath ||
                 m_TargetCret.m_boGhost ||
                 m_TargetCret.InSafeZone() ||
                 m_TargetCret.m_PEnvir != m_PEnvir ||
                 Math.Abs(m_nCurrX - m_TargetCret.m_nCurrX) > 11 ||
                 Math.Abs(m_nCurrY - m_TargetCret.m_nCurrY) > 11 ||
                 !IsProperTarget(m_TargetCret)))
            {
                DelTargetCreat();
            }
        }

        private void MaintainSharedRobotHostState(int now)
        {
            if (!m_boAI || m_boGhost || m_boDeath)
            {
                return;
            }

            if (!m_boScriptAutoGotoActive)
            {
                TryAutoTrainMagic();
            }

            if (M2Share.g_Config.boAutoRepairItem &&
                now - m_dwAutoRepairItemTick > 15_000)
            {
                m_dwAutoRepairItemTick = now;
                bool recalculateAbilities = false;
                for (int where = m_UseItemNames.GetLowerBound(0);
                     where <= m_UseItemNames.GetUpperBound(0);
                     where++)
                {
                    if (string.IsNullOrEmpty(m_UseItemNames[where]) ||
                        (m_UseItems[where]?.wIndex ?? 0) > 0)
                    {
                        continue;
                    }

                    GoodItem standardItem = M2Share.UserEngine.GetStdItem(m_UseItemNames[where]);
                    if (standardItem == null)
                    {
                        continue;
                    }

                    var userItem = new TUserItem();
                    if (M2Share.UserEngine.CopyToUserItemFromName(m_UseItemNames[where], ref userItem))
                    {
                        recalculateAbilities = true;
                    }

                    m_UseItems[where] = userItem;
                }

                for (int nameIndex = 0; nameIndex < m_BagItemNames.Count; nameIndex++)
                {
                    bool found = false;
                    for (int itemIndex = 0; itemIndex < m_ItemList.Count; itemIndex++)
                    {
                        TUserItem item = m_ItemList[itemIndex];
                        GoodItem standardItem = item == null
                            ? null
                            : M2Share.UserEngine.GetStdItem(item.wIndex);
                        if (standardItem != null &&
                            string.Equals(standardItem.Name, m_BagItemNames[nameIndex], StringComparison.Ordinal))
                        {
                            found = true;
                            break;
                        }
                    }

                    if (found)
                    {
                        continue;
                    }

                    var userItem = new TUserItem();
                    if (!M2Share.UserEngine.CopyToUserItemFromName(m_BagItemNames[nameIndex], ref userItem))
                    {
                        Dispose(userItem);
                        continue;
                    }

                    if (!AddItemToBag(userItem))
                    {
                        Dispose(userItem);
                        break;
                    }
                }

                for (int where = m_UseItems.GetLowerBound(0);
                     where <= m_UseItems.GetUpperBound(0);
                     where++)
                {
                    TUserItem item = m_UseItems[where];
                    if (item == null || item.wIndex <= 0)
                    {
                        continue;
                    }

                    GoodItem standardItem = M2Share.UserEngine.GetStdItem(item.wIndex);
                    if (standardItem != null && item.DuraMax > item.Dura && standardItem.StdMode != 43)
                    {
                        item.Dura = item.DuraMax;
                    }
                }

                if (recalculateAbilities)
                {
                    RecalcAbilitys();
                }
            }

            if (!M2Share.g_Config.boRenewHealth ||
                now - m_dwAutoAddHealthTick <= 5_000)
            {
                return;
            }

            m_dwAutoAddHealthTick = now;
            if (m_WAbil.MaxHP > 0)
            {
                int healthPercent = m_WAbil.HP * 100 / m_WAbil.MaxHP;
                int healthValue = m_WAbil.MaxHP / 10;
                if (healthPercent < M2Share.g_Config.nRenewPercent)
                {
                    m_WAbil.HP = (ushort)Math.Min(m_WAbil.MaxHP, m_WAbil.HP + healthValue);
                }
            }

            if (m_WAbil.MaxMP > 0)
            {
                int manaPercent = m_WAbil.MP * 100 / m_WAbil.MaxMP;
                int manaValue = m_WAbil.MaxMP / 10;
                if (manaPercent < M2Share.g_Config.nRenewPercent)
                {
                    m_WAbil.MP = (ushort)Math.Min(m_WAbil.MaxMP, m_WAbil.MP + manaValue);
                }
            }
        }

        protected override bool IsProtectTarget(TBaseObject BaseObject)
        {
            return base.IsProtectTarget(BaseObject);
        }

        public override bool IsAttackTarget(TBaseObject BaseObject)
        {
            return base.IsAttackTarget(BaseObject);
        }

        public override bool IsProperTarget(TBaseObject BaseObject)
        {
            bool result = false;
            if (BaseObject != null)
            {
                if (GameSvr.Scripting.EnvirRuntimeDataService.IsBotNoAttackTarget(BaseObject))
                {
                    return false;
                }

                if (base.IsProperTarget(BaseObject))
                {
                    result = true;
                    if (BaseObject.m_Master != null)
                    {
                        if (BaseObject.m_Master == this || BaseObject.m_Master.m_boAI && !m_boInFreePKArea)
                        {
                            result = false;
                        }
                    }
                    if (BaseObject.m_boAI && !m_boInFreePKArea)// 假人不攻击假人,行会战除外
                    {
                        result = false;
                    }
                    switch (BaseObject.m_btRaceServer)
                    {
                        case Grobal2.RC_ARCHERGUARD:
                        case 55:// 不主动攻击练功师 弓箭手
                            if (BaseObject.m_TargetCret != this)
                            {
                                result = false;
                            }
                            break;
                        case 10:
                        case 11:
                        case 12: // 不攻击大刀卫士
                            result = false;
                            break;
                        case 110:
                        case 111:
                        case 158: // 沙巴克城门,沙巴克左城墙,宠物类
                            result = false;
                            break;
                    }
                }
                else
                {
                    if (m_btAttatckMode == M2Share.HAM_PKATTACK)// 红名模式，除红名目标外，受人攻击时才还击
                    {
                        if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            if (PKLevel() >= 2)
                            {
                                if (BaseObject.PKLevel() < 2)
                                {
                                    result = true;
                                }
                                else
                                {
                                    result = false;
                                }
                            }
                            else
                            {
                                if (BaseObject.PKLevel() >= 2)
                                {
                                    result = true;
                                }
                                else
                                {
                                    result = false;
                                }
                            }
                        }
                        if (m_boAI && !result)
                        {
                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT || BaseObject.m_Master != null)
                            {
                                if (BaseObject.m_TargetCret != null)
                                {
                                    if (BaseObject.m_TargetCret == this)
                                    {
                                        result = true;
                                    }
                                }
                                if (BaseObject.m_LastHiter != null)
                                {
                                    if (BaseObject.m_LastHiter == this)
                                    {
                                        result = true;
                                    }
                                }
                                if (BaseObject.m_ExpHitter != null)
                                {
                                    if (BaseObject.m_LastHiter == this)
                                    {
                                        result = true;
                                    }
                                }
                            }
                        }
                        if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT || BaseObject.m_Master != null)// 安全区不能打人物和英雄
                        {
                            if (BaseObject.InSafeZone() || InSafeZone())
                            {
                                result = false;
                            }
                        }
                        if (BaseObject.m_Master == this)
                        {
                            result = false;
                        }
                        if (BaseObject.m_boAI && (!m_boInFreePKArea || BaseObject.PKLevel() < 2))// 假人不攻击假人,行会战除外
                        {
                            result = false;
                        }
                        switch (BaseObject.m_btRaceServer)
                        {
                            case Grobal2.RC_ARCHERGUARD:
                            case 55:// 不主动攻击练功师 弓箭手
                                if (BaseObject.m_TargetCret != this)
                                {
                                    result = false;
                                }
                                break;
                            case 10:
                            case 11:
                            case 12:// 不攻击大刀卫士
                                result = false;
                                break;
                            case 110:
                            case 111:
                            case 158:// 沙巴克城门,沙巴克左城墙,宠物类
                                result = false;
                                break;
                        }
                    }
                }
            }
            return result;
        }

        public override bool IsProperFriend(TBaseObject BaseObject)
        {
            return base.IsProperFriend(BaseObject);
        }

        public override void SearchViewRange()
        {
            if (VisibilityGridBridge.TryApplyAuthority(this, includeItems: true, includeEvents: true, excludeDeath: false))
            {
                return;
            }

            int nStartX;
            int nEndX;
            int nStartY;
            int nEndY;
            int n18;
            int n1C;
            int nIdx;
            MapCellinfo MapCellInfo;
            CellObject OSObject;
            TBaseObject BaseObject;
            MapItem MapItem;
            Event MapEvent;
            TVisibleBaseObject VisibleBaseObject;
            VisibleMapItem VisibleMapItem;
            int nVisibleFlag;
            const string sExceptionMsg1 = "TAIPlayObject::SearchViewRange Code:{0}";
            const string sExceptionMsg2 = "TAIPlayObject::SearchViewRange 1-{0} {1} {2} {3} {4}";
            try
            {
                if (m_boGhost)
                {
                    return;
                }
                if (m_VisibleItems.Count > 0)
                {
                    for (var i = 0; i < m_VisibleItems.Count; i++)
                    {
                        m_VisibleItems[i].nVisibleFlag = 0;
                    }
                }
            }
            catch
            {
                M2Share.MainOutMessage(sExceptionMsg1);
                KickException();
            }
            try
            {
                nStartX = m_nCurrX - m_nViewRange;
                nEndX = m_nCurrX + m_nViewRange;
                nStartY = m_nCurrY - m_nViewRange;
                nEndY = m_nCurrY + m_nViewRange;
                long dwRunTick = HUtil32.GetTickCount();
                for (n18 = nStartX; n18 <= nEndX; n18++)
                {
                    for (n1C = nStartY; n1C <= nEndY; n1C++)
                    {
                        var mapCell = false;
                        MapCellInfo = m_PEnvir.GetMapCellInfo(n18, n1C, ref mapCell);
                        if (mapCell && MapCellInfo.ObjList != null)
                        {
                            nIdx = 0;
                            while (true)
                            {
                                if (HUtil32.GetTickCount() - dwRunTick > 500)
                                {
                                    break;
                                }
                                if (MapCellInfo.ObjList != null && MapCellInfo.Count <= 0)
                                {
                                    MapCellInfo.Dispose();
                                    break;
                                }
                                if (MapCellInfo.ObjList == null)
                                {
                                    break;
                                }
                                if (MapCellInfo.Count <= nIdx)
                                {
                                    break;
                                }
                                try
                                {
                                    OSObject = MapCellInfo.ObjList[nIdx];
                                }
                                catch
                                {
                                    MapCellInfo.Remove(nIdx);
                                    continue;
                                }
                                if (OSObject != null)
                                {
                                    if (!OSObject.boObjectDisPose)
                                    {
                                        switch (OSObject.CellType)
                                        {
                                            case CellType.OS_MOVINGOBJECT:
                                                if (HUtil32.GetTickCount() - OSObject.dwAddTime >= 60000)
                                                {
                                                    OSObject.boObjectDisPose = true;
                                                    Dispose(OSObject);
                                                    MapCellInfo.Remove(nIdx);
                                                    if (MapCellInfo.Count <= 0)
                                                    {
                                                        MapCellInfo.Dispose();
                                                        break;
                                                    }
                                                    continue;
                                                }
                                                BaseObject = (TBaseObject)OSObject.CellObj;
                                                if (BaseObject != null)
                                                {
                                                    if (!BaseObject.m_boGhost && !BaseObject.m_boFixedHideMode && !BaseObject.m_boObMode)
                                                    {
                                                        if (m_btRaceServer < Grobal2.RC_ANIMAL || m_Master != null || m_boCrazyMode || m_boWantRefMsg || BaseObject.m_Master != null && Math.Abs(BaseObject.m_nCurrX - m_nCurrX) <= 3 && Math.Abs(BaseObject.m_nCurrY - m_nCurrY) <= 3 || BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                                        {
                                                            UpdateVisibleGay(BaseObject);
                                                        }
                                                    }
                                                }
                                                break;
                                            case CellType.OS_ITEMOBJECT:
                                                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                                {
                                                    if (HUtil32.GetTickCount() - OSObject.dwAddTime > M2Share.g_Config.dwClearDropOnFloorItemTime)
                                                    {
                                                        if ((MapItem)OSObject.CellObj != null)
                                                        {
                                                            Dispose((MapItem)OSObject.CellObj);
                                                        }
                                                        if (OSObject != null)
                                                        {
                                                            OSObject.boObjectDisPose = true;
                                                            Dispose(OSObject);
                                                        }
                                                        MapCellInfo.Remove(nIdx);
                                                        if (MapCellInfo.Count <= 0)
                                                        {
                                                            MapCellInfo.Dispose();
                                                            break;
                                                        }
                                                        continue;
                                                    }
                                                    MapItem = (MapItem)OSObject.CellObj;
                                                    UpdateVisibleItem(n18, n1C, MapItem);
                                                    if (MapItem.OfBaseObject != null || MapItem.DropBaseObject != null)
                                                    {
                                                        if (HUtil32.GetTickCount() - MapItem.CanPickUpTick > M2Share.g_Config.dwFloorItemCanPickUpTime)
                                                        {
                                                            MapItem.OfBaseObject = null;
                                                            MapItem.DropBaseObject = null;
                                                        }
                                                        else
                                                        {
                                                            if (MapItem.OfBaseObject != null)
                                                            {
                                                                if (((TBaseObject)MapItem.OfBaseObject).m_boGhost)
                                                                {
                                                                    MapItem.OfBaseObject = null;
                                                                }
                                                            }
                                                            if (MapItem.DropBaseObject != null)
                                                            {
                                                                if (((TBaseObject)MapItem.DropBaseObject).m_boGhost)
                                                                {
                                                                    MapItem.DropBaseObject = null;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                                break;
                                            case CellType.OS_EVENTOBJECT:
                                                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                                {
                                                    if (OSObject.CellObj != null)
                                                    {
                                                        MapEvent = (Event)OSObject.CellObj;
                                                        UpdateVisibleEvent(n18, n1C, MapEvent);
                                                    }
                                                }
                                                break;
                                        }
                                    }
                                }
                                nIdx++;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                M2Share.MainOutMessage(format(sExceptionMsg2, new object[] { m_sCharName, m_sMapName, m_nCurrX, m_nCurrY }));
                KickException();
            }
            try
            {
                n18 = 0;
                while (true)
                {
                    try
                    {
                        if (m_VisibleActors.Count <= n18)
                        {
                            break;
                        }
                        try
                        {
                            VisibleBaseObject = m_VisibleActors[n18];
                            nVisibleFlag = VisibleBaseObject.nVisibleFlag;
                        }
                        catch
                        {
                            m_VisibleActors.RemoveAt(n18);
                            if (m_VisibleActors.Count > 0)
                            {
                                continue;
                            }
                            break;
                        }
                        switch (VisibleBaseObject.nVisibleFlag)
                        {
                            case 0:
                                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                {
                                    BaseObject = VisibleBaseObject.BaseObject;
                                    if (BaseObject != null)
                                    {
                                        if (!BaseObject.m_boFixedHideMode && !BaseObject.m_boGhost)
                                        {
                                            SendMsg(BaseObject, Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, "");
                                        }
                                    }
                                }
                                m_VisibleActors.RemoveAt(n18);
                                if (VisibleBaseObject != null)
                                {
                                    Dispose(VisibleBaseObject);
                                }
                                continue;
                            case 2:
                                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                {
                                    BaseObject = VisibleBaseObject.BaseObject;
                                    if (BaseObject != null)
                                    {
                                        if (BaseObject != this && !BaseObject.m_boGhost && !m_boGhost)
                                        {
                                            if (BaseObject.m_boDeath)
                                            {
                                                if (BaseObject.m_boSkeleton)
                                                {
                                                    SendMsg(BaseObject, Grobal2.RM_SKELETON, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, "");
                                                }
                                                else
                                                {
                                                    SendMsg(BaseObject, Grobal2.RM_DEATH, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, "");
                                                }
                                            }
                                            else
                                            {
                                                if (BaseObject != null)
                                                {
                                                    SendMsg(BaseObject, Grobal2.RM_TURN, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, BaseObject.GetShowName());
                                                }
                                            }
                                        }
                                    }
                                }
                                VisibleBaseObject.nVisibleFlag = 0;
                                break;
                            case 1:
                                VisibleBaseObject.nVisibleFlag = 0;
                                break;
                        }
                    }
                    catch
                    {
                        break;
                    }
                    n18++;
                }
            }
            catch (Exception)
            {
                M2Share.MainOutMessage(format(sExceptionMsg2, new object[] { m_sCharName, m_sMapName, m_nCurrX, m_nCurrY }));
                KickException();
            }
            try
            {
                var position = 0;
                while (true)
                {
                    try
                    {
                        if (m_VisibleItems.Count <= position)
                        {
                            break;
                        }
                        try
                        {
                            VisibleMapItem = m_VisibleItems[position];
                            nVisibleFlag = VisibleMapItem.nVisibleFlag;
                        }
                        catch
                        {
                            m_VisibleItems.RemoveAt(position);
                            if (m_VisibleItems.Count > 0)
                            {
                                continue;
                            }
                            break;
                        }
                        if (VisibleMapItem.nVisibleFlag == 0)
                        {
                            m_VisibleItems.RemoveAt(position);
                            VisibleMapItem = null;
                            if (m_VisibleItems.Count > 0)
                            {
                                continue;
                            }
                            break;
                        }
                    }
                    catch
                    {
                        break;
                    }
                    position++;
                }
                position = 0;
                while (true)
                {
                    try
                    {
                        if (m_VisibleEvents.Count <= position)
                        {
                            break;
                        }
                        try
                        {
                            MapEvent = m_VisibleEvents[position];
                            nVisibleFlag = MapEvent.nVisibleFlag;
                        }
                        catch
                        {
                            m_VisibleEvents.RemoveAt(position);
                            if (m_VisibleEvents.Count > 0)
                            {
                                continue;
                            }
                            break;
                        }
                        if (MapEvent != null)
                        {
                            switch (MapEvent.nVisibleFlag)
                            {
                                case 0:
                                    SendMsg(this, Grobal2.RM_HIDEEVENT, 0, MapEvent.Id, MapEvent.m_nX, MapEvent.m_nY, "");
                                    m_VisibleEvents.RemoveAt(position);
                                    if (m_VisibleEvents.Count > 0)
                                    {
                                        continue;
                                    }
                                    break;
                                case 1:
                                    MapEvent.nVisibleFlag = 0;
                                    break;
                                case 2:
                                    SendMsg(this, Grobal2.RM_SHOWEVENT, MapEvent.m_nEventType, MapEvent.Id, HUtil32.MakeLong(MapEvent.m_nX, MapEvent.m_nEventParam), MapEvent.m_nY, "");
                                    MapEvent.nVisibleFlag = 0;
                                    break;
                            }
                        }
                    }
                    catch
                    {
                        break;
                    }
                    position++;
                }
            }
            catch
            {
                M2Share.MainOutMessage(m_sCharName + ',' + m_sMapName + ',' + m_nCurrX.ToString() + ',' + m_nCurrY.ToString() + ',' + " SearchViewRange 3");
                KickException();
            }
            VisibilityGridBridge.CompareLegacy(this, includeItems: true, includeEvents: true, excludeDeath: false);
        }

        public override void Struck(TBaseObject hiter)
        {
            bool boDisableSayMsg;
            m_dwStruckTick = HUtil32.GetTickCount();
            if (hiter != null)
            {
                if (m_TargetCret == null && IsProperTarget(hiter))
                {
                    SetTargetCreat(hiter);
                }
                else
                {
                    if (hiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT || hiter.m_Master != null && hiter.GetMaster().m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        if (m_TargetCret != null && (m_TargetCret.m_btRaceServer == Grobal2.RC_PLAYOBJECT || m_TargetCret.m_Master != null && m_TargetCret.GetMaster().m_btRaceServer == Grobal2.RC_PLAYOBJECT))
                        {
                            if (Struck_MINXY(m_TargetCret, hiter) == hiter || new System.Random(6).Next() == 0)
                            {
                                SetTargetCreat(hiter);
                            }
                        }
                        else
                        {
                            SetTargetCreat(hiter);
                        }
                    }
                    else
                    {
                        if (m_TargetCret != null && Struck_MINXY(m_TargetCret, hiter) == hiter || new System.Random(6).Next() == 0)
                        {
                            if (m_btJob > 0 || m_TargetCret != null && (HUtil32.GetTickCount() - m_dwTargetFocusTick) > 1000 * 3)
                            {
                                if (IsProperTarget(hiter))
                                {
                                    SetTargetCreat(hiter);
                                }
                            }
                        }
                    }
                }
                if (hiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT && !hiter.m_boAI && m_TargetCret == hiter)
                {
                    string[] sayMessages = GetAISayMessagesSnapshot();
                    if (M2Share.RandomNumber.Random(8) == 0 && sayMessages.Length > 0)
                    {
                        if (HUtil32.GetTickCount() >= m_dwDisableSayMsgTick)
                        {
                            m_boDisableSayMsg = false;
                        }
                        boDisableSayMsg = m_boDisableSayMsg;
                        //g_DenySayMsgList.Lock;
                        //if (g_DenySayMsgList.GetIndex(m_sCharName) >= 0)
                        //{
                        //    boDisableSayMsg = true;
                        //}
                        //g_DenySayMsgList.UnLock;
                        if (!boDisableSayMsg)
                        {
                            SendRefMsg(Grobal2.RM_HEAR, 0, GetHearMsgFColor(), GetHearMsgBColor(), 0, m_sCharName + ':' + sayMessages[new System.Random(sayMessages.Length).Next()]);
                        }
                    }
                }
            }
            if (m_boAnimal)
            {
                m_nMeatQuality = (ushort)(m_nMeatQuality - new System.Random(300).Next());
                if (m_nMeatQuality < 0)
                {
                    m_nMeatQuality = 0;
                }
            }
            m_dwHitTick = (ushort)(m_dwHitTick + (150 - HUtil32._MIN(130, m_Abil.Level * 4)));
        }

        private void RecordAIBehaviorTransition(
            string stage,
            string category,
            string summary,
            string detail = "",
            TBaseObject target = null,
            string severity = "正常",
            string targetName = "")
        {
            if (!m_boAI || string.IsNullOrWhiteSpace(m_sCharName))
            {
                return;
            }

            var resolvedTargetName = !string.IsNullOrWhiteSpace(targetName)
                ? targetName.Trim()
                : target?.m_sCharName ?? m_TargetCret?.m_sCharName ?? string.Empty;
            var mapName = !string.IsNullOrWhiteSpace(m_sMapName)
                ? m_sMapName
                : m_PEnvir?.sMapName ?? string.Empty;
            var signature = string.Join("|",
                stage ?? string.Empty,
                category ?? string.Empty,
                mapName,
                resolvedTargetName,
                m_boAIStart ? "1" : "0",
                m_boProtectStatus ? "1" : "0",
                m_boProtectOK ? "1" : "0");
            var now = HUtil32.GetTickCount();
            if (string.Equals(signature, m_sAIBehaviorEventSignature, StringComparison.OrdinalIgnoreCase)
                && now - m_dwAIBehaviorEventTick < AIBehaviorEventRepeatIntervalMilliseconds)
            {
                return;
            }

            m_sAIBehaviorEventSignature = signature;
            m_dwAIBehaviorEventTick = now;

            GameAdminRobotEventBuffer.Record(
                "服务端行为日志",
                stage,
                category,
                m_sCharName,
                summary,
                detail,
                source: "GameSvr",
                severity: severity,
                account: m_sUserID ?? string.Empty,
                mapName: mapName,
                x: m_nCurrX,
                y: m_nCurrY,
                target: resolvedTargetName,
                configFileName: m_sConfigFileName ?? string.Empty);
        }

        private string DescribeAITarget(TBaseObject target)
        {
            if (target == null)
            {
                return "当前无目标。";
            }

            return "目标: " + target.m_sCharName
                + "，地图: " + (target.m_sMapName ?? target.m_PEnvir?.sMapName ?? string.Empty)
                + "，坐标: (" + target.m_nCurrX + "," + target.m_nCurrY + ")"
                + "，HP: " + target.m_WAbil.HP + "/" + target.m_WAbil.MaxHP;
        }

        internal bool TryAutoReviveAfterDeath()
        {
            if (!m_boAI
                || m_boGhost
                || !m_boDeath
                || !m_boAIAutoRevivePending
                || HUtil32.GetTickCount() - m_dwDeathTick < AIDeathAutoReviveDelayMilliseconds)
            {
                return false;
            }

            var reviveMap = ResolveAIDeathRevivePoint(out var reviveX, out var reviveY);
            m_boAIAutoRevivePending = false;
            DelTargetCreat();
            m_SelMapItem = null;
            m_boCanPickIng = false;
            m_Path = new PointInfo[0];
            m_nPostion = -1;
            m_nMoveFailCount = 0;
            m_boProtectOK = false;
            m_nGotoProtectXYCount = 0;

            ReAlive();
            m_boDeath = false;
            m_boGhost = false;
            m_dwDeathTick = 0;
            m_Abil.HP = m_Abil.MaxHP;
            m_Abil.MP = m_Abil.MaxMP;
            m_WAbil.HP = m_WAbil.MaxHP;
            m_WAbil.MP = m_WAbil.MaxMP;

            if (!TryMoveToAIRevivePoint(reviveMap, reviveX, reviveY) && !string.IsNullOrWhiteSpace(m_sHomeMap))
            {
                MoveToHome();
            }

            m_nAIAutoReviveCount++;
            m_dwAIAutoReviveLastTick = HUtil32.GetTickCount();
            m_sAIAutoReviveLastMap = m_sMapName;
            Start(TPathType.t_Dynamic);
            GameAdminRobotEventBuffer.Record(
                "服务端死亡复活日志",
                "自动复活",
                "AutoRevived",
                m_sCharName,
                "假人已自动复活并回到运行状态。",
                "复活点: " + reviveMap + "(" + reviveX + "," + reviveY + ")，累计复活次数: " + m_nAIAutoReviveCount,
                source: "GameSvr",
                severity: "正常",
                account: m_sUserID ?? string.Empty,
                mapName: m_sMapName ?? string.Empty,
                x: m_nCurrX,
                y: m_nCurrY,
                configFileName: m_sConfigFileName ?? string.Empty);
            return true;
        }

        private string ResolveAIDeathRevivePoint(out short x, out short y)
        {
            if (m_boProtectStatus
                && m_ManagedEnvir != null
                && m_nProtectTargetX > 0
                && m_nProtectTargetY > 0)
            {
                x = m_nProtectTargetX;
                y = m_nProtectTargetY;
                return m_ManagedEnvir.sMapName;
            }

            if (!string.IsNullOrWhiteSpace(m_sHomeMap)
                && m_nHomeX > 0
                && m_nHomeY > 0)
            {
                x = m_nHomeX;
                y = m_nHomeY;
                return m_sHomeMap;
            }

            if (m_ManagedEnvir != null)
            {
                x = m_nCurrX;
                y = m_nCurrY;
                return m_ManagedEnvir.sMapName;
            }

            x = m_nCurrX;
            y = m_nCurrY;
            return m_PEnvir?.sMapName ?? m_sMapName;
        }

        private bool TryMoveToAIRevivePoint(string mapName, short x, short y)
        {
            if (string.IsNullOrWhiteSpace(mapName) || x <= 0 || y <= 0)
            {
                return false;
            }

            if (M2Share.MapManager?.FindMap(mapName) != null && m_PEnvir != null)
            {
                SpaceMove(mapName, x, y, 1);
                return string.Equals(m_sMapName, mapName, StringComparison.OrdinalIgnoreCase);
            }

            if (m_PEnvir != null
                && string.Equals(m_PEnvir.sMapName, mapName, StringComparison.OrdinalIgnoreCase))
            {
                m_sMapName = mapName;
                m_sMapFileName = m_PEnvir.m_sMapFileName;
                m_nCurrX = x;
                m_nCurrY = y;
                return true;
            }

            return false;
        }

        public override void Die()
        {
            if (m_boAI && m_boAIStart && !m_boGhost)
            {
                m_boAIAutoRevivePending = true;
                GameAdminRobotEventBuffer.Record(
                    "服务端死亡复活日志",
                    "死亡",
                    "AutoRevivePending",
                    m_sCharName,
                    "假人死亡，已进入自动复活等待。",
                    "等待 " + AIDeathAutoReviveDelayMilliseconds + "ms 后尝试自动复活。",
                    source: "GameSvr",
                    severity: "警告",
                    account: m_sUserID ?? string.Empty,
                    mapName: m_sMapName ?? string.Empty,
                    x: m_nCurrX,
                    y: m_nCurrY,
                    configFileName: m_sConfigFileName ?? string.Empty);
            }
            if (m_boAIStart)
            {
                m_boAIStart = false;
            }
            base.Die();
        }
    }
}

using SystemModule;

namespace GameSvr
{
    public class AnimalObject : TBaseObject
    {
        /// <summary>
        /// 未被处理次数，用于怪物处理循环
        /// </summary>
        public int m_nNotProcessCount = 0;
        public short m_nTargetX = 0;
        public short m_nTargetY = 0;
        public bool m_boRunAwayMode = false;
        public int m_dwRunAwayStart = 0;
        public int m_dwRunAwayTime = 0;

        public virtual void Attack(TBaseObject TargeTBaseObject, byte nDir)
        {
            if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                var skillHookResult = M2Share.CSharpScriptManager?.TryHandleMonsterAiSkill(this, TargeTBaseObject, "Attack") ?? GameSvr.Scripting.ScriptHookResult.Continue;
                if (skillHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                {
                    return;
                }
            }

            base.AttackDir(TargeTBaseObject, 0, nDir);
        }

        public AnimalObject() : base()
        {
            m_nNotProcessCount = 0;
            m_nTargetX = -1;
            this.m_btRaceServer = Grobal2.RC_ANIMAL;
            this.m_dwHitTick = HUtil32.GetTickCount() - M2Share.RandomNumber.Random(3000);
            this.m_dwWalkTick = HUtil32.GetTickCount() - M2Share.RandomNumber.Random(3000);
            this.m_dwSearchEnemyTick = HUtil32.GetTickCount();
            m_boRunAwayMode = false;
            m_dwRunAwayStart = HUtil32.GetTickCount();
            m_dwRunAwayTime = 0;
        }

        protected virtual void GotoTargetXY()
        {
            byte nDir;
            int n10;
            int n14;
            int n20;
            int nOldX;
            int nOldY;
            if (this.m_nCurrX != m_nTargetX || this.m_nCurrY != m_nTargetY)
            {
                n10 = m_nTargetX;
                n14 = m_nTargetY;
                nDir = Grobal2.DR_DOWN;
                nDir = GetWalkDirectionTo(n10, n14);
                nOldX = this.m_nCurrX;
                nOldY = this.m_nCurrY;
                if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                {
                    var moveHookResult = M2Share.CSharpScriptManager?.TryHandleMonsterAiMove(this, m_TargetCret, n10, n14, out n10, out n14) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                    if (moveHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                    {
                        return;
                    }

                    nDir = GetWalkDirectionTo(n10, n14);
                }
                if (MonsterPathfindingBridge.TryMove(this, n10, n14))
                {
                    return;
                }
                this.WalkTo(nDir, false);
                n20 = M2Share.RandomNumber.Random(3);
                for (var i = Grobal2.DR_UP; i <= Grobal2.DR_UPLEFT; i++)
                {
                    if (nOldX == this.m_nCurrX && nOldY == this.m_nCurrY)
                    {
                        if (n20 != 0)
                        {
                            nDir++;
                        }
                        else if (nDir > 0)
                        {
                            nDir -= 1;
                        }
                        else
                        {
                            nDir = Grobal2.DR_UPLEFT;
                        }
                        if (nDir > Grobal2.DR_UPLEFT)
                        {
                            nDir = Grobal2.DR_UP;
                        }
                        this.WalkTo(nDir, false);
                    }
                }
            }
        }

        private byte GetWalkDirectionTo(int targetX, int targetY)
        {
            if (targetX > m_nCurrX)
            {
                if (targetY > m_nCurrY) return Grobal2.DR_DOWNRIGHT;
                if (targetY < m_nCurrY) return Grobal2.DR_UPRIGHT;
                return Grobal2.DR_RIGHT;
            }

            if (targetX < m_nCurrX)
            {
                if (targetY > m_nCurrY) return Grobal2.DR_DOWNLEFT;
                if (targetY < m_nCurrY) return Grobal2.DR_UPLEFT;
                return Grobal2.DR_LEFT;
            }

            if (targetY < m_nCurrY)
            {
                return Grobal2.DR_UP;
            }

            return Grobal2.DR_DOWN;
        }

        public override bool Operate(TProcessMessage ProcessMsg)
        {
            if (ProcessMsg.wIdent == Grobal2.RM_STRUCK)
            {
                var struckObject = M2Share.ObjectManager.Get(ProcessMsg.nParam3);
                if (ProcessMsg.BaseObject == this.ObjectId && struckObject != null)
                {
                    this.SetLastHiter(struckObject);
                    Struck(struckObject);
                    this.BreakHolySeizeMode();
                    if (this.m_Master != null && struckObject != this.m_Master && struckObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        this.m_Master.SetPKFlag(struckObject);
                    }
                    if (M2Share.g_Config.boMonSayMsg)
                    {
                        this.MonsterSayMsg(struckObject, MonStatus.UnderFire);
                    }
                }
                return true;
            }
            return base.Operate(ProcessMsg);
        }

        public override void Run()
        {
            base.Run();
        }

        public virtual void Struck(TBaseObject Hiter)
        {
            int beforeTick = m_dwStruckTick;
            if (CombatPipelineBridge.TryApplyHit(this, Hiter))
            {
                return;
            }

            ApplyStruckPipelineCore(Hiter);
            CombatPipelineBridge.ObserveHit(this, Hiter, beforeTick);
        }

        internal void ApplyStruckPipelineCore(TBaseObject Hiter)
        {
            byte btDir = 0;
            this.m_dwStruckTick = HUtil32.GetTickCount();
            if (Hiter != null)
            {
                if (this.m_TargetCret == null || this.GetAttackDir(this.m_TargetCret, ref btDir) || M2Share.RandomNumber.Random(6) == 0)
                {
                    if (this.IsProperTarget(Hiter))
                    {
                        this.SetTargetCreat(Hiter);
                    }
                }
            }
            if (this.m_boAnimal)
            {
                this.m_nMeatQuality = (ushort)(this.m_nMeatQuality - M2Share.RandomNumber.Random(300));
                if (this.m_nMeatQuality < 0)
                {
                    this.m_nMeatQuality = 0;
                }
            }
            this.m_dwHitTick = this.m_dwHitTick + (150 - HUtil32._MIN(130, this.m_Abil.Level * 4));
        }

        protected void HitMagAttackTarget(TBaseObject TargeTBaseObject, int nHitPower, int nMagPower, bool boFlag)
        {
            int nDamage;
            TBaseObject BaseObject;
            IList<TBaseObject> BaseObjectList = new List<TBaseObject>();
            if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                var skillHookResult = M2Share.CSharpScriptManager?.TryHandleMonsterAiSkill(this, TargeTBaseObject, "HitMagAttack") ?? GameSvr.Scripting.ScriptHookResult.Continue;
                if (skillHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                {
                    return;
                }
            }
            this.m_btDirection = M2Share.GetNextDirection(this.m_nCurrX, this.m_nCurrY, TargeTBaseObject.m_nCurrX, TargeTBaseObject.m_nCurrY);
            this.m_PEnvir.GetBaseObjects(TargeTBaseObject.m_nCurrX, TargeTBaseObject.m_nCurrY, false, BaseObjectList);
            for (var i = 0; i < BaseObjectList.Count; i++)
            {
                BaseObject = BaseObjectList[i];
                if (this.IsProperTarget(BaseObject))
                {
                    nDamage = 0;
                    nDamage += BaseObject.GetHitStruckDamage(this, nHitPower);
                    nDamage += BaseObject.GetMagStruckDamage(this, nMagPower);
                    if (nDamage > 0)
                    {
                        BaseObject.StruckDamage(nDamage);
                        BaseObject.SendDelayMsg(Grobal2.RM_STRUCK, Grobal2.RM_10101, (ushort)nDamage, BaseObject.m_WAbil.HP, BaseObject.m_WAbil.MaxHP, this.ObjectId, "", 200);
                    }
                }
            }
            BaseObjectList.Clear();
            BaseObjectList = null;
            this.SendRefMsg(Grobal2.RM_HIT, this.m_btDirection, this.m_nCurrX, this.m_nCurrY, 0, "");
        }

        protected override void DelTargetCreat()
        {
            base.DelTargetCreat();
            m_nTargetX = -1;
            m_nTargetY = -1;
        }

        protected virtual void SearchTarget()
        {
            if (MonsterTargetSearchBridge.TryFindTarget(this, excludeHidden: true, out TBaseObject target))
            {
                ApplySearchedTarget(target);
                return;
            }

            target = FindLegacySearchTarget(excludeHidden: true);
            MonsterTargetSearchBridge.CompareLegacy(this, target, excludeHidden: true);
            ApplySearchedTarget(target);
        }

        protected void sub_4C959C()
        {
            if (MonsterTargetSearchBridge.TryFindTarget(this, excludeHidden: false, out TBaseObject target))
            {
                ApplySearchedTarget(target);
                return;
            }

            target = FindLegacySearchTarget(excludeHidden: false);
            MonsterTargetSearchBridge.CompareLegacy(this, target, excludeHidden: false);
            ApplySearchedTarget(target);
        }

        private TBaseObject FindLegacySearchTarget(bool excludeHidden)
        {
            TBaseObject target = null;
            var nearestDistance = 999;
            for (var i = 0; i < m_VisibleActors.Count; i++)
            {
                TBaseObject candidate = m_VisibleActors[i].BaseObject;
                if (candidate.m_boDeath ||
                    excludeHidden && candidate.m_boHideMode && !m_boCoolEye ||
                    !IsProperTarget(candidate))
                {
                    continue;
                }

                var distance = Math.Abs(m_nCurrX - candidate.m_nCurrX) +
                               Math.Abs(m_nCurrY - candidate.m_nCurrY);
                if (distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = distance;
                target = candidate;
            }
            return target;
        }

        private void ApplySearchedTarget(TBaseObject target)
        {
            if (target == null)
            {
                return;
            }

            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                SetTargetCreat(target);
                return;
            }

            var selectedTarget = target;
            var targetHookResult = M2Share.CSharpScriptManager?.TryHandleMonsterAiTarget(
                this,
                m_TargetCret,
                target,
                out selectedTarget) ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (targetHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                return;
            }

            if (selectedTarget != null)
            {
                SetTargetCreat(selectedTarget);
            }
            else
            {
                DelTargetCreat();
            }
        }

        protected virtual void SetTargetXY(short nX, short nY)
        {
            m_nTargetX = nX;
            m_nTargetY = nY;
        }

        protected virtual void Wondering()
        {
            if (M2Share.RandomNumber.Random(20) != 0) return;
            if (M2Share.RandomNumber.Random(4) == 1)
            {
                this.TurnTo((byte)M2Share.RandomNumber.Random(8));
            }
            else
            {
                this.WalkTo(this.m_btDirection, false);
            }
        }
    }
}

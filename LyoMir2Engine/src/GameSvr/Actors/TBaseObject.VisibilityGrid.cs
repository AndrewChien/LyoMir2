using SystemModule;
using GameSvr.Simulation;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private void SetVisibilitySemantic(ref bool field, bool value)
        {
            if (field == value)
            {
                return;
            }

            field = value;
            VisibilityGridBridge.NotifySemanticChanged(this);
        }

        internal bool IsVisibilityGridActorCandidate(TBaseObject candidate, bool excludeDeath)
        {
            if (candidate == null ||
                excludeDeath && candidate.m_boDeath ||
                candidate.m_boInvisible ||
                candidate.m_boGhost ||
                candidate.m_boFixedHideMode ||
                candidate.m_boObMode)
            {
                return false;
            }

            return m_btRaceServer < Grobal2.RC_ANIMAL ||
                   m_Master != null ||
                   m_boCrazyMode ||
                   m_boNastyMode ||
                   m_boWantRefMsg ||
                   candidate.m_Master != null &&
                   Math.Abs(candidate.m_nCurrX - m_nCurrX) <= 3 &&
                   Math.Abs(candidate.m_nCurrY - m_nCurrY) <= 3 ||
                   candidate.m_btRaceServer == Grobal2.RC_PLAYOBJECT;
        }

        internal void ApplyVisibilityGridDelta(
            VisibilityDeltaKind kind,
            object value,
            in SpatialEntry entry,
            bool includeItems,
            bool includeEvents,
            bool excludeDeath)
        {
            switch (value)
            {
                case TBaseObject actor:
                    ApplyVisibilityGridActor(kind, actor, excludeDeath);
                    break;
                case MapItem item when includeItems:
                    ApplyVisibilityGridItem(kind, item, entry.X, entry.Y);
                    break;
                case Event mapEvent when includeEvents:
                    ApplyVisibilityGridEvent(kind, mapEvent, entry.X, entry.Y);
                    break;
            }
        }

        internal void BeginVisibilityGridResync(bool includeItems, bool includeEvents)
        {
            for (int i = 0; i < m_VisibleActors.Count; i++)
            {
                m_VisibleActors[i].nVisibleFlag = 0;
            }

            if (includeItems)
            {
                for (int i = 0; i < m_VisibleItems.Count; i++)
                {
                    m_VisibleItems[i].nVisibleFlag = 0;
                }
            }

            if (includeEvents)
            {
                for (int i = 0; i < m_VisibleEvents.Count; i++)
                {
                    m_VisibleEvents[i].nVisibleFlag = 0;
                }
            }
        }

        internal void CompleteVisibilityGridResync(bool includeItems, bool includeEvents)
        {
            for (int i = m_VisibleActors.Count - 1; i >= 0; i--)
            {
                if (m_VisibleActors[i].nVisibleFlag == 0)
                {
                    RemoveVisibilityGridActorAt(i);
                }
                else
                {
                    m_VisibleActors[i].nVisibleFlag = 1;
                }
            }

            if (includeItems)
            {
                for (int i = m_VisibleItems.Count - 1; i >= 0; i--)
                {
                    if (m_VisibleItems[i].nVisibleFlag == 0)
                    {
                        RemoveVisibilityGridItemAt(i);
                    }
                    else
                    {
                        m_VisibleItems[i].nVisibleFlag = 1;
                    }
                }
            }

            if (includeEvents)
            {
                for (int i = m_VisibleEvents.Count - 1; i >= 0; i--)
                {
                    if (m_VisibleEvents[i].nVisibleFlag == 0)
                    {
                        RemoveVisibilityGridEventAt(i);
                    }
                    else
                    {
                        m_VisibleEvents[i].nVisibleFlag = 1;
                    }
                }
            }
        }

        private void ApplyVisibilityGridActor(VisibilityDeltaKind kind, TBaseObject actor, bool excludeDeath)
        {
            int index = FindVisibilityGridActor(actor);
            bool shouldBeVisible = kind != VisibilityDeltaKind.Left && IsVisibilityGridActorCandidate(actor, excludeDeath);
            if (!shouldBeVisible)
            {
                if (index >= 0)
                {
                    RemoveVisibilityGridActorAt(index);
                }
                return;
            }

            if (index >= 0)
            {
                m_VisibleActors[index].nVisibleFlag = 1;
                return;
            }

            UpdateVisibleGay(actor);
            index = FindVisibilityGridActor(actor);
            if (index >= 0)
            {
                m_VisibleActors[index].nVisibleFlag = 1;
            }

            if (this is TPlayObject && !ReferenceEquals(actor, this))
            {
                SendVisibilityGridActorShow(actor);
            }
        }

        private void RemoveVisibilityGridActorAt(int index)
        {
            TVisibleBaseObject visible = m_VisibleActors[index];
            TBaseObject actor = visible?.BaseObject;
            if (this is TPlayObject && actor != null && !actor.m_boFixedHideMode && !actor.m_boGhost)
            {
                SendMsg(actor, Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, string.Empty);
            }

            m_VisibleActors.RemoveAt(index);
            Dispose(visible);
        }

        private void SendVisibilityGridActorShow(TBaseObject actor)
        {
            if (actor.m_boDeath)
            {
                SendMsg(
                    actor,
                    actor.m_boSkeleton ? Grobal2.RM_SKELETON : Grobal2.RM_DEATH,
                    actor.m_btDirection,
                    actor.m_nCurrX,
                    actor.m_nCurrY,
                    0,
                    string.Empty);
                return;
            }

            SendMsg(actor, Grobal2.RM_TURN, actor.m_btDirection, actor.m_nCurrX, actor.m_nCurrY, 0, actor.GetShowName());
        }

        private int FindVisibilityGridActor(TBaseObject actor)
        {
            for (int i = 0; i < m_VisibleActors.Count; i++)
            {
                if (ReferenceEquals(m_VisibleActors[i]?.BaseObject, actor))
                {
                    return i;
                }
            }
            return -1;
        }

        private void ApplyVisibilityGridItem(VisibilityDeltaKind kind, MapItem item, int x, int y)
        {
            int index = FindVisibilityGridItem(item);
            if (kind == VisibilityDeltaKind.Left)
            {
                if (index >= 0)
                {
                    RemoveVisibilityGridItemAt(index);
                }
                return;
            }

            if (index >= 0)
            {
                VisibleMapItem visible = m_VisibleItems[index];
                visible.nX = x;
                visible.nY = y;
                visible.nVisibleFlag = 1;
                return;
            }

            UpdateVisibleItem(x, y, item);
            index = FindVisibilityGridItem(item);
            if (index >= 0)
            {
                m_VisibleItems[index].nVisibleFlag = 1;
            }
            if (this is TPlayObject)
            {
                SendMsg(this, Grobal2.RM_ITEMSHOW, item.Looks, item.Id, x, y, item.Name);
            }
        }

        private void RemoveVisibilityGridItemAt(int index)
        {
            VisibleMapItem visible = m_VisibleItems[index];
            if (this is TPlayObject && visible?.MapItem != null)
            {
                SendMsg(this, Grobal2.RM_ITEMHIDE, 0, visible.MapItem.Id, visible.nX, visible.nY, string.Empty);
            }
            m_VisibleItems.RemoveAt(index);
            Dispose(visible);
        }

        private int FindVisibilityGridItem(MapItem item)
        {
            for (int i = 0; i < m_VisibleItems.Count; i++)
            {
                if (ReferenceEquals(m_VisibleItems[i]?.MapItem, item))
                {
                    return i;
                }
            }
            return -1;
        }

        private void ApplyVisibilityGridEvent(VisibilityDeltaKind kind, Event mapEvent, int x, int y)
        {
            int index = FindVisibilityGridEvent(mapEvent);
            if (kind == VisibilityDeltaKind.Left)
            {
                if (index >= 0)
                {
                    RemoveVisibilityGridEventAt(index);
                }
                return;
            }

            if (index >= 0)
            {
                mapEvent.m_nX = x;
                mapEvent.m_nY = y;
                mapEvent.nVisibleFlag = 1;
                return;
            }

            UpdateVisibleEvent(x, y, mapEvent);
            mapEvent.nVisibleFlag = 1;
            if (this is TPlayObject)
            {
                SendMsg(this, Grobal2.RM_SHOWEVENT, mapEvent.m_nEventType, mapEvent.Id, HUtil32.MakeLong(x, mapEvent.m_nEventParam), y, string.Empty);
            }
        }

        private void RemoveVisibilityGridEventAt(int index)
        {
            Event mapEvent = m_VisibleEvents[index];
            if (this is TPlayObject && mapEvent != null)
            {
                SendMsg(this, Grobal2.RM_HIDEEVENT, 0, mapEvent.Id, mapEvent.m_nX, mapEvent.m_nY, string.Empty);
            }
            m_VisibleEvents.RemoveAt(index);
        }

        private int FindVisibilityGridEvent(Event mapEvent)
        {
            for (int i = 0; i < m_VisibleEvents.Count; i++)
            {
                if (ReferenceEquals(m_VisibleEvents[i], mapEvent))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

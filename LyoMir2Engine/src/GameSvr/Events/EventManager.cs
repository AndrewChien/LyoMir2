using System.Collections.Concurrent;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class EventManager
    {
        private readonly List<RegisteredEvent> _eventList = new();
        private readonly List<Event> _closedEventList = new();
        private readonly List<RegisteredEvent> _pendingEventBuffer = new();
        private readonly BoundedConcurrentQueue<RegisteredEvent> _pendingEvents;
        private readonly ConcurrentDictionary<Event, long> _registeredEvents =
            new(ReferenceEqualityComparer.Instance);
        private long _sequence;

        private readonly record struct RegisteredEvent(long Sequence, Event Value);

        public EventManager(int pendingCapacity = 65_536)
        {
            _pendingEvents = new BoundedConcurrentQueue<RegisteredEvent>(pendingCapacity);
        }

        internal int PendingCapacity => _pendingEvents.Capacity;

        internal int PendingCount => _pendingEvents.Count;

        internal long RejectedCount => _pendingEvents.DroppedCount;

        public void Run()
        {
            _pendingEventBuffer.Clear();
            while (_pendingEvents.TryDequeue(out RegisteredEvent pending))
            {
                _pendingEventBuffer.Add(pending);
            }
            if (_pendingEventBuffer.Count > 0)
            {
                _pendingEventBuffer.Sort(static (left, right) => left.Sequence.CompareTo(right.Sequence));
                _eventList.AddRange(_pendingEventBuffer);
            }

            int currentTick = WorldTickSnapshotContext.BusinessTickCount;
            Event executeEvent;
            for (var i = _eventList.Count - 1; i >= 0; i--)
            {
                executeEvent = _eventList[i].Value;
                if (executeEvent.m_boClosed)
                {
                    _closedEventList.Add(executeEvent);
                    _eventList.RemoveAt(i);
                    _registeredEvents.TryRemove(executeEvent, out _);
                    continue;
                }
                if (executeEvent.m_boActive && (currentTick - executeEvent.m_dwRunStart) > executeEvent.m_dwRunTick)
                {
                    executeEvent.m_dwRunStart = currentTick;
                    executeEvent.Run();
                    if (executeEvent.m_boClosed)
                    {
                        _closedEventList.Add(executeEvent);
                        _eventList.RemoveAt(i);
                        _registeredEvents.TryRemove(executeEvent, out _);
                    }
                }
            }

            for (var i = _closedEventList.Count - 1; i >= 0; i--)
            {
                executeEvent = _closedEventList[i];
                if ((currentTick - executeEvent.m_dwCloseTick) > 5 * 60 * 1000)
                {
                    _closedEventList.RemoveAt(i);
                    executeEvent = null;
                }
            }
        }

        public Event GetEvent(Envirnoment Envir, int nX, int nY, int nType)
        {
            Event result = null;
            long newestSequence = long.MinValue;
            foreach (KeyValuePair<Event, long> item in _registeredEvents)
            {
                Event currentEvent = item.Key;
                if (currentEvent.m_nEventType == nType)
                {
                    if (currentEvent.m_Envir == Envir && currentEvent.m_nX == nX && currentEvent.m_nY == nY
                        && item.Value > newestSequence)
                    {
                        result = currentEvent;
                        newestSequence = item.Value;
                    }
                }
            }
            return result;
        }

        public bool AddEvent(Event @event)
        {
            ArgumentNullException.ThrowIfNull(@event);
            long sequence = Interlocked.Increment(ref _sequence);
            if (!_registeredEvents.TryAdd(@event, sequence))
            {
                return true;
            }
            if (_pendingEvents.TryEnqueue(new RegisteredEvent(sequence, @event)))
            {
                return true;
            }

            _registeredEvents.TryRemove(@event, out _);
            @event.m_boClosed = true;
            @event.Close();
            M2Share.ErrorMessage($"事件注册队列已满，事件已关闭：capacity={PendingCapacity}, type={@event.m_nEventType}");
            return false;
        }

        public IList<Event> GetEventsSnapshot()
        {
            return _registeredEvents
                .OrderBy(static item => item.Value)
                .Select(static item => item.Key)
                .ToList();
        }
    }
}

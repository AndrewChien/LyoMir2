using System.Collections;

namespace GameSvr.Runtime
{
    public enum SellOffCompletedParticipant : byte
    {
        Seller = 0,
        Buyer = 1
    }

    public readonly record struct SellOffPurchaseReservation(
        Guid ReservationId,
        long ListingId,
        long ReservedRevision,
        string BuyerName,
        TDealOffInfo Deal);

    public readonly record struct SellOffSellerActionReservation(
        Guid ReservationId,
        long ListingId,
        long ReservedRevision,
        string SellerName,
        byte PreviousState,
        TDealOffInfo Deal);

    public sealed partial class SellOffMarketRuntimeService : IList<TDealOffInfo>
    {
        private readonly object _syncRoot = new();
        private readonly List<TDealOffInfo> _items = new();
        private long _nextListingId;

        public int Count
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _items.Count;
                    }
                }
            }
        }

        public bool IsReadOnly => false;

        public TDealOffInfo this[int index]
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _items[index];
                    }
                }
            }
            set
            {
                if (TryDispatchRequiredWrite("set-item", () => SetItemCore(index, value))) return;
                SetItemCore(index, value);
            }
        }

        internal IList<TDealOffInfo> CreateCompatibilityView()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new CompatibilityView(this, _items.ToArray());
                }
            }
        }

        public void ReplaceAll(IEnumerable<TDealOffInfo> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            var replacement = items.ToArray();
            if (TryDispatchRequiredWrite("replace-all", () => ReplaceAllCore(replacement))) return;
            ReplaceAllCore(replacement);
        }

        private void ReplaceAllCore(TDealOffInfo[] replacement)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _items.Clear();
                    var listingIds = new HashSet<long>();
                    for (var index = 0; index < replacement.Length; index++)
                    {
                        TDealOffInfo item = replacement[index];
                        PrepareListingLocked(item, -1, listingIds);
                        _items.Add(item);
                    }
                }
            }
        }

        public TDealOffInfo[] Snapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.ToArray();
                }
            }
        }

        public bool TryGetListing(long listingId, out TDealOffInfo deal, out long revision)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    deal = FindListingLocked(listingId);
                    revision = deal?.Revision ?? 0;
                    return deal != null;
                }
            }
        }

        public bool TryReservePurchase(
            long listingId,
            long expectedRevision,
            string buyerName,
            out SellOffPurchaseReservation reservation)
        {
            string normalizedBuyer = buyerName?.Trim() ?? string.Empty;
            reservation = default;
            if (string.IsNullOrWhiteSpace(normalizedBuyer))
            {
                return false;
            }

            Guid reservationId = Guid.NewGuid();
            string reservationIdText = reservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "reserve-purchase",
                () => TryReservePurchaseCore(
                    listingId,
                    expectedRevision,
                    normalizedBuyer,
                    reservationId,
                    reservationIdText),
                out ReservationAttempt attempt);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                reservation = attempt.Reservation;
                return dispatch == MarketWriteDispatch.Completed && attempt.Success;
            }

            attempt = TryReservePurchaseCore(
                listingId,
                expectedRevision,
                normalizedBuyer,
                reservationId,
                reservationIdText);
            reservation = attempt.Reservation;
            return attempt.Success;
        }

        private ReservationAttempt TryReservePurchaseCore(
            long listingId,
            long expectedRevision,
            string normalizedBuyer,
            Guid reservationId,
            string reservationIdText)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(listingId);
                    if (deal == null
                        || deal.N != 0
                        || deal.Revision != expectedRevision
                        || !BuyerMatches(deal.sBuyCharName, normalizedBuyer))
                    {
                        return default;
                    }

                    deal.sReservationId = reservationIdText;
                    deal.sReservedBuyerName = normalizedBuyer;
                    deal.nReservedPreviousState = deal.N;
                    deal.nReservedSellGold = deal.nSellGold;
                    deal.sReservedBuyCharName = deal.sBuyCharName ?? string.Empty;
                    deal.N = 4;
                    deal.Revision = NextRevision(deal.Revision);
                    SellOffPurchaseReservation reservation = new(
                        reservationId,
                        deal.ListingId,
                        deal.Revision,
                        normalizedBuyer,
                        deal);
                    return new ReservationAttempt(true, reservation);
                }
            }
        }

        public bool TryCommitPurchase(
            in SellOffPurchaseReservation reservation,
            byte completedState,
            int sellerReceives)
        {
            if (completedState is not (1 or 2) || sellerReceives < 0)
            {
                return false;
            }

            SellOffPurchaseReservation reservationSnapshot = reservation;
            string reservationIdText = reservationSnapshot.ReservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "commit-purchase",
                () => TryCommitPurchaseCore(
                    reservationSnapshot,
                    reservationIdText,
                    completedState,
                    sellerReceives),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCommitPurchaseCore(
                reservationSnapshot,
                reservationIdText,
                completedState,
                sellerReceives);
        }

        private bool TryCommitPurchaseCore(
            in SellOffPurchaseReservation reservationSnapshot,
            string reservationIdText,
            byte completedState,
            int sellerReceives)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(reservationSnapshot.ListingId);
                    if (!ReservationMatches(deal, reservationSnapshot, reservationIdText))
                    {
                        return false;
                    }

                    deal.sBuyCharName = reservationSnapshot.BuyerName;
                    deal.nSellGold = sellerReceives;
                    deal.N = completedState;
                    ClearReservation(deal);
                    deal.Revision = NextRevision(deal.Revision);
                    return true;
                }
            }
        }

        public bool TryCancelPurchase(in SellOffPurchaseReservation reservation)
        {
            SellOffPurchaseReservation reservationSnapshot = reservation;
            string reservationIdText = reservationSnapshot.ReservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "cancel-purchase",
                () => TryCancelPurchaseCore(reservationSnapshot, reservationIdText),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCancelPurchaseCore(reservationSnapshot, reservationIdText);
        }

        private bool TryCancelPurchaseCore(
            in SellOffPurchaseReservation reservationSnapshot,
            string reservationIdText)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(reservationSnapshot.ListingId);
                    if (!ReservationMatches(deal, reservationSnapshot, reservationIdText))
                    {
                        return false;
                    }

                    deal.N = deal.nReservedPreviousState <= 3 ? deal.nReservedPreviousState : (byte)0;
                    deal.nSellGold = Math.Max(0, deal.nReservedSellGold);
                    deal.sBuyCharName = deal.sReservedBuyCharName ?? string.Empty;
                    ClearReservation(deal);
                    deal.Revision = NextRevision(deal.Revision);
                    return true;
                }
            }
        }

        public bool TryCancelDirectedPurchase(
            long listingId,
            long expectedRevision,
            string sellerName,
            string buyerName)
        {
            string normalizedSeller = sellerName?.Trim() ?? string.Empty;
            string normalizedBuyer = buyerName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedSeller) || string.IsNullOrWhiteSpace(normalizedBuyer))
            {
                return false;
            }

            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "cancel-directed-purchase",
                () => TryCancelDirectedPurchaseCore(
                    listingId,
                    expectedRevision,
                    normalizedSeller,
                    normalizedBuyer),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCancelDirectedPurchaseCore(
                listingId,
                expectedRevision,
                normalizedSeller,
                normalizedBuyer);
        }

        private bool TryCancelDirectedPurchaseCore(
            long listingId,
            long expectedRevision,
            string sellerName,
            string buyerName)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(listingId);
                    if (deal == null
                        || deal.N != 0
                        || deal.Revision != expectedRevision
                        || !string.Equals(deal.sDealCharName, sellerName, StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrWhiteSpace(deal.sBuyCharName)
                        || string.Equals(deal.sBuyCharName, "*", StringComparison.OrdinalIgnoreCase)
                        || !string.Equals(deal.sBuyCharName, buyerName, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    deal.N = 3;
                    deal.Revision = NextRevision(deal.Revision);
                    return true;
                }
            }
        }

        public bool TryReserveSellerWithdrawal(
            long listingId,
            long expectedRevision,
            string sellerName,
            out SellOffSellerActionReservation reservation)
        {
            return TryReserveSellerAction(
                listingId,
                expectedRevision,
                sellerName,
                allowAvailable: true,
                allowBuyerCancelled: true,
                allowPendingProceeds: false,
                out reservation);
        }

        public bool TryReserveSellerProceeds(
            long listingId,
            long expectedRevision,
            string sellerName,
            out SellOffSellerActionReservation reservation)
        {
            return TryReserveSellerAction(
                listingId,
                expectedRevision,
                sellerName,
                allowAvailable: false,
                allowBuyerCancelled: false,
                allowPendingProceeds: true,
                out reservation);
        }

        private bool TryReserveSellerAction(
            long listingId,
            long expectedRevision,
            string sellerName,
            bool allowAvailable,
            bool allowBuyerCancelled,
            bool allowPendingProceeds,
            out SellOffSellerActionReservation reservation)
        {
            string normalizedSeller = sellerName?.Trim() ?? string.Empty;
            reservation = default;
            if (string.IsNullOrWhiteSpace(normalizedSeller))
            {
                return false;
            }

            Guid reservationId = Guid.NewGuid();
            string reservationIdText = reservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "reserve-seller-action",
                () => TryReserveSellerActionCore(
                    listingId,
                    expectedRevision,
                    normalizedSeller,
                    reservationId,
                    reservationIdText,
                    allowAvailable,
                    allowBuyerCancelled,
                    allowPendingProceeds),
                out SellerActionReservationAttempt attempt);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                reservation = attempt.Reservation;
                return dispatch == MarketWriteDispatch.Completed && attempt.Success;
            }

            attempt = TryReserveSellerActionCore(
                listingId,
                expectedRevision,
                normalizedSeller,
                reservationId,
                reservationIdText,
                allowAvailable,
                allowBuyerCancelled,
                allowPendingProceeds);
            reservation = attempt.Reservation;
            return attempt.Success;
        }

        private SellerActionReservationAttempt TryReserveSellerActionCore(
            long listingId,
            long expectedRevision,
            string sellerName,
            Guid reservationId,
            string reservationIdText,
            bool allowAvailable,
            bool allowBuyerCancelled,
            bool allowPendingProceeds)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(listingId);
                    if (deal == null
                        || deal.Revision != expectedRevision
                        || !string.Equals(deal.sDealCharName, sellerName, StringComparison.OrdinalIgnoreCase)
                        || !((allowAvailable && deal.N == 0)
                             || (allowBuyerCancelled && deal.N == 3)
                             || (allowPendingProceeds && deal.N == 1)))
                    {
                        return default;
                    }

                    byte previousState = deal.N;
                    deal.sReservationId = reservationIdText;
                    deal.sReservedBuyerName = sellerName;
                    deal.nReservedPreviousState = previousState;
                    deal.nReservedSellGold = deal.nSellGold;
                    deal.sReservedBuyCharName = deal.sBuyCharName ?? string.Empty;
                    deal.N = 4;
                    deal.Revision = NextRevision(deal.Revision);
                    SellOffSellerActionReservation reservation = new(
                        reservationId,
                        deal.ListingId,
                        deal.Revision,
                        sellerName,
                        previousState,
                        deal);
                    return new SellerActionReservationAttempt(true, reservation);
                }
            }
        }

        public bool TryCommitSellerWithdrawal(in SellOffSellerActionReservation reservation)
        {
            SellOffSellerActionReservation snapshot = reservation;
            string reservationIdText = snapshot.ReservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "commit-seller-withdrawal",
                () => TryCommitSellerWithdrawalCore(snapshot, reservationIdText),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCommitSellerWithdrawalCore(snapshot, reservationIdText);
        }

        private bool TryCommitSellerWithdrawalCore(
            in SellOffSellerActionReservation reservation,
            string reservationIdText)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(reservation.ListingId);
                    if (!SellerActionReservationMatches(deal, reservation, reservationIdText)
                        || reservation.PreviousState is not (0 or 3))
                    {
                        return false;
                    }

                    return _items.Remove(deal);
                }
            }
        }

        public bool TryCommitSellerProceeds(in SellOffSellerActionReservation reservation)
        {
            SellOffSellerActionReservation snapshot = reservation;
            string reservationIdText = snapshot.ReservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "commit-seller-proceeds",
                () => TryCommitSellerProceedsCore(snapshot, reservationIdText),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCommitSellerProceedsCore(snapshot, reservationIdText);
        }

        private bool TryCommitSellerProceedsCore(
            in SellOffSellerActionReservation reservation,
            string reservationIdText)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(reservation.ListingId);
                    if (!SellerActionReservationMatches(deal, reservation, reservationIdText)
                        || reservation.PreviousState != 1)
                    {
                        return false;
                    }

                    deal.N = 2;
                    ClearReservation(deal);
                    deal.Revision = NextRevision(deal.Revision);
                    return true;
                }
            }
        }

        public bool TryCancelSellerAction(in SellOffSellerActionReservation reservation)
        {
            SellOffSellerActionReservation snapshot = reservation;
            string reservationIdText = snapshot.ReservationId.ToString("N");
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "cancel-seller-action",
                () => TryCancelSellerActionCore(snapshot, reservationIdText),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryCancelSellerActionCore(snapshot, reservationIdText);
        }

        private bool TryCancelSellerActionCore(
            in SellOffSellerActionReservation reservation,
            string reservationIdText)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(reservation.ListingId);
                    if (!SellerActionReservationMatches(deal, reservation, reservationIdText))
                    {
                        return false;
                    }

                    deal.N = reservation.PreviousState;
                    deal.nSellGold = Math.Max(0, deal.nReservedSellGold);
                    deal.sBuyCharName = deal.sReservedBuyCharName ?? string.Empty;
                    ClearReservation(deal);
                    deal.Revision = NextRevision(deal.Revision);
                    return true;
                }
            }
        }

        public bool TryRemoveCompletedListing(
            long listingId,
            long expectedRevision,
            string participantName,
            SellOffCompletedParticipant participant)
        {
            string normalizedParticipant = participantName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedParticipant)
                || participant is not (SellOffCompletedParticipant.Seller or SellOffCompletedParticipant.Buyer))
            {
                return false;
            }

            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "remove-completed-listing",
                () => TryRemoveCompletedListingCore(
                    listingId,
                    expectedRevision,
                    normalizedParticipant,
                    participant),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return TryRemoveCompletedListingCore(
                listingId,
                expectedRevision,
                normalizedParticipant,
                participant);
        }

        private bool TryRemoveCompletedListingCore(
            long listingId,
            long expectedRevision,
            string participantName,
            SellOffCompletedParticipant participant)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TDealOffInfo deal = FindListingLocked(listingId);
                    if (deal == null || deal.N != 2 || deal.Revision != expectedRevision)
                    {
                        return false;
                    }

                    string expectedName = participant == SellOffCompletedParticipant.Seller
                        ? deal.sDealCharName
                        : deal.sBuyCharName;
                    return string.Equals(expectedName, participantName, StringComparison.OrdinalIgnoreCase)
                           && _items.Remove(deal);
                }
            }
        }

        public void Add(TDealOffInfo item)
        {
            if (TryDispatchRequiredWrite("add", () => AddCore(item))) return;
            AddCore(item);
        }

        public void AddRange(IEnumerable<TDealOffInfo> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            TDealOffInfo[] batch = items.ToArray();
            if (batch.Length == 0)
            {
                return;
            }
            if (Array.Exists(batch, static item => item == null))
            {
                throw new ArgumentException("寄售批次不能包含空挂单。", nameof(items));
            }

            if (TryDispatchRequiredWrite("add-range", () => AddRangeCore(batch))) return;
            AddRangeCore(batch);
        }

        private void AddCore(TDealOffInfo item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    PrepareListingLocked(item);
                    _items.Add(item);
                }
            }
        }

        private void AddRangeCore(TDealOffInfo[] batch)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var listingIds = new HashSet<long>(_items.Count + batch.Length);
                    for (var index = 0; index < _items.Count; index++)
                    {
                        TDealOffInfo existing = _items[index];
                        if (existing?.ListingId > 0)
                        {
                            listingIds.Add(existing.ListingId);
                        }
                    }
                    for (var index = 0; index < batch.Length; index++)
                    {
                        PrepareListingLocked(batch[index], -1, listingIds);
                    }
                    _items.AddRange(batch);
                }
            }
        }

        public void Clear()
        {
            if (TryDispatchRequiredWrite("clear", ClearCore)) return;
            ClearCore();
        }

        private void ClearCore()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _items.Clear();
                }
            }
        }

        public bool Contains(TDealOffInfo item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.Contains(item);
                }
            }
        }

        public void CopyTo(TDealOffInfo[] array, int arrayIndex)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _items.CopyTo(array, arrayIndex);
                }
            }
        }

        public IEnumerator<TDealOffInfo> GetEnumerator() => ((IEnumerable<TDealOffInfo>)Snapshot()).GetEnumerator();

        public int IndexOf(TDealOffInfo item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.IndexOf(item);
                }
            }
        }

        public void Insert(int index, TDealOffInfo item)
        {
            if (TryDispatchRequiredWrite("insert", () => InsertCore(index, item))) return;
            InsertCore(index, item);
        }

        private void InsertCore(int index, TDealOffInfo item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    PrepareListingLocked(item);
                    _items.Insert(index, item);
                }
            }
        }

        public bool Remove(TDealOffInfo item)
        {
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "remove",
                () => RemoveCore(item),
                out bool result);
            if (dispatch != MarketWriteDispatch.Inline)
            {
                return dispatch == MarketWriteDispatch.Completed && result;
            }

            return RemoveCore(item);
        }

        private bool RemoveCore(TDealOffInfo item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.Remove(item);
                }
            }
        }

        public void RemoveAt(int index)
        {
            if (TryDispatchRequiredWrite("remove-at", () => RemoveAtCore(index))) return;
            RemoveAtCore(index);
        }

        private void RemoveAtCore(int index)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _items.RemoveAt(index);
                }
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void PrepareListingLocked(
            TDealOffInfo item,
            int replacingIndex = -1,
            ISet<long> replacementIds = null)
        {
            ArgumentNullException.ThrowIfNull(item);
            bool duplicate = item.ListingId <= 0
                || replacementIds?.Contains(item.ListingId) == true;
            if (!duplicate && replacementIds == null)
            {
                for (var index = 0; index < _items.Count; index++)
                {
                    if (index != replacingIndex && _items[index]?.ListingId == item.ListingId)
                    {
                        duplicate = true;
                        break;
                    }
                }
            }

            if (duplicate)
            {
                item.ListingId = NextListingIdLocked();
            }
            else
            {
                _nextListingId = Math.Max(_nextListingId, item.ListingId);
            }
            replacementIds?.Add(item.ListingId);

            item.Revision = Math.Max(1, item.Revision);
            if (item.N == 4)
            {
                if (!string.IsNullOrWhiteSpace(item.sReservationId))
                {
                    item.N = item.nReservedPreviousState <= 3 ? item.nReservedPreviousState : (byte)0;
                    item.nSellGold = Math.Max(0, item.nReservedSellGold);
                    item.sBuyCharName = item.sReservedBuyCharName ?? string.Empty;
                }
                else
                {
                    item.N = 0;
                }
                ClearReservation(item);
                item.Revision = NextRevision(item.Revision);
            }
        }

        private long NextListingIdLocked()
        {
            if (_nextListingId == long.MaxValue)
            {
                throw new InvalidOperationException("寄售 listing ID 已耗尽。");
            }
            return ++_nextListingId;
        }

        private TDealOffInfo FindListingLocked(long listingId)
        {
            if (listingId <= 0)
            {
                return null;
            }
            for (var index = 0; index < _items.Count; index++)
            {
                TDealOffInfo candidate = _items[index];
                if (candidate?.ListingId == listingId)
                {
                    return candidate;
                }
            }
            return null;
        }

        private static bool BuyerMatches(string configuredBuyer, string buyer)
        {
            return string.IsNullOrWhiteSpace(configuredBuyer)
                   || string.Equals(configuredBuyer, "*", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(configuredBuyer, buyer, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ReservationMatches(
            TDealOffInfo deal,
            in SellOffPurchaseReservation reservation,
            string reservationIdText)
        {
            return deal != null
                   && deal.N == 4
                   && deal.Revision == reservation.ReservedRevision
                   && string.Equals(deal.sReservationId, reservationIdText, StringComparison.Ordinal)
                   && string.Equals(deal.sReservedBuyerName, reservation.BuyerName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool SellerActionReservationMatches(
            TDealOffInfo deal,
            in SellOffSellerActionReservation reservation,
            string reservationIdText)
        {
            return deal != null
                   && deal.N == 4
                   && deal.Revision == reservation.ReservedRevision
                   && deal.nReservedPreviousState == reservation.PreviousState
                   && string.Equals(deal.sReservationId, reservationIdText, StringComparison.Ordinal)
                   && string.Equals(deal.sReservedBuyerName, reservation.SellerName, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(deal.sDealCharName, reservation.SellerName, StringComparison.OrdinalIgnoreCase);
        }

        private static long NextRevision(long revision)
        {
            if (revision == long.MaxValue)
            {
                throw new InvalidOperationException("寄售 revision 已耗尽。");
            }
            return Math.Max(0, revision) + 1;
        }

        private static void ClearReservation(TDealOffInfo deal)
        {
            deal.sReservationId = string.Empty;
            deal.sReservedBuyerName = string.Empty;
            deal.nReservedPreviousState = 0;
            deal.nReservedSellGold = 0;
            deal.sReservedBuyCharName = string.Empty;
        }

        private void SetItemCore(int index, TDealOffInfo value)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 98, "GameSvr/Runtime/SellOffMarketRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    PrepareListingLocked(value, index);
                    _items[index] = value;
                }
            }
        }

        private readonly record struct ReservationAttempt(
            bool Success,
            SellOffPurchaseReservation Reservation);

        private readonly record struct SellerActionReservationAttempt(
            bool Success,
            SellOffSellerActionReservation Reservation);

        private sealed class CompatibilityView : IList<TDealOffInfo>
        {
            private readonly SellOffMarketRuntimeService _owner;
            private readonly TDealOffInfo[] _restoreSnapshot;

            public CompatibilityView(SellOffMarketRuntimeService owner, TDealOffInfo[] restoreSnapshot)
            {
                _owner = owner;
                _restoreSnapshot = restoreSnapshot;
            }

            public TDealOffInfo[] RestoreSnapshot => _restoreSnapshot;
            public bool BelongsTo(SellOffMarketRuntimeService owner) => ReferenceEquals(_owner, owner);
            public int Count => _owner.Count;
            public bool IsReadOnly => false;
            public TDealOffInfo this[int index] { get => _owner[index]; set => _owner[index] = value; }
            public void Add(TDealOffInfo item) => _owner.Add(item);
            public void Clear() => _owner.Clear();
            public bool Contains(TDealOffInfo item) => _owner.Contains(item);
            public void CopyTo(TDealOffInfo[] array, int arrayIndex) => _owner.CopyTo(array, arrayIndex);
            public IEnumerator<TDealOffInfo> GetEnumerator() => _owner.GetEnumerator();
            public int IndexOf(TDealOffInfo item) => _owner.IndexOf(item);
            public void Insert(int index, TDealOffInfo item) => _owner.Insert(index, item);
            public bool Remove(TDealOffInfo item) => _owner.Remove(item);
            public void RemoveAt(int index) => _owner.RemoveAt(index);
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        internal bool TryRestoreCompatibilityView(IList<TDealOffInfo> value)
        {
            if (value is not CompatibilityView view || !view.BelongsTo(this))
            {
                return false;
            }

            ReplaceAll(view.RestoreSnapshot);
            return true;
        }
    }
}

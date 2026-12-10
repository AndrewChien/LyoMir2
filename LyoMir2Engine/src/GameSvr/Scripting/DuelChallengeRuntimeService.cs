using System.Collections.Concurrent;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public enum DuelChallengeItemSource
    {
        Bag,
        Generated
    }

    public sealed class DuelChallengeItemStack
    {
        public string ItemName { get; set; } = string.Empty;
        public int Count { get; set; }
        public DuelChallengeItemSource Source { get; set; }
    }

    public sealed class DuelChallengeItemTakeResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<TUserItem> Items { get; set; } = new();
    }

    public sealed class DuelChallengeRuntimeService
    {
        private readonly object _gate = new();
        private readonly ConcurrentDictionary<string, DuelRuntimeState> _duelsByKey = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _duelKeyByPlayer = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _duelKeyByMap = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, ChallengeRuntimeState> _challengesByPlayer = new(StringComparer.OrdinalIgnoreCase);

        public DuelChallengeItemTakeResult TakeItemsFromBag(TPlayObject player, string itemName, int count)
        {
            var result = new DuelChallengeItemTakeResult();
            itemName = NormalizeItemName(itemName);
            if (player?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName) || count <= 0)
            {
                result.Message = "invalid item request";
                return result;
            }

            var indexes = new List<int>(count);
            for (var i = player.m_ItemList.Count - 1; i >= 0 && indexes.Count < count; i--)
            {
                var item = player.m_ItemList[i];
                if (!ItemNameEquals(item, itemName))
                {
                    continue;
                }

                indexes.Add(i);
            }

            if (indexes.Count < count)
            {
                result.Message = "not enough items";
                return result;
            }

            foreach (var index in indexes)
            {
                var item = player.m_ItemList[index];
                player.SendDelItems(item);
                player.m_ItemList.RemoveAt(index);
                result.Items.Add(item);
            }

            player.RecalcAbilitys();
            player.SendUpdateMsg(player, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, string.Empty);
            result.Success = true;
            return result;
        }

        public bool TryStartOrJoinDuel(
            TPlayObject player,
            string mapName,
            IReadOnlyList<TUserItem> wagerItems,
            IReadOnlyList<DuelChallengeItemStack> generatedRewards,
            out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = "player not found";
                ReturnItems(null, wagerItems, "duel invalid player");
                return false;
            }

            var envir = ResolveMap(mapName, player);
            if (envir == null)
            {
                message = "duel map not found";
                ReturnItems(player, wagerItems, "duel invalid map");
                return false;
            }

            var playerName = NormalizePlayerName(player);
            if (string.IsNullOrWhiteSpace(playerName))
            {
                message = "player name is empty";
                ReturnItems(player, wagerItems, "duel invalid player name");
                return false;
            }

            DuelRuntimeState duelToLog;
            string logAction;
            var startedAtUnix = UnixNow();
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_duelKeyByPlayer.TryGetValue(playerName, out var currentKey)
                        && _duelsByKey.TryGetValue(currentKey, out var currentDuel)
                        && currentDuel.State == DuelState.Active)
                    {
                        AddDuelItems(currentDuel, playerName, wagerItems, generatedRewards);
                        message = "duel items added";
                        duelToLog = currentDuel;
                        logAction = "items-added";
                    }
                    else
                    {
                        var mapKey = NormalizeMapName(envir.sMapName);
                        if (!_duelKeyByMap.TryGetValue(mapKey, out var duelKey)
                            || !_duelsByKey.TryGetValue(duelKey, out var duel)
                            || duel.State != DuelState.Active)
                        {
                            duelKey = mapKey;
                            duel = new DuelRuntimeState
                            {
                                Key = duelKey,
                                MapName = envir.sMapName,
                                StartedAtUnix = startedAtUnix,
                                State = DuelState.Active
                            };
                            _duelsByKey[duelKey] = duel;
                            _duelKeyByMap[mapKey] = duelKey;
                        }

                        duel.Players.Add(playerName);
                        _duelKeyByPlayer[playerName] = duel.Key;
                        AddDuelItems(duel, playerName, wagerItems, generatedRewards);
                        message = "duel started";
                        duelToLog = duel;
                        logAction = "start-or-join";
                    }
                }
            }

            Log(logAction, duelToLog, playerName);
            return true;
        }

        public bool TryClaimDuelItems(TPlayObject player, out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = "player not found";
                return false;
            }

            List<TUserItem> itemsToGive = null;
            DuelRuntimeState claimedDuel = null;
            var playerName = NormalizePlayerName(player);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!TryGetPlayerDuelLocked(playerName, out claimedDuel))
                    {
                        message = "duel state not found";
                        return false;
                    }

                    if (claimedDuel.State == DuelState.Active)
                    {
                        if (claimedDuel.Players.Count <= 1)
                        {
                            FinishDuelLocked(claimedDuel, playerName, null, DuelFinishReason.ManualClaim);
                        }
                        else
                        {
                            message = "duel still active";
                            return false;
                        }
                    }

                    var canClaim = string.Equals(claimedDuel.WinnerName, playerName, StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrWhiteSpace(claimedDuel.WinnerName)
                        || claimedDuel.Players.Count <= 1;
                    if (!canClaim || claimedDuel.ClaimedPlayers.Contains(playerName))
                    {
                        message = "duel reward unavailable";
                        return false;
                    }

                    itemsToGive = claimedDuel.Items.Select(CloneItem).ToList();
                    claimedDuel.ClaimedPlayers.Add(playerName);
                    if (IsDuelClaimComplete(claimedDuel))
                    {
                        RemoveDuelLocked(claimedDuel);
                    }
                }
            }

            GiveItems(player, itemsToGive, "duel reward");
            message = "duel reward claimed";
            Log("claim", claimedDuel, playerName);
            return true;
        }

        public bool TryStartChallenge(
            TPlayObject player,
            string challengeMapName,
            int challengeX,
            int challengeY,
            IReadOnlyList<TUserItem> backupItems,
            out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = "player not found";
                ReturnItems(null, backupItems, "challenge invalid player");
                return false;
            }

            var envir = ResolveMap(challengeMapName, player);
            if (envir == null)
            {
                message = "challenge map not found";
                ReturnItems(player, backupItems, "challenge invalid map");
                return false;
            }

            var playerName = NormalizePlayerName(player);
            var state = new ChallengeRuntimeState
            {
                PlayerName = playerName,
                SourceMapName = player.m_PEnvir?.sMapName ?? player.m_sMapName,
                SourceX = player.m_nCurrX,
                SourceY = player.m_nCurrY,
                ChallengeMapName = envir.sMapName,
                ChallengeX = challengeX,
                ChallengeY = challengeY,
                Items = CloneItems(backupItems),
                StartedAtUnix = UnixNow()
            };

            ChallengeRuntimeState oldState = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _challengesByPlayer.TryRemove(playerName, out oldState);
                    _challengesByPlayer[playerName] = state;
                }
            }

            if (oldState?.Items.Count > 0)
            {
                GiveItems(player, oldState.Items, "previous challenge backup");
            }

            message = "challenge started";
            Log("challenge-start player=" + playerName + " map=" + state.ChallengeMapName + " items=" + state.Items.Count);
            return true;
        }

        public bool TryReturnChallengeBackupItems(TPlayObject player, out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = "player not found";
                return false;
            }

            var playerName = NormalizePlayerName(player);
            ChallengeRuntimeState state = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_challengesByPlayer.TryRemove(playerName, out state))
                    {
                        message = "challenge backup not found";
                        return false;
                    }
                }
            }

            GiveItems(player, state.Items, "challenge backup");
            message = "challenge backup returned";
            Log("challenge-return player=" + playerName + " items=" + state.Items.Count);
            return true;
        }

        public bool TryGetDuelMap(TPlayObject player, string selector, out string mapName)
        {
            mapName = string.Empty;
            selector = (selector ?? string.Empty).Trim();
            var hasExplicitSelector = !string.IsNullOrWhiteSpace(selector) && !LooksLikeVariable(selector);
            var normalizedMap = string.Empty;
            var playerName = string.Empty;
            if (hasExplicitSelector)
            {
                var envir = ResolveMap(selector, player);
                normalizedMap = NormalizeMapName(envir?.sMapName ?? selector);
            }
            else
            {
                playerName = NormalizePlayerName(player);
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (hasExplicitSelector)
                    {
                        if (_duelKeyByMap.TryGetValue(normalizedMap, out var key)
                            && _duelsByKey.TryGetValue(key, out var duel)
                            && duel.State == DuelState.Active)
                        {
                            mapName = duel.MapName;
                            return true;
                        }

                        return false;
                    }

                    if (TryGetPlayerDuelLocked(playerName, out var playerDuel))
                    {
                        mapName = playerDuel.MapName;
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsMapDueling(string mapName)
        {
            var normalizedMap = NormalizeMapName(mapName);
            if (string.IsNullOrWhiteSpace(normalizedMap))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _duelKeyByMap.TryGetValue(normalizedMap, out var key)
                        && _duelsByKey.TryGetValue(key, out var duel)
                        && duel.State == DuelState.Active;
                }
            }
        }

        public bool IsHumanDueling(string playerName)
        {
            playerName = NormalizePlayerName(playerName);
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return TryGetPlayerDuelLocked(playerName, out var duel) && duel.State == DuelState.Active;
                }
            }
        }

        public void HandlePlayerSpaceMove(TPlayObject player, string sourceMapName, string targetMapName, bool success)
        {
            if (player == null || !success)
            {
                return;
            }

            var playerName = NormalizePlayerName(player);
            var normalizedSource = NormalizeMapName(sourceMapName);
            var normalizedTarget = NormalizeMapName(targetMapName);
            if (string.Equals(normalizedSource, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ChallengeRuntimeState challengeToReturn = null;
            DuelRuntimeState duelToFinish = null;
            List<TUserItem> duelRefundItems = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_challengesByPlayer.TryGetValue(playerName, out var challenge)
                        && string.Equals(NormalizeMapName(challenge.ChallengeMapName), normalizedSource, StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(NormalizeMapName(challenge.ChallengeMapName), normalizedTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        _challengesByPlayer.TryRemove(playerName, out challengeToReturn);
                    }

                    if (TryGetPlayerDuelLocked(playerName, out var duel)
                        && string.Equals(NormalizeMapName(duel.MapName), normalizedSource, StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(NormalizeMapName(duel.MapName), normalizedTarget, StringComparison.OrdinalIgnoreCase)
                        && duel.State == DuelState.Active)
                    {
                        FinishDuelLocked(duel, null, playerName, DuelFinishReason.LeaveMap);
                        duelToFinish = duel;
                        if (duel.Players.Count <= 1 && string.Equals(duel.WinnerName, playerName, StringComparison.OrdinalIgnoreCase))
                        {
                            duelRefundItems = duel.Items.Select(CloneItem).ToList();
                            RemoveDuelLocked(duel);
                        }
                    }
                }
            }

            if (challengeToReturn != null)
            {
                GiveItems(player, challengeToReturn.Items, "challenge leave backup");
                Log("challenge-leave-return player=" + playerName + " items=" + challengeToReturn.Items.Count);
            }

            if (duelRefundItems != null && duelRefundItems.Count > 0)
            {
                GiveItems(player, duelRefundItems, "duel leave refund");
            }

            if (duelToFinish != null)
            {
                Log("duel-leave player=" + playerName + " key=" + duelToFinish.Key);
            }
        }

        public void HandlePlayerDeath(TPlayObject player, TBaseObject killer)
        {
            if (player == null)
            {
                return;
            }

            var playerName = NormalizePlayerName(player);
            TPlayObject winner = killer as TPlayObject;
            var winnerName = NormalizePlayerName(winner);
            DuelRuntimeState duel = null;
            ChallengeRuntimeState challengeToReturn = null;
            List<TUserItem> duelRefundItems = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _challengesByPlayer.TryRemove(playerName, out challengeToReturn);
                    if (TryGetPlayerDuelLocked(playerName, out duel) && duel.State == DuelState.Active)
                    {
                        if (string.IsNullOrWhiteSpace(winnerName) || !duel.Players.Contains(winnerName))
                        {
                            winnerName = duel.Players.FirstOrDefault(name => !string.Equals(name, playerName, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
                        }

                        FinishDuelLocked(duel, winnerName, playerName, DuelFinishReason.Death);
                        if (duel.Players.Count <= 1 && string.Equals(duel.WinnerName, playerName, StringComparison.OrdinalIgnoreCase))
                        {
                            duelRefundItems = duel.Items.Select(CloneItem).ToList();
                            RemoveDuelLocked(duel);
                        }
                    }
                }
            }

            if (challengeToReturn != null)
            {
                GiveItems(player, challengeToReturn.Items, "challenge death backup");
                Log("challenge-death-return player=" + playerName + " items=" + challengeToReturn.Items.Count);
            }

            if (duelRefundItems != null && duelRefundItems.Count > 0)
            {
                GiveItems(player, duelRefundItems, "duel single-player refund");
            }

            if (duel != null)
            {
                Log("death-finish", duel, playerName);
            }
        }

        public void HandlePlayerLogout(TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            var playerName = NormalizePlayerName(player);
            ChallengeRuntimeState challengeToReturn = null;
            DuelRuntimeState duelToFinish = null;
            List<TUserItem> duelRefundItems = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 32, "GameSvr/Scripting/DuelChallengeRuntimeService.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _challengesByPlayer.TryRemove(playerName, out challengeToReturn);
                    if (TryGetPlayerDuelLocked(playerName, out var duel) && duel.State == DuelState.Active)
                    {
                        FinishDuelLocked(duel, null, playerName, DuelFinishReason.Logout);
                        duelToFinish = duel;
                        if (duel.Players.Count <= 1 && string.Equals(duel.WinnerName, playerName, StringComparison.OrdinalIgnoreCase))
                        {
                            duelRefundItems = duel.Items.Select(CloneItem).ToList();
                            RemoveDuelLocked(duel);
                        }
                    }
                }
            }

            if (challengeToReturn != null)
            {
                GiveItems(player, challengeToReturn.Items, "challenge logout backup");
                Log("challenge-logout-return player=" + playerName + " items=" + challengeToReturn.Items.Count);
            }

            if (duelRefundItems != null && duelRefundItems.Count > 0)
            {
                GiveItems(player, duelRefundItems, "duel logout refund");
            }

            if (duelToFinish != null)
            {
                Log("duel-logout player=" + playerName + " key=" + duelToFinish.Key);
            }
        }

        private void AddDuelItems(
            DuelRuntimeState duel,
            string ownerName,
            IReadOnlyList<TUserItem> wagerItems,
            IReadOnlyList<DuelChallengeItemStack> generatedRewards)
        {
            if (wagerItems != null)
            {
                foreach (var item in wagerItems)
                {
                    if (item != null)
                    {
                        duel.Items.Add(CloneItem(item));
                    }
                }
            }

            if (generatedRewards != null)
            {
                foreach (var reward in generatedRewards)
                {
                    if (reward == null || reward.Count <= 0 || string.IsNullOrWhiteSpace(reward.ItemName))
                    {
                        continue;
                    }

                    for (var i = 0; i < reward.Count; i++)
                    {
                        var item = CreateItem(reward.ItemName);
                        if (item != null)
                        {
                            duel.Items.Add(item);
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(ownerName))
            {
                duel.ItemOwners.TryAdd(ownerName, 0);
                duel.ItemOwners[ownerName] += (wagerItems?.Count ?? 0) + (generatedRewards?.Sum(reward => Math.Max(0, reward.Count)) ?? 0);
            }
        }

        private void FinishDuelLocked(DuelRuntimeState duel, string winnerName, string loserName, DuelFinishReason reason)
        {
            if (duel == null || duel.State != DuelState.Active)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(winnerName))
            {
                winnerName = duel.Players.FirstOrDefault(name => !string.Equals(name, loserName, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(winnerName) && duel.Players.Count <= 1)
            {
                winnerName = loserName ?? string.Empty;
            }

            duel.State = DuelState.Finished;
            duel.WinnerName = winnerName;
            duel.LoserName = loserName ?? string.Empty;
            duel.FinishReason = reason;
            duel.FinishedAtUnix = UnixNow();
            foreach (var playerName in duel.Players)
            {
                _duelKeyByPlayer.TryRemove(playerName, out _);
            }

            _duelKeyByMap.TryRemove(NormalizeMapName(duel.MapName), out _);
            if (string.IsNullOrWhiteSpace(winnerName) && duel.Items.Count == 0)
            {
                RemoveDuelLocked(duel);
            }
        }

        private bool TryGetPlayerDuelLocked(string playerName, out DuelRuntimeState duel)
        {
            duel = null;
            if (string.IsNullOrWhiteSpace(playerName) || !_duelKeyByPlayer.TryGetValue(playerName, out var key))
            {
                foreach (var pair in _duelsByKey)
                {
                    if (pair.Value.State != DuelState.Finished || !string.Equals(pair.Value.WinnerName, playerName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    duel = pair.Value;
                    return true;
                }

                return false;
            }

            return _duelsByKey.TryGetValue(key, out duel);
        }

        private void RemoveDuelLocked(DuelRuntimeState duel)
        {
            if (duel == null)
            {
                return;
            }

            _duelsByKey.TryRemove(duel.Key, out _);
            _duelKeyByMap.TryRemove(NormalizeMapName(duel.MapName), out _);
            foreach (var playerName in duel.Players)
            {
                _duelKeyByPlayer.TryRemove(playerName, out _);
            }
        }

        private static bool IsDuelClaimComplete(DuelRuntimeState duel)
        {
            if (duel == null)
            {
                return true;
            }

            return string.IsNullOrWhiteSpace(duel.WinnerName) || duel.ClaimedPlayers.Contains(duel.WinnerName);
        }

        private static void GiveItems(TPlayObject player, IReadOnlyList<TUserItem> items, string reason)
        {
            if (player == null || items == null || items.Count == 0)
            {
                return;
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null)
                {
                    continue;
                }

                if (player.AddItemToBag(item))
                {
                    player.SendAddItem(item);
                }
                else
                {
                    player.DropItemDown(item, 3, false, player, player);
                }
            }

            player.RecalcAbilitys();
            player.SendUpdateMsg(player, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, string.Empty);
            Log(reason + " player=" + player.m_sCharName + " items=" + items.Count);
        }

        private static void ReturnItems(TPlayObject player, IReadOnlyList<TUserItem> items, string reason)
        {
            GiveItems(player, items, reason);
        }

        private static List<TUserItem> CloneItems(IReadOnlyList<TUserItem> items)
        {
            if (items == null || items.Count == 0)
            {
                return new List<TUserItem>(0);
            }

            var result = new List<TUserItem>(items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i] != null)
                {
                    result.Add(CloneItem(items[i]));
                }
            }

            return result;
        }

        private static TUserItem CloneItem(TUserItem item)
        {
            return item == null ? null : new TUserItem(item);
        }

        private static TUserItem CreateItem(string itemName)
        {
            var item = new TUserItem();
            if (M2Share.UserEngine?.CopyToUserItemFromName(itemName, ref item) == true && item.wIndex > 0)
            {
                return item;
            }

            return null;
        }

        private static bool ItemNameEquals(TUserItem item, string itemName)
        {
            if (item == null || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var stdName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
            var displayName = ItmUnit.GetItemName(item);
            return string.Equals(stdName, itemName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(displayName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private static Envirnoment ResolveMap(string mapName, TPlayObject player)
        {
            mapName = NormalizeMapName(mapName);
            if (!string.IsNullOrWhiteSpace(mapName))
            {
                return M2Share.MapManager?.FindMap(mapName);
            }

            return player?.m_PEnvir ?? M2Share.MapManager?.FindMap(player?.m_sMapName);
        }

        private static string NormalizeItemName(string itemName)
        {
            return (itemName ?? string.Empty).Trim();
        }

        private static string NormalizeMapName(string mapName)
        {
            return (mapName ?? string.Empty).Trim();
        }

        private static string NormalizePlayerName(TPlayObject player)
        {
            return NormalizePlayerName(player?.m_sCharName);
        }

        private static string NormalizePlayerName(string playerName)
        {
            return (playerName ?? string.Empty).Trim();
        }

        private static bool LooksLikeVariable(string value)
        {
            value = (value ?? string.Empty).Trim();
            return value.StartsWith("<", StringComparison.Ordinal)
                || value.StartsWith("$", StringComparison.Ordinal)
                || IsLegacyIndexedVariable(value);
        }

        private static bool IsLegacyIndexedVariable(string value)
        {
            return value.Length >= 2
                && (value[0] == 'S' || value[0] == 's' || value[0] == 'N' || value[0] == 'n')
                && char.IsDigit(value[1]);
        }

        private static long UnixNow()
        {
            return DateTimeOffset.Now.ToUnixTimeSeconds();
        }

        private static void Log(string action, DuelRuntimeState duel, string playerName)
        {
            Log("duel-" + action + " key=" + duel?.Key + " map=" + duel?.MapName + " player=" + playerName + " state=" + duel?.State + " items=" + (duel?.Items.Count ?? 0));
        }

        private static void Log(string message)
        {
            M2Share.MainOutMessage("[DuelChallenge] " + message);
        }

        private sealed class DuelRuntimeState
        {
            public string Key { get; set; } = string.Empty;
            public string MapName { get; set; } = string.Empty;
            public HashSet<string> Players { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, int> ItemOwners { get; } = new(StringComparer.OrdinalIgnoreCase);
            public List<TUserItem> Items { get; } = new();
            public HashSet<string> ClaimedPlayers { get; } = new(StringComparer.OrdinalIgnoreCase);
            public DuelState State { get; set; }
            public string WinnerName { get; set; } = string.Empty;
            public string LoserName { get; set; } = string.Empty;
            public DuelFinishReason FinishReason { get; set; }
            public long StartedAtUnix { get; set; }
            public long FinishedAtUnix { get; set; }
        }

        private sealed class ChallengeRuntimeState
        {
            public string PlayerName { get; set; } = string.Empty;
            public string SourceMapName { get; set; } = string.Empty;
            public int SourceX { get; set; }
            public int SourceY { get; set; }
            public string ChallengeMapName { get; set; } = string.Empty;
            public int ChallengeX { get; set; }
            public int ChallengeY { get; set; }
            public List<TUserItem> Items { get; set; } = new();
            public long StartedAtUnix { get; set; }
        }

        private enum DuelState
        {
            Active,
            Finished
        }

        private enum DuelFinishReason
        {
            ManualClaim,
            Death,
            LeaveMap,
            Logout
        }
    }
}

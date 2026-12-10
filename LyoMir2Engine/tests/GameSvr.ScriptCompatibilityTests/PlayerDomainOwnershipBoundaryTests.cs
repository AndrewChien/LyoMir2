using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class PlayerDomainOwnershipBoundaryTests
{
    [Fact]
    public void InventoryStorageTradeAndEquipmentRemainOwnedByPlayerDomainObject()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 2));
        var player = new TPlayObject { m_WAbil = new TAbility { HP = 100, MaxHP = 100 } };
        IList<TUserItem> bag = player.m_ItemList;
        IList<TUserItem> storage = player.m_StorageItemList;
        IList<TUserItem> unlimitedStorage = player.m_UnlimitedStorageItemList;
        IList<TUserItem> deal = player.m_DealItemList;
        IList<TUserMagic> magics = player.m_MagicList;
        TUserItem[] equipment = player.m_UseItems;
        var bagItem = new TUserItem { MakeIndex = 101 };
        var storageItem = new TUserItem { MakeIndex = 102 };
        var dealItem = new TUserItem { MakeIndex = 103 };
        bag.Add(bagItem);
        storage.Add(storageItem);
        deal.Add(dealItem);
        player.m_nDealGolds = 500;

        host.ProcessTick(new List<TPlayObject> { player });
        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot snapshot));

        Assert.Same(bag, player.m_ItemList);
        Assert.Same(storage, player.m_StorageItemList);
        Assert.Same(unlimitedStorage, player.m_UnlimitedStorageItemList);
        Assert.Same(deal, player.m_DealItemList);
        Assert.Same(magics, player.m_MagicList);
        Assert.Same(equipment, player.m_UseItems);
        Assert.Same(bagItem, player.m_ItemList[0]);
        Assert.Same(storageItem, player.m_StorageItemList[0]);
        Assert.Same(dealItem, player.m_DealItemList[0]);
        Assert.Equal(500, player.m_nDealGolds);
        Assert.DoesNotContain(
            typeof(PlayerProjectionSnapshot).GetProperties(),
            property => IsDomainCollectionName(property.Name));
    }

    [Fact]
    public void NpcParcelMailWorkflowRemainsOnPlayerFacadeAndOutsideProjectionSchema()
    {
        MethodInfo preview = typeof(TPlayObject).GetMethod(nameof(TPlayObject.ClientNpcParcelPreview))!;
        MethodInfo send = typeof(TPlayObject).GetMethod(nameof(TPlayObject.ClientNpcParcelSend))!;
        MethodInfo collect = typeof(TPlayObject).GetMethod(nameof(TPlayObject.ClientNpcParcelCollect))!;

        Assert.NotNull(preview);
        Assert.NotNull(send);
        Assert.NotNull(collect);
        foreach (FieldInfo field in GetProjectionFields())
        {
            Assert.False(IsDomainCollectionName(field.Name));
            Assert.DoesNotContain("Parcel", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Mail", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static IEnumerable<FieldInfo> GetProjectionFields()
    {
        Type[] types =
        {
            typeof(PlayerIdentityComponent),
            typeof(TransformComponent),
            typeof(PlayerVisibilityComponent),
            typeof(PlayerMovementComponent),
            typeof(PlayerVitalsComponent),
            typeof(PlayerCombatHotComponent),
            typeof(PlayerRuntimeFlagsComponent)
        };
        return types.SelectMany(type => type.GetFields(BindingFlags.Instance | BindingFlags.Public));
    }

    private static bool IsDomainCollectionName(string name) =>
        name.Contains("Inventory", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Bag", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Storage", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Warehouse", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Trade", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Deal", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Mail", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Parcel", StringComparison.OrdinalIgnoreCase);
}
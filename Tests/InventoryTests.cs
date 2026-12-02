using FarmGame.Items;

namespace FarmGame.Tests;

/// <summary>Susun ulang tas dengan drag & drop: pindah, tukar, gabung.</summary>
public class InventoryTests
{
    private static Resource Wood() => new("wood", "Kayu", "", 2);

    [Fact]
    public void MoveSlot_ToEmpty_Moves()
    {
        var bag = new Inventory(6);
        bag.SetSlot(0, new ItemStack(new Hoe(), 1));
        bag.MoveSlot(0, 4);
        Assert.Null(bag.GetSlot(0));
        Assert.IsType<Hoe>(bag.GetSlot(4)!.Item);
    }

    [Fact]
    public void MoveSlot_DifferentItems_Swap()
    {
        var bag = new Inventory(6);
        bag.SetSlot(0, new ItemStack(new Hoe(), 1));
        bag.SetSlot(1, new ItemStack(new Axe(), 1));
        bag.MoveSlot(0, 1);
        Assert.IsType<Axe>(bag.GetSlot(0)!.Item);
        Assert.IsType<Hoe>(bag.GetSlot(1)!.Item);
    }

    [Fact]
    public void MoveSlot_SameKind_MergesAndKeepsLeftover()
    {
        var bag = new Inventory(6);
        bag.SetSlot(0, new ItemStack(Wood(), 10));
        bag.SetSlot(1, new ItemStack(Wood(), 995));
        bag.MoveSlot(0, 1);
        Assert.Equal(999, bag.GetSlot(1)!.Quantity);
        Assert.Equal(6, bag.GetSlot(0)!.Quantity);   // sisa yang tidak muat tetap di asal

        bag.SetSlot(2, new ItemStack(Wood(), 3));
        bag.MoveSlot(2, 0);
        Assert.Equal(9, bag.GetSlot(0)!.Quantity);
        Assert.Null(bag.GetSlot(2));
    }
}

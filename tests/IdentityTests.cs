using HitchcocksBirds.Core;

static class IdentityTests
{
    sealed class P { internal string Name; }

    static PoiKey House(int id, int x = 228, int rot = 0, string world = "Pregen06k01/save1")
    {
        return new PoiKey(world, id, "house_burnt_01", x, 37, -892, rot);
    }

    static void TwoInstancesOfSamePrefabAreDistinct()
    {
        var r = new PoiRegistry<P>();
        var a = r.Get(House(1), 0); var b = r.Get(House(2, 400), 0);
        a.Slots[a.Slot(0, 0)] = new P { Name = "a" };
        b.Slots[b.Slot(0, 0)] = new P { Name = "b" };
        T.Eq(2, r.Count, "contexts");
        T.Eq("a", r.Find(House(1)).Slots[a.Slot(0, 0)].Name, "a kept");
        T.Eq("b", r.Find(House(2, 400)).Slots[b.Slot(0, 0)].Name, "b kept");
    }

    static void RotationAndOriginArePartOfIdentity()
    {
        T.False(House(1).Equals(House(1, rot: 1)), "rotation");
        T.False(House(1).Equals(House(1, x: 229)), "origin");
        T.True(House(1).Equals(House(1, rot: 4)), "rotation is mod 4");
        T.Eq(House(1).GetHashCode(), House(1).GetHashCode(), "hash stable");
    }

    static void SameIndexInDifferentVolumesIsDistinct()
    {
        var c = new PoiRegistry<P>().Get(House(1), 0);
        T.False(c.Slot(0, 3).Equals(c.Slot(1, 3)), "volume");
        T.False(c.Slot(1, 3).Equals(c.Slot(1, 4)), "index");
    }

    static void ResetStartsNewGenerationOnlyForThatVolume()
    {
        var r = new PoiRegistry<P>();
        var c = r.Get(House(1), 0);
        var old0 = c.Slot(0, 0); var keep1 = c.Slot(1, 0);
        c.Slots[old0] = new P(); c.Slots[keep1] = new P();
        r.Associate(100, old0); r.Associate(101, keep1);
        T.Eq(1, r.Reset(House(1), 0, 1), "generation");
        T.False(c.Slots.ContainsKey(old0), "old slot dropped");
        T.True(c.Slots.ContainsKey(keep1), "other volume kept");
        T.False(old0.Equals(c.Slot(0, 0)), "new slot key differs");
        SlotKey s;
        T.False(r.SlotOf(100, out s), "entity of reset volume forgotten");
        T.True(r.SlotOf(101, out s), "entity of other volume kept");
    }

    static void RestoredGenerationNeverMovesBack()
    {
        var c = new PoiRegistry<P>().Get(House(1), 0);
        c.SetGeneration(2, 5); c.SetGeneration(2, 3);
        T.Eq(5, c.Generation(2), "max kept");
        T.Eq(0, c.Generation(1), "default");
    }

    static void WorldChangeClearsOnlyThatWorld()
    {
        var r = new PoiRegistry<P>();
        var a = r.Get(House(1), 0); r.Associate(5, a.Slot(0, 0));
        var b = r.Get(House(1, world: "Other/save"), 0); r.Associate(6, b.Slot(0, 0));
        r.ClearWorld("Pregen06k01/save1");
        T.Eq(1, r.Count, "contexts left");
        T.True(r.Find(House(1, world: "Other/save")) != null, "other world kept");
        SlotKey s;
        T.False(r.SlotOf(5, out s), "entity of cleared world");
        T.True(r.SlotOf(6, out s), "entity of other world");
    }

    static void EntityIdReuseReplacesOldAssociation()
    {
        var r = new PoiRegistry<P>();
        var c = r.Get(House(1), 0); var d = r.Get(House(2, 400), 0);
        r.Associate(7, c.Slot(0, 0));
        r.Associate(7, d.Slot(0, 0));
        SlotKey s; int id;
        T.True(r.SlotOf(7, out s) && s.Poi.Equals(House(2, 400)), "id points to new slot");
        T.False(r.EntityOf(c.Slot(0, 0), out id), "old slot released");
        r.Associate(8, d.Slot(0, 0));
        T.False(r.SlotOf(7, out s), "slot re-spawned with new id drops old id");
        T.Eq(1, r.EntityCount, "one entity");
    }

    static void EvictKeepsBusyAndRecentContexts()
    {
        var r = new PoiRegistry<P>();
        r.Get(House(1), 0);
        var busy = r.Get(House(2, 400), 0); r.Associate(9, busy.Slot(0, 0));
        r.Get(House(3, 600), 90);
        T.Eq(1, r.Evict(100, 60), "evicted");
        T.True(r.Find(House(1)) == null, "idle gone");
        T.True(r.Find(House(2, 400)) != null, "busy kept");
        T.True(r.Find(House(3, 600)) != null, "recent kept");
    }

    static void SwitchingPoiDoesNotClearOther()
    {
        var r = new PoiRegistry<P>();
        var a = r.Get(House(1), 0); a.Slots[a.Slot(0, 0)] = new P();
        var b = r.Get(House(2, 400), 1); b.Slots[b.Slot(0, 0)] = new P();
        T.Eq(1, r.Get(House(1), 2).Slots.Count, "first POI kept after visiting second");
    }
}

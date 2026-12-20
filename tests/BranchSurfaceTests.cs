using HitchcocksBirds.Core;

static class BranchSurfaceTests
{
    static void SlopedTriangleHeightIsMeasuredAtTheActualPoint()
    {
        float y;
        var a = new P3(0, 5, 0);
        var b = new P3(2, 6, 0);
        var c = new P3(0, 5, 2);
        T.True(BranchSurface.Height(a, b, c, new P3(1, 0, .5f), out y), "point over branch");
        T.Eq(5.5f, y, "actual height");
        T.False(BranchSurface.Height(a, b, c, new P3(1.5f, 0, 1.5f), out y), "outside triangle even if within bounds");
        T.False(BranchSurface.Height(a, new P3(0, 6, 0), c, new P3(0, 0, 1), out y), "vertical wall");
    }

    static void BranchNeedsAnActualConnectedUnderside()
    {
        T.True(BranchSurface.Underside(true, -.8f, .25f), "solid branch thickness");
        T.False(BranchSurface.Underside(true, -.8f, 0), "back of leaf card");
        T.False(BranchSurface.Underside(false, -.8f, .25f), "unrelated foliage below");
        T.False(BranchSurface.Underside(true, .8f, .25f), "upper face below");
        T.False(BranchSurface.Underside(true, -.8f, 2), "distant face");
    }
}

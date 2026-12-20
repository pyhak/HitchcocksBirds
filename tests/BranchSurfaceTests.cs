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

    static void ModelScaleIsAppliedToThicknessAndOverhang()
    {
        T.False(BranchSurface.Perchable(.08f, float.MaxValue, 1f), "8 cm twig at scale 1");
        T.True(BranchSurface.Perchable(.08f, float.MaxValue, 2f), "same twig on a 2x tree is 16 cm");
        T.False(BranchSurface.Perchable(.7f, float.MaxValue, 2f), "1.4 m is a trunk, not a branch");
        T.False(BranchSurface.Perchable(.2f, .2f, 2f), "solid overhang 40 cm above");
        T.True(BranchSurface.Perchable(.2f, .5f, 2f), "overhang 1 m above leaves room");
        T.False(BranchSurface.Perchable(.2f, float.MaxValue, 0f), "invalid scale");
    }
}

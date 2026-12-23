using OrchardCore.DisplayManagement;

namespace OrchardCore.Tests.DisplayManagement;

public class AlternateSetTests
{
    [Fact]
    public void Create_Duplicates_KeepsTheFirstOnesInOrder()
    {
        AlternateSet set = ["B", "A", "b", "C", "A"];

        Assert.Equal(["B", "A", "C"], set);
        Assert.Equal(3, set.Count);
        Assert.Equal("C", set[2]);
    }

    [Fact]
    public void Create_NoNames_ReturnsTheEmptySet()
    {
        AlternateSet set = [];

        Assert.Same(AlternateSet.Empty, set);
        Assert.Empty(set);
    }

    [Fact]
    public void Create_NullName_Throws()
        => Assert.Throws<ArgumentNullException>(() => AlternateSet.Create("A", null));

    [Fact]
    public void Add_NewName_ReturnsAnotherSetWithTheNameLast()
    {
        AlternateSet set = ["A"];

        Assert.Equal(["A", "B"], set.Add("B"));
        Assert.Equal(["A"], set);
    }

    [Fact]
    public void Add_ExistingName_ReturnsTheSameSet()
    {
        AlternateSet set = ["A", "B"];

        Assert.Same(set, set.Add("a"));
    }

    [Fact]
    public void AddRange_OtherSet_AddsTheMissingNamesLast()
    {
        AlternateSet set = ["A", "B"];

        Assert.Equal(["A", "B", "C"], set.AddRange(["B", "C"]));
        Assert.Same(set, set.AddRange([]));
        Assert.Same(set, AlternateSet.Empty.AddRange(set));
    }

    [Fact]
    public void Remove_Name_ReturnsASetWithoutIt()
    {
        AlternateSet set = ["A", "B", "C"];

        Assert.Equal(["A", "C"], set.Remove("b"));
        Assert.Same(set, set.Remove("D"));
        Assert.Same(AlternateSet.Empty, AlternateSet.Create("A").Remove("A"));
    }

    [Fact]
    public void Contains_Name_IgnoresTheCase()
    {
        AlternateSet set = ["Content__Article"];

        Assert.True(set.Contains("content__article"));
        Assert.False(set.Contains("Content"));
    }

    [Fact]
    public void Equals_SameNamesInTheSameOrder_IsTrue()
    {
        AlternateSet set = ["A", "B"];

        Assert.Equal(set, AlternateSet.Empty.Add("A").Add("B"));
        Assert.Equal(set.GetHashCode(), AlternateSet.Create("A", "B").GetHashCode());
        Assert.False(set.Equals(AlternateSet.Create("B", "A")));
        Assert.False(set.Equals(null));
    }

    [Fact]
    public void Get_SameKey_CreatesTheSetOnce()
    {
        var created = 0;
        var cache = new AlternateCache<(string ContentType, string DisplayType)>(key =>
        {
            created++;

            return [$"Content__{key.ContentType}", $"Content_{key.DisplayType}__{key.ContentType}"];
        });

        var alternates = cache.Get(("Article", "Summary"));

        Assert.Equal(["Content__Article", "Content_Summary__Article"], alternates);
        Assert.Same(alternates, cache.Get(("Article", "Summary")));
        Assert.Equal(1, created);
    }
}

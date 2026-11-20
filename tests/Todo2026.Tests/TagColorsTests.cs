using System.Text.RegularExpressions;
using Todo2026.Core.Tags;

namespace Todo2026.Tests;

// UI-05, ITEM-03 (Add TAG to ITEM 2a): the TAG palette is C# data, every entry keeps the badge text readable, and an
// implicitly created TAG gets a random color no TAG uses.
[TestClass]
public sealed class TagColorsTests
{
    private const string NeutralLavender = "#E9E6F8";

    private static readonly Regex Hex = new("^#[0-9A-F]{6}$");

    [TestMethod, TestCategory("Unit")]
    public void Palette_HasAtLeastTwelveDistinctUpperCaseColors()
    {
        Assert.IsGreaterThanOrEqualTo(12, TagColors.Palette.Count);
        Assert.HasCount(TagColors.Palette.Count, TagColors.Palette.Distinct(StringComparer.Ordinal).ToList());
        foreach (var color in TagColors.Palette)
        {
            Assert.IsTrue(Hex.IsMatch(color), $"{color} is not an upper-case #RRGGBB");
        }
    }

    // Pitfall 9: relative luminance around 0.228 is where neither text color reaches 4.5:1, so the palette keeps clear of it.
    [TestMethod, TestCategory("Unit")]
    public void Palette_EveryColorIsEitherDeepOrLight_SoBadgeTextIsReadable()
    {
        foreach (var color in TagColors.Palette)
        {
            var luminance = TagContrast.Luminance(color);
            Assert.IsTrue(luminance <= 0.10 || luminance >= 0.45, $"{color} has luminance {luminance:F3}, inside the weak band");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Palette_NeverOffersTheNeutralBadgeColor_PureBlackOrPureWhite()
    {
        CollectionAssert.DoesNotContain(TagColors.Palette.ToList(), NeutralLavender);
        CollectionAssert.DoesNotContain(TagColors.Palette.ToList(), "#000000");
        CollectionAssert.DoesNotContain(TagColors.Palette.ToList(), "#FFFFFF");
    }

    [TestMethod, TestCategory("Unit")]
    public void Palette_MixesSoftPastelsWithDeepTones()
    {
        var luminances = TagColors.Palette.Select(TagContrast.Luminance).ToList();

        Assert.IsGreaterThanOrEqualTo(8, luminances.Count(l => l >= 0.45));
        Assert.IsGreaterThanOrEqualTo(3, luminances.Count(l => l <= 0.10));
    }

    [TestMethod, TestCategory("Unit")]
    public void PickUnused_ReturnsAPaletteColorNoTagUses_IgnoringCase()
    {
        var used = TagColors.Palette.Take(5).Select(c => c.ToLowerInvariant()).ToList();

        for (var seed = 0; seed < 50; seed++)
        {
            var picked = TagColors.PickUnused(used, new Random(seed));

            CollectionAssert.Contains(TagColors.Palette.ToList(), picked);
            Assert.IsFalse(used.Contains(picked, StringComparer.OrdinalIgnoreCase), $"{picked} is already used (seed {seed})");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void PickUnused_OverManySeeds_EveryUnusedPaletteColorCanComeOut()
    {
        var used = TagColors.Palette.Skip(3).ToList();
        var unused = TagColors.Palette.Take(3).ToList();

        var seen = Enumerable.Range(0, 300)
            .Select(seed => TagColors.PickUnused(used, new Random(seed)))
            .ToHashSet(StringComparer.Ordinal);

        CollectionAssert.AreEquivalent(unused, seen.ToList());
    }

    [TestMethod, TestCategory("Unit")]
    public void PickUnused_WhenThePaletteIsExhausted_GeneratesALightColorNoTagUses()
    {
        var used = new List<string>(TagColors.Palette);

        for (var seed = 0; seed < 50; seed++)
        {
            var picked = TagColors.PickUnused(used, new Random(seed));

            Assert.IsTrue(Hex.IsMatch(picked), $"'{picked}' is not an upper-case #RRGGBB");
            Assert.IsFalse(used.Contains(picked, StringComparer.OrdinalIgnoreCase), $"{picked} is already used");
            Assert.IsGreaterThanOrEqualTo(0.45, TagContrast.Luminance(picked), $"{picked} is not light");
            used.Add(picked);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void PickUnused_WithNoTagYet_ReturnsAPaletteColor()
    {
        CollectionAssert.Contains(TagColors.Palette.ToList(), TagColors.PickUnused([], new Random(7)));
    }
}

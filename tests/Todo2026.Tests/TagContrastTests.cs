using Todo2026.Core.Tags;

namespace Todo2026.Tests;

// UI-05: the WCAG relative luminance and contrast ratio, and the badge text color rule of ui-ux-specs 1.2.
[TestClass]
public sealed class TagContrastTests
{
    private const string TextPrimary = "#1F2A44";
    private const string SurfaceRaised = "#FFFFFF";

    [TestMethod, TestCategory("Unit")]
    public void Luminance_OfWhiteIsOne_AndOfBlackIsZero()
    {
        Assert.AreEqual(1.0, TagContrast.Luminance("#FFFFFF"), 1e-9);
        Assert.AreEqual(0.0, TagContrast.Luminance("#000000"), 1e-9);
        Assert.AreEqual(1.0, TagContrast.Luminance(255, 255, 255), 1e-9);
    }

    [TestMethod, TestCategory("Unit")]
    public void Luminance_UsesTheWcagWeights()
    {
        Assert.AreEqual(0.2126, TagContrast.Luminance("#FF0000"), 1e-9);
        Assert.AreEqual(0.7152, TagContrast.Luminance("#00FF00"), 1e-9);
        Assert.AreEqual(0.0722, TagContrast.Luminance("#0000FF"), 1e-9);
    }

    [TestMethod, TestCategory("Unit")]
    public void Luminance_AcceptsAnyHexCase_AndRejectsOtherFormats()
    {
        Assert.AreEqual(TagContrast.Luminance("#E57373"), TagContrast.Luminance("#e57373"), 1e-12);
        Assert.IsGreaterThan(0.0, TagContrast.Luminance("#e57373"));
        foreach (var bad in new[] { "red", "#FFF", "FFFFFF", "#GGGGGG", "", "#FFFFFFFF" })
        {
            Assert.ThrowsExactly<FormatException>(() => TagContrast.Luminance(bad), bad);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Ratio_IsSymmetric_And21ForWhiteAgainstBlack()
    {
        var white = TagContrast.Luminance("#FFFFFF");
        var black = TagContrast.Luminance("#000000");

        Assert.AreEqual(21.0, TagContrast.Ratio(white, black), 1e-9);
        Assert.AreEqual(TagContrast.Ratio(white, black), TagContrast.Ratio(black, white), 1e-12);
        Assert.AreEqual(1.0, TagContrast.Ratio(0.3, 0.3), 1e-12);
    }

    [TestMethod, TestCategory("Unit")]
    public void PickTextColor_ChoosesTheCandidateWithTheHigherRatio()
    {
        // Dark or saturated TAG colors take the white text; light and pastel ones take the dark text.
        foreach (var tag in new[] { "#FF0000", "#808080", "#1F2A44" })
        {
            Assert.AreEqual(SurfaceRaised, TagContrast.PickTextColor(tag, TextPrimary, SurfaceRaised), tag);
        }

        foreach (var tag in new[] { "#E57373", "#E9E6F8", "#FFF4D6" })
        {
            Assert.AreEqual(TextPrimary, TagContrast.PickTextColor(tag, TextPrimary, SurfaceRaised), tag);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void PickTextColor_ReproducesTheSpecRatios()
    {
        Assert.AreEqual(4.0, RatioAgainstWhite("#FF0000"), 0.01);
        Assert.AreEqual(3.95, RatioAgainstWhite("#808080"), 0.01);
        Assert.AreEqual(4.77, TagContrast.Ratio(TagContrast.Luminance("#E57373"), TagContrast.Luminance(TextPrimary)), 0.01);
    }

    [TestMethod, TestCategory("Unit")]
    public void PickTextColor_OnATie_ReturnsTheFirstCandidate()
    {
        Assert.AreEqual(TextPrimary, TagContrast.PickTextColor("#808080", TextPrimary, TextPrimary));
        Assert.AreEqual("#123456", TagContrast.PickTextColor("#808080", "#123456", "#123456"));
    }

    private static double RatioAgainstWhite(string hex) =>
        TagContrast.Ratio(TagContrast.Luminance(hex), TagContrast.Luminance("#FFFFFF"));
}

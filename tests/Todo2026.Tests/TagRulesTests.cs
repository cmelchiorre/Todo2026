using Todo2026.Core.Tags;

namespace Todo2026.Tests;

[TestClass]
public sealed class TagRulesTests
{
    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void BlankName_AsksForAName(string name) =>
        Assert.AreEqual("Enter a name.", TagRules.NameError(name));

    [TestMethod, TestCategory("Unit")]
    [DataRow("a b")]
    [DataRow("a\tb")]
    [DataRow(" work")]
    [DataRow("work ")]
    public void Whitespace_IsRejected(string name) =>
        Assert.AreEqual("Spaces are not allowed.", TagRules.NameError(name));

    [TestMethod, TestCategory("Unit")]
    public void ControlCharacter_IsRejected() =>
        Assert.AreEqual("Control characters are not allowed.", TagRules.NameError("a\u0001b"));

    [TestMethod, TestCategory("Unit")]
    public void NameLength_IsLimitedTo100Characters()
    {
        Assert.IsNull(TagRules.NameError(new string('a', 100)));
        Assert.AreEqual("A TAG name can have at most 100 characters.", TagRules.NameError(new string('a', 101)));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("work")]
    [DataRow("C#")]
    [DataRow("a#b")]
    [DataRow("é-ü")]
    public void OrdinaryNames_AreValid(string name) =>
        Assert.IsNull(TagRules.NameError(name));

    [TestMethod, TestCategory("Unit")]
    public void MessagesAreTheSingleSourceOfTheDialogTexts()
    {
        Assert.AreEqual("A TAG with this name already exists.", TagRules.NameTaken);
        Assert.AreEqual("Enter a color as #RRGGBB.", TagRules.ColorFormat);
        Assert.AreEqual(100, TagRules.MaxNameLength);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(" #e3ebfb ", "#E3EBFB")]
    [DataRow("#E3EBFB", "#E3EBFB")]
    [DataRow("#0a1B2c", "#0A1B2C")]
    public void NormalizeColor_AcceptsHashAndSixHexDigits(string text, string expected) =>
        Assert.AreEqual(expected, TagRules.NormalizeColor(text));

    [TestMethod, TestCategory("Unit")]
    [DataRow("E3EBFB")]
    [DataRow("#E3EBF")]
    [DataRow("#E3EBFB0")]
    [DataRow("#GGGGGG")]
    [DataRow("")]
    [DataRow("#")]
    public void NormalizeColor_RejectsEverythingElse(string text) =>
        Assert.IsNull(TagRules.NormalizeColor(text));
}

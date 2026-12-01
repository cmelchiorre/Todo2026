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

    // ---- New names (D-30, Phase 4 review IN-02) ----

    // An invisible format character (Unicode category Cf) makes a name that looks like another one, or reorders a badge: a NEW
    // name typed by the USER is refused.
    [TestMethod, TestCategory("Unit")]
    [DataRow("a\u200Bb")]
    [DataRow("x\u202E")]
    [DataRow("\uFEFFtag")]
    [DataRow("a\u200Eb")]
    [DataRow("a\u200Fb")]
    [DataRow("a\u2060b")]
    public void NewNameError_AFormatCharacter_IsRejected(string name) =>
        Assert.AreEqual("Invisible characters are not allowed.", TagRules.NewNameError(name));

    // A surrogate that is not half of a valid pair is no character at all. Built in code: an attribute cannot carry one.
    [TestMethod, TestCategory("Unit")]
    public void NewNameError_AnUnpairedSurrogate_IsRejected()
    {
        foreach (var name in new[] { "a" + (char)0xD800, (char)0xDC00 + "b", "a" + (char)0xDE00 + (char)0xD83D + "b", "a" + (char)0xD83D + "b" })
        {
            Assert.AreEqual(TagRules.NoInvisibleCharacters, TagRules.NewNameError(name), $"name of {name.Length} chars");
        }
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("a😀")]
    [DataRow("work")]
    [DataRow("C#")]
    [DataRow("é-ü")]
    public void NewNameError_OrdinaryNamesAndValidPairs_AreValid(string name) =>
        Assert.IsNull(TagRules.NewNameError(name));

    // The other rules come first and keep their messages.
    [TestMethod, TestCategory("Unit")]
    [DataRow("", "Enter a name.")]
    [DataRow("a b\u200B", "Spaces are not allowed.")]
    [DataRow("a\u0001\u200Bb", "Control characters are not allowed.")]
    public void NewNameError_AppliesTheStoredNameRulesFirst(string name, string expected) =>
        Assert.AreEqual(expected, TagRules.NewNameError(name));

    // RESEARCH Pitfall 11: a name already stored stays valid, so an ITEM carrying it saves and a TAG with it can be recolored.
    [TestMethod, TestCategory("Unit")]
    public void NameError_OfStoredData_StillAcceptsAFormatCharacter()
    {
        Assert.IsNull(TagRules.NameError("a\u200Bb"));
        Assert.IsNull(TagRules.NameError("a" + (char)0xD800));
    }

    [TestMethod, TestCategory("Unit")]
    public void MessagesAreTheSingleSourceOfTheDialogTexts()
    {
        Assert.AreEqual("Invisible characters are not allowed.", TagRules.NoInvisibleCharacters);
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

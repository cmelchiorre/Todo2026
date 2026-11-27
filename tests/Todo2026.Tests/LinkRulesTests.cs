using Todo2026.Core.Links;

namespace Todo2026.Tests;

// The caption and target rules and the link dialog texts (D-02, D-14; Add LINK (Manual), Edit LINK, Edit ITEM Contents 3):
// LinkRules is the single source of the texts; the target rule is TargetClassifier's.
[TestClass]
public sealed class LinkRulesTests
{
    [TestMethod, TestCategory("Unit")]
    public void TheTexts_AreTheOnesOfTheSpecAndOfD02()
    {
        Assert.AreEqual("Enter a caption and a target.", LinkRules.BothRequired);
        Assert.AreEqual("Enter a caption.", LinkRules.CaptionRequired);
        Assert.AreEqual("Enter a target.", LinkRules.TargetRequired);
        Assert.AreEqual("Enter a file path or an http, https or mailto address.", LinkRules.TargetHint);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", "x", false, LinkRules.BothRequired, DisplayName = "empty caption")]
    [DataRow("c", " ", false, LinkRules.BothRequired, DisplayName = "white-space target")]
    [DataRow(" ", "", false, LinkRules.BothRequired, DisplayName = "both blank")]
    [DataRow("c", "javascript:x", false, LinkRules.TargetHint, DisplayName = "refused scheme")]
    [DataRow("c", "www.example.com", false, LinkRules.TargetHint, DisplayName = "web address without a scheme")]
    [DataRow("c", @"C:Windows\x", false, LinkRules.TargetHint, DisplayName = "drive-relative path")]
    [DataRow("c", "https://e.com", false, "", DisplayName = "https address")]
    [DataRow("c", "mailto:a@b.c", false, "", DisplayName = "mailto address")]
    [DataRow("c", @"C:\My Docs\a b.docx", false, "", DisplayName = "complete local path")]
    [DataRow("c", @"Files\2026\11\a.eml", false, "", DisplayName = "managed relative path (D-23)")]
    [DataRow("", "Email (saved as an .eml copy)", true, LinkRules.CaptionRequired, DisplayName = "read-only target, empty caption")]
    [DataRow("  ", "anything", true, LinkRules.CaptionRequired, DisplayName = "read-only target, blank caption")]
    [DataRow("c", "anything", true, "", DisplayName = "read-only target, any target text")]
    public void DialogMessage_FollowsTheBehaviourRows(string caption, string target, bool targetReadOnly, string expected) =>
        Assert.AreEqual(expected, LinkRules.DialogMessage(caption, target, targetReadOnly));

    // Code review WR-06 (architect's decision): one limit for every target the dialog confirms, the one the Contents allowlist
    // applies to an embedded link (ContentsXaml), so a Save can never refuse a link the dialog let through. The length text comes
    // before the D-02 hint; a read-only target (an email copy) is not validated.
    [TestMethod, TestCategory("Unit")]
    public void DialogMessage_RefusesATargetLongerThanTheLimit()
    {
        Assert.AreEqual(2048, LinkRules.MaxTargetLength);
        Assert.AreEqual("The target is too long (at most 2048 characters).", LinkRules.TargetTooLong);

        Assert.AreEqual(LinkRules.TargetTooLong, LinkRules.DialogMessage("c", @"C:\" + new string('a', 2046), false));
        Assert.AreEqual(LinkRules.TargetTooLong, LinkRules.DialogMessage("c", "javascript:" + new string('a', 2048), false));
        Assert.AreEqual("", LinkRules.DialogMessage("c", @"C:\" + new string('a', 2045), false), "2048 characters");
        Assert.AreEqual("", LinkRules.DialogMessage("c", new string('a', 3000), true), "a read-only target is not validated");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(null, LinkRules.CaptionRequired)]
    [DataRow("", LinkRules.CaptionRequired)]
    [DataRow(" \t ", LinkRules.CaptionRequired)]
    [DataRow("rent portal", null)]
    [DataRow("  rent  portal ", null)]
    public void CaptionError_RefusesBlankTextOnly(string? caption, string? expected) =>
        Assert.AreEqual(expected, LinkRules.CaptionError(caption));

    [TestMethod, TestCategory("Unit")]
    [DataRow(null, LinkRules.TargetRequired)]
    [DataRow("", LinkRules.TargetRequired)]
    [DataRow("   ", LinkRules.TargetRequired)]
    [DataRow("javascript:x", null, DisplayName = "stored text stays verbatim; the open-time check is authoritative")]
    [DataRow(@"C:\x\a.txt", null)]
    public void TargetError_RefusesBlankTextOnly(string? target, string? expected) =>
        Assert.AreEqual(expected, LinkRules.TargetError(target));
}

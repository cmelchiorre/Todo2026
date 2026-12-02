using Todo2026.Core.Search;

namespace Todo2026.Tests;

// The scorer contract of architectural-decisions 1.4a, pinned token by token (INTEG-04).
[TestClass]
public sealed class FuzzyScorerTests
{
    private static readonly string[] CafeDejaVu = ["cafe", "deja", "vu"];
    private static readonly string[] PayGroceries = ["pay", "groceries"];
    private static readonly string[] BrokenText = ["broken", "text"];
    private static readonly string[] AstralDigits = ["\U0001D7CE\U0001D7CF"];
    private static readonly string[] AAndB = ["a", "b"];

    [TestMethod, TestCategory("Unit")]
    public void WeightsKeepTheSpecOrdering()
    {
        double[] constants = [FuzzyScorer.TitleWeight, FuzzyScorer.DescriptionWeight, FuzzyScorer.ContentsWeight, FuzzyScorer.TokenThreshold];
        var (title, description, contents, threshold) = (constants[0], constants[1], constants[2], constants[3]);

        Assert.IsGreaterThan(description, title, "Title outranks Description");
        Assert.IsGreaterThanOrEqualTo(contents, description, "Description does not rank below Contents");
        Assert.IsGreaterThan(0, threshold);
        Assert.IsLessThanOrEqualTo(1, threshold);
    }

    [TestMethod, TestCategory("Unit")]
    public void TokenizeLowercasesStripsDiacriticsAndSplitsOnNonLetters()
    {
        CollectionAssert.AreEqual(CafeDejaVu, FuzzyScorer.Tokenize("Café, déjà-vu!").ToArray());
        Assert.IsEmpty(FuzzyScorer.Tokenize(""));
        Assert.IsEmpty(FuzzyScorer.Tokenize("  ?! -- "));
    }

    // D-30, Phase 4 review IN-05: a letter outside the Basic Multilingual Plane is two UTF-16 units but one letter. The Title
    // "𝐀𝐁𝐂 report" (U+1D400 to U+1D402, mathematical bold capitals) holds the word "𝐀𝐁𝐂", not two stray surrogates.
    [TestMethod, TestCategory("Unit")]
    public void Tokenize_ReadsLettersAndDigitsOutsideTheBasicMultilingualPlane_ByCodePoint()
    {
        var tokens = FuzzyScorer.Tokenize("\U0001D400\U0001D401\U0001D402 report");

        Assert.HasCount(2, tokens);
        Assert.AreEqual("\U0001D400\U0001D401\U0001D402", tokens[0]);
        Assert.AreEqual(6, tokens[0].Length, "three code points, six UTF-16 units");
        Assert.AreEqual("report", tokens[1]);
        Assert.AreEqual(1.0, FuzzyScorer.Field(FuzzyScorer.Tokenize("\U0001D400\U0001D401\U0001D402"), tokens), 1e-9);
        CollectionAssert.AreEqual(AstralDigits, FuzzyScorer.Tokenize("\U0001D7CE\U0001D7CF!").ToArray(), "astral digits count too");
        CollectionAssert.AreEqual(AAndB, FuzzyScorer.Tokenize("a\U0001F600b").ToArray(), "an emoji is a separator");
    }

    [TestMethod, TestCategory("Unit")]
    public void TokenizeSurvivesInvalidUnicode()
    {
        var tokens = FuzzyScorer.Tokenize("broken \ud800 text");

        CollectionAssert.AreEqual(BrokenText, tokens.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void PlainQueryMatchesAccentedWord()
    {
        var query = FuzzyScorer.Tokenize("CAFE");
        var field = FuzzyScorer.Tokenize("Un café con leche");

        Assert.AreEqual(1.0, FuzzyScorer.Field(query, field), 1e-9);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(1, 0)]
    [DataRow(3, 0)]
    [DataRow(4, 1)]
    [DataRow(7, 1)]
    [DataRow(8, 2)]
    [DataRow(30, 2)]
    public void AllowedEditsScaleWithTokenLength(int length, int expected)
    {
        Assert.AreEqual(expected, FuzzyScorer.AllowedEdits(length));
    }

    [TestMethod, TestCategory("Unit")]
    public void ShortTokensMustMatchExactly()
    {
        Assert.AreEqual(0, FuzzyScorer.Token("cut", "cat"), "a 3-letter token tolerates no typo");
        Assert.AreEqual(1.0, FuzzyScorer.Token("cat", "category"), "a prefix still matches");
        Assert.AreEqual(1.0, FuzzyScorer.Token("ego", "mega go ego"), "a substring still matches");
    }

    [TestMethod, TestCategory("Unit")]
    public void TyposWithinTheAllowanceScoreAboveZero()
    {
        Assert.IsGreaterThan(0, FuzzyScorer.Token("reant", "rent"), "one deletion");
        Assert.IsGreaterThan(0, FuzzyScorer.Token("documnet", "document"), "one transposition");
        Assert.AreEqual(0, FuzzyScorer.Token("abcdefgh", "zzzzzzzz"), "everything differs");
    }

    [TestMethod, TestCategory("Unit")]
    public void FieldScoreAveragesTheTokenScoresWhateverTheOrder()
    {
        var forward = FuzzyScorer.Field(["pay", "rnet"], ["pay", "rent"]);
        var reversed = FuzzyScorer.Field(["rnet", "pay"], ["rent", "pay"]);

        Assert.AreEqual(0.875, forward, 1e-9, "(1.0 + 0.75) / 2");
        Assert.AreEqual(forward, reversed, 1e-9);
    }

    [TestMethod, TestCategory("Unit")]
    public void OneQueryTokenBelowTheThresholdMakesTheFieldNoMatch()
    {
        Assert.AreEqual(0, FuzzyScorer.Field(["pay", "zebra"], ["pay", "rent"]));
    }

    [TestMethod, TestCategory("Unit")]
    public void WordsSplitBetweenTitleAndDescriptionDoNotMatch()
    {
        var item = new SearchableItem(Guid.NewGuid(), "Pay rent", "groceries", "", []);

        Assert.AreEqual(0, FuzzyScorer.Item(PayGroceries, item), "the per-field contract of 1.4a is kept literally (SC-10)");
    }

    [TestMethod, TestCategory("Unit")]
    public void TitleOutscoresDescriptionOutscoresContentsForTheSameWord()
    {
        var query = FuzzyScorer.Tokenize("invoice");
        var inTitle = new SearchableItem(Guid.NewGuid(), "invoice", "", "", []);
        var inDescription = new SearchableItem(Guid.NewGuid(), "", "invoice", "", []);
        var inContents = new SearchableItem(Guid.NewGuid(), "", "", "invoice", []);

        var scores = new[] { inTitle, inDescription, inContents }.Select(item => FuzzyScorer.Item(query, item)).ToArray();

        Assert.IsGreaterThan(scores[1], scores[0]);
        Assert.IsGreaterThan(scores[2], scores[1]);
    }

    [TestMethod, TestCategory("Unit")]
    public void HugeDifferentTokensStayCheap()
    {
        var left = new string('a', 20_000);
        var right = new string('b', 20_000);

        Assert.AreEqual(0, FuzzyScorer.Token(left, right), "the early exit ends the distance after a few rows (T-4-07)");
    }
}

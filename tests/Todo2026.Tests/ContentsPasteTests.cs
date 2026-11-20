using System.Windows;
using System.Windows.Controls;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Paste and drop into the Contents editor insert plain text only (ITEM-06, D-OPEN-4, T-4-03). The tests build DataObject
// instances themselves and raise the pasting event on the editor: they never read or write the system clipboard.
[TestClass]
public sealed class ContentsPasteTests
{
    private const string Rtf = @"{\rtf1\ansi {\b bold} text}";
    private const string Html = "Version:0.9\r\nStartHTML:0\r\n<b>bold</b> text";

    private static readonly string[] OnlyUnicodeText = [DataFormats.UnicodeText];
    private static readonly string[] DroppedFiles = [@"C:My Docs b.docx"];
    private static readonly byte[] PixelBytes = [1, 2, 3];

    private static DataObject FromWord()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Rtf, Rtf);
        data.SetData(DataFormats.Html, Html);
        data.SetData(DataFormats.UnicodeText, "bold text");
        return data;
    }

    private static string[] FormatsOf(IDataObject data) => [.. data.GetFormats(autoConvert: false)];

    [TestMethod, TestCategory("Wpf")]
    public void RtfAndUnicodeText_BecomeUnicodeTextOnly_AppliedAsUnicodeText()
    {
        var args = new DataObjectPastingEventArgs(FromWord(), isDragDrop: false, DataFormats.Rtf);

        ContentsEditorView.FilterToPlainText(args);

        Assert.IsFalse(args.CommandCancelled);
        CollectionAssert.AreEqual(OnlyUnicodeText, FormatsOf(args.DataObject));
        Assert.AreEqual("bold text", args.DataObject.GetData(DataFormats.UnicodeText));
        Assert.AreEqual(DataFormats.UnicodeText, args.FormatToApply);
    }

    [TestMethod, TestCategory("Wpf")]
    public void TextOnly_KeepsTheText()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Text, "just text");
        var args = new DataObjectPastingEventArgs(data, isDragDrop: false, DataFormats.Text);

        ContentsEditorView.FilterToPlainText(args);

        Assert.IsFalse(args.CommandCancelled);
        Assert.AreEqual("just text", args.DataObject.GetData(DataFormats.UnicodeText));
        Assert.AreEqual(DataFormats.UnicodeText, args.FormatToApply);
    }

    [TestMethod, TestCategory("Wpf")]
    public void AFileDropOrAnImage_CancelsThePaste_AndTheSameHoldsForADragDrop()
    {
        var files = new DataObject();
        files.SetData(DataFormats.FileDrop, DroppedFiles);
        var image = new DataObject();
        image.SetData(DataFormats.Bitmap, PixelBytes);
        var htmlOnly = new DataObject();
        htmlOnly.SetData(DataFormats.Html, Html);

        foreach (var (data, isDragDrop) in new[] { (files, false), (files, true), (image, false), (image, true), (htmlOnly, false) })
        {
            // The format to apply must be one the data object holds; the editor would pick the richest one it knows.
            var args = new DataObjectPastingEventArgs(data, isDragDrop, data.GetFormats(autoConvert: false)[0]);

            ContentsEditorView.FilterToPlainText(args);

            Assert.IsTrue(args.CommandCancelled, $"no text format: cancelled (drag-drop: {isDragDrop})");
        }
    }

    [TestMethod, TestCategory("Wpf")]
    public void ADragDropWithText_IsFilteredLikeAPaste()
    {
        var args = new DataObjectPastingEventArgs(FromWord(), isDragDrop: true, DataFormats.Rtf);

        ContentsEditorView.FilterToPlainText(args);

        Assert.IsFalse(args.CommandCancelled);
        CollectionAssert.AreEqual(OnlyUnicodeText, FormatsOf(args.DataObject));
    }

    // The handler is registered on the editor: raising the event the editor receives from a real paste reaches the filter.
    [TestMethod, TestCategory("Wpf")]
    public void ThePastingEventOfTheRealEditor_IsFiltered()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 20));
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            var page = fixture.NewItemPage(item.Id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
                editor.UpdateLayout();

                var args = new DataObjectPastingEventArgs(FromWord(), isDragDrop: false, DataFormats.Rtf)
                {
                    RoutedEvent = DataObject.PastingEvent,
                    Source = editor,
                };
                editor.RaiseEvent(args);

                CollectionAssert.AreEqual(OnlyUnicodeText, FormatsOf(args.DataObject));
                Assert.AreEqual(DataFormats.UnicodeText, args.FormatToApply);

                var files = new DataObject();
                files.SetData(DataFormats.FileDrop, DroppedFiles);
                var dropped = new DataObjectPastingEventArgs(files, isDragDrop: true, DataFormats.FileDrop)
                {
                    RoutedEvent = DataObject.PastingEvent,
                    Source = editor,
                };
                editor.RaiseEvent(dropped);
                Assert.IsTrue(dropped.CommandCancelled, "a dragged file inserts nothing");
            }
            finally
            {
                window.Close();
                page.Dispose();
            }
        });
    }

    // The filtered text goes into the editor with none of the source's formatting.
    [TestMethod, TestCategory("Wpf")]
    public void TheFilteredText_IsInsertedWithoutAnyFormattingOfTheSource()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 20));
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            var page = fixture.NewItemPage(item.Id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
                editor.UpdateLayout();
                editor.Focus();
                WpfTestHost.DoEvents();

                var args = new DataObjectPastingEventArgs(FromWord(), isDragDrop: false, DataFormats.Rtf);
                ContentsEditorView.FilterToPlainText(args);
                editor.Selection.Text = (string)args.DataObject.GetData(args.FormatToApply);
                page.SyncContents();

                var stored = page.Draft.Contents;
                StringAssert.Contains(stored, "bold text");
                Assert.IsFalse(stored.Contains("Bold", StringComparison.Ordinal), "no bold from the source");
                Assert.IsFalse(stored.Contains("Foreground", StringComparison.Ordinal), "no color from the source");
                Assert.IsFalse(stored.Contains("FontFamily", StringComparison.Ordinal), "no font from the source");
            }
            finally
            {
                window.Close();
                page.Dispose();
            }
        });
    }
}

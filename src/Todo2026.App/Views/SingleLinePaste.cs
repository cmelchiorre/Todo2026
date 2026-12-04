using System.Windows;
using System.Windows.Controls;
using Todo2026.Core.Backlog;

namespace Todo2026.App.Views;

// "Line breaks in pasted text become single spaces" (Edit ITEM Title, Edit ITEM Description, Create New ITEM step 3; D-09,
// code review 03 CR-01). A TextBox with AcceptsReturn="False" keeps only the first line of pasted or dropped text, so the
// text is flattened before the box sees it.
public static class SingleLinePaste
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(SingleLinePaste), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(TextBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        return (bool)box.GetValue(IsEnabledProperty);
    }

    public static void SetIsEnabled(TextBox box, bool value)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.SetValue(IsEnabledProperty, value);
    }

    private static void OnIsEnabledChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not TextBox box)
        {
            return;
        }

        DataObject.RemovePastingHandler(box, OnPasting);
        if ((bool)e.NewValue)
        {
            DataObject.AddPastingHandler(box, OnPasting);
        }
    }

    private static void OnPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.SourceDataObject.GetData(DataFormats.UnicodeText, true) is not string text)
        {
            return;
        }

        var line = ItemDraft.SingleLine(text);
        if (line == text)
        {
            return;
        }

        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, line);
        e.DataObject = data;
    }
}

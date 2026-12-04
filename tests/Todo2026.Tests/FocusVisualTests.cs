using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The DASHBOARD menu highlight and focus ring (ui-ux-specs §2.2, UAT gap 3) and the text-input focus ring (review IN-03).
[TestClass]
public sealed class FocusVisualTests
{
    private static readonly XNamespace P = XamlScan.PresentationNamespace;

    [TestMethod, TestCategory("Wpf")]
    public void ActiveMenuEntry_HighlightFillsTheWholeEntry_WithInsetContent()
    {
        WpfTestHost.Run(() =>
        {
            var radio = NewMenuEntry(isChecked: true);
            var window = WpfTestHost.Show(WrapInNavColumn(radio));
            try
            {
                var pill = (Border)radio.Template.FindName("Pill", radio);
                Assert.AreEqual(radio.ActualWidth, pill.ActualWidth, 0.5, "the highlight is as wide as the entry");
                Assert.AreEqual(radio.ActualHeight, pill.ActualHeight, 0.5, "the highlight is as tall as the entry");

                var presenter = FindContentPresenter(radio);
                var offset = presenter.TransformToAncestor(radio).Transform(new Point(0, 0));
                Assert.AreEqual(12, offset.X, 0.5, "icon and label start 12 DIPs from the left edge of the entry");
                Assert.IsTrue(offset.Y >= 4 - 0.5, $"icon and label keep at least 4 DIPs from the top edge (was {offset.Y})");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Unit")]
    public void MenuEntry_FocusIsAKeyboardOnlyRingOnTheEntryBounds()
    {
        var document = XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), "Styles", "Navigation.xaml"));

        var navItem = StyleByKey(document, "Style.NavItem");
        var focusVisualSetter = navItem.Elements(P + "Setter").Single(setter => (string?)setter.Attribute("Property") == "FocusVisualStyle");
        Assert.AreEqual("{StaticResource Style.FocusVisual.NavItem}", (string?)focusVisualSetter.Attribute("Value"));

        var focusVisual = StyleByKey(document, "Style.FocusVisual.NavItem");
        var template = focusVisual.Descendants(P + "ControlTemplate").Single();
        var ring = template.Elements().Single();
        Assert.AreEqual(P + "Border", ring.Name);
        Assert.AreEqual("{StaticResource Radius.Card}", (string?)ring.Attribute("CornerRadius"));
        Assert.AreEqual("{StaticResource Border.Focus}", (string?)ring.Attribute("BorderThickness"));
        Assert.AreEqual("{StaticResource Brush.Accent}", (string?)ring.Attribute("BorderBrush"));
        Assert.IsNull(ring.Attribute("Margin"), "the ring lies on the entry bounds, with no margin");

        Assert.IsFalse(
            document.Descendants().Any(element => (string?)element.Attribute("Property") == "IsKeyboardFocused"),
            "no trigger watches keyboard focus: the focus-visual style is the only focus indicator");
        Assert.IsFalse(
            document.Descendants(P + "Setter").Any(setter => (string?)setter.Attribute("Property") == "BorderThickness"),
            "no trigger changes a border thickness, so focus moves nothing");
    }

    [TestMethod, TestCategory("Wpf")]
    public void MenuEntry_FocusDoesNotMoveTheContent()
    {
        WpfTestHost.Run(() =>
        {
            var radio = NewMenuEntry(isChecked: false);
            var window = WpfTestHost.Show(WrapInNavColumn(radio));
            try
            {
                var presenter = FindContentPresenter(radio);
                var before = presenter.TransformToAncestor(radio).Transform(new Point(0, 0));
                var sizeBefore = radio.RenderSize;

                radio.Focus();
                WpfTestHost.DoEvents();

                // Real keyboard focus needs an interactive desktop; assert the position only when the entry got it.
                if (radio.IsKeyboardFocused)
                {
                    var after = presenter.TransformToAncestor(radio).Transform(new Point(0, 0));
                    Assert.AreEqual(before.X, after.X, 0.01, "content x");
                    Assert.AreEqual(before.Y, after.Y, 0.01, "content y");
                    Assert.AreEqual(sizeBefore, radio.RenderSize, "entry size");
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Unit")]
    public void TextInputs_KeepAConstantBorder_AndOnlyRecolorItOnFocus()
    {
        AssertConstantBorder("Styles/Inputs.xaml", "Style.Input.Text");
        AssertConstantBorder("Styles/Page.xaml", "Style.Input.ReadOnly");
    }

    [TestMethod, TestCategory("Wpf")]
    public void TextInput_FocusDoesNotMoveItsText()
    {
        WpfTestHost.Run(() =>
        {
            var box = new TextBox
            {
                Style = (Style)Application.Current.FindResource("Style.Input.Text"),
                Text = "Pay rent",
                Width = 400,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            var window = WpfTestHost.Show(box);
            try
            {
                var host = (FrameworkElement)box.Template.FindName("PART_ContentHost", box);
                var before = host.TransformToAncestor(box).Transform(new Point(0, 0));
                var heightBefore = box.ActualHeight;

                box.Focus();
                WpfTestHost.DoEvents();

                // Real keyboard focus needs an interactive desktop; assert the position only when the box got it.
                if (box.IsKeyboardFocused)
                {
                    var after = host.TransformToAncestor(box).Transform(new Point(0, 0));
                    Assert.AreEqual(before.X, after.X, 0.01, "text x");
                    Assert.AreEqual(before.Y, after.Y, 0.01, "text y");
                    Assert.AreEqual(heightBefore, box.ActualHeight, 0.01, "box height");
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void AssertConstantBorder(string relativePath, string styleKey)
    {
        var document = XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var style = StyleByKey(document, styleKey);

        var root = style.Descendants(P + "Border").Single(border => (string?)border.Attribute(XName.Get("Name", XamlScan.XamlNamespace)) == "Root");
        Assert.AreEqual("{StaticResource Border.Focus}", (string?)root.Attribute("BorderThickness"), $"{styleKey}: constant border thickness");
        Assert.AreEqual("{x:Static Brushes.Transparent}", (string?)root.Attribute("BorderBrush"), $"{styleKey}: transparent while unfocused");

        var trigger = style.Descendants(P + "Trigger").Single(t => (string?)t.Attribute("Property") == "IsKeyboardFocused");
        var setter = trigger.Elements(P + "Setter").Single();
        Assert.AreEqual("BorderBrush", (string?)setter.Attribute("Property"), $"{styleKey}: focus only recolours the border");
        Assert.AreEqual("{StaticResource Brush.Accent}", (string?)setter.Attribute("Value"), styleKey);
    }

    private static RadioButton NewMenuEntry(bool isChecked)
    {
        var icon = new Border { Width = 24, Height = 24, Background = Brushes.Gray };
        var label = new TextBlock { Text = "Backlog", VerticalAlignment = VerticalAlignment.Center };
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(icon);
        content.Children.Add(label);

        return new RadioButton
        {
            Style = (Style)Application.Current.FindResource("Style.NavItem"),
            IsChecked = isChecked,
            Content = content,
        };
    }

    private static StackPanel WrapInNavColumn(RadioButton radio)
    {
        var column = new StackPanel
        {
            Width = (double)Application.Current.FindResource("Size.NavWidth"),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        column.Children.Add(radio);
        return column;
    }

    private static ContentPresenter FindContentPresenter(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ContentPresenter presenter)
            {
                return presenter;
            }

            try
            {
                return FindContentPresenter(child);
            }
            catch (InvalidOperationException)
            {
                // not in this branch
            }
        }

        throw new InvalidOperationException("No ContentPresenter in the visual tree.");
    }

    private static XElement StyleByKey(XDocument document, string key) =>
        document.Descendants(P + "Style")
            .Single(style => (string?)style.Attribute(XName.Get("Key", XamlScan.XamlNamespace)) == key);
}

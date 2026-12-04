namespace Todo2026.App.ViewModels;

// A page that lists ITEMs as cards (BACKLOG, ARCHIVE).
public interface ICardPage
{
    // The ITEM whose card the view selects when it appears; the view clears it. Set on the page shown after the ITEM PAGE closes.
    Guid? PendingSelection { get; set; }

    // The position of the ITEM's card in the displayed order, or -1 when it is not listed.
    int IndexOfItem(Guid itemId);
}

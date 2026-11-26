using System.Windows;

namespace Todo2026.App.Services.Drops;

// Reads a drop on the Links control (ITEM-12, INTEG-02). Skeleton.
public static class DropReader
{
    public static DropResult Read(IDataObject data) => new DropResult.Rejected(DropRejection.Unsupported);

    public static DropCheck Inspect(IDataObject data) => DropCheck.Nothing;
}

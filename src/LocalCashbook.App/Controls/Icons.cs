using Avalonia.Media;

namespace LocalCashbook.App.Controls;

/// <summary>Icons from Lucide (lucide.dev, ISC license), drawn on a grid of 24 by 24.</summary>
public static class Icons
{
    public static Geometry Ledger { get; } = Geometry.Parse("M12 5v16 M20.001 19A2 2 0 0 0 22 17V5a2 2 0 0 0-1.999-2L16 3.002A5 5 0 0 0 12 5a5 5 0 0 0-4-2H4a2 2 0 0 0-2 2v12a2 2 0 0 0 1.999 2H8a5 5 0 0 1 4 2 5 5 0 0 1 4-2z");

    public static Geometry Dashboard { get; } = Geometry.Parse("M3 3v16a2 2 0 0 0 2 2h16 M18 17V9 M13 17V5 M8 17v-3");

    public static Geometry Reports { get; } = Geometry.Parse("M6 22a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.704.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2z M14 2v5a1 1 0 0 0 1 1h5 M10 9H8 M16 13H8 M16 17H8");

    public static Geometry Catalog { get; } = Geometry.Parse("M19 7V4a1 1 0 0 0-1-1H5a2 2 0 0 0 0 4h15a1 1 0 0 1 1 1v4h-3a2 2 0 0 0 0 4h3a1 1 0 0 0 1-1v-2a1 1 0 0 0-1-1 M3 5v14a2 2 0 0 0 2 2h15a1 1 0 0 0 1-1v-4");

    public static Geometry Settings { get; } = Geometry.Parse("M9.671 4.136a2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1-2.33 4.033 2.34 2.34 0 0 0-3.319 1.915 2.34 2.34 0 0 1-4.659 0 2.34 2.34 0 0 0-3.32-1.915 2.34 2.34 0 0 1-2.33-4.033 2.34 2.34 0 0 0 0-3.831A2.34 2.34 0 0 1 6.35 6.051a2.34 2.34 0 0 0 3.319-1.915 M15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0");

    public static Geometry Lock { get; } = Geometry.Parse("M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M7 11V7a5 5 0 0 1 10 0v4");

    public static Geometry Remove { get; } = Geometry.Parse("M18 6 6 18 M6 6l12 12");

    public static Geometry Previous { get; } = Geometry.Parse("m15 18-6-6 6-6");

    public static Geometry Leave { get; } = Geometry.Parse("m16 17 5-5-5-5 M21 12H9 M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4");

    public static Geometry Next { get; } = Geometry.Parse("m9 18 6-6-6-6");

    public static Geometry Open { get; } = Geometry.Parse("m6 9 6 6 6-6");

    public static Geometry Calendar { get; } = Geometry.Parse("M8 2v4 M16 2v4 M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z M3 10h18");

    public static Geometry Warning { get; } = Geometry.Parse("m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3 M12 9v4 M12 17h.01");

    public static Geometry Search { get; } = Geometry.Parse("m21 21-4.34-4.34 M19 11a8 8 0 1 1-16 0 8 8 0 1 1 16 0");
}

using Avalonia.Media;

namespace Kinora;

/// <summary>Line icons on a 24×24 grid, drawn with <c>Path.icon</c> (stroke, no fill).</summary>
public static class Icons
{
    public static Geometry Tv { get; } = Geometry.Parse("M3.5,6.5 H20.5 V17.5 H3.5 Z M8.5,21 H15.5 M9,3 L12,6.5 L15,3");
    public static Geometry Dice { get; } = Geometry.Parse("M5.5,3.5 H18.5 A2,2 0 0 1 20.5,5.5 V18.5 A2,2 0 0 1 18.5,20.5 H5.5 A2,2 0 0 1 3.5,18.5 V5.5 A2,2 0 0 1 5.5,3.5 Z M8.5,8.5 V8.6 M15.5,8.5 V8.6 M12,12 V12.1 M8.5,15.5 V15.6 M15.5,15.5 V15.6");
    public static Geometry More { get; } = Geometry.Parse("M6,12 V12.1 M12,12 V12.1 M18,12 V12.1");
    public static Geometry Film { get; } = Geometry.Parse("M4,5 H20 V19 H4 Z M8,5 V19 M16,5 V19 M4,9.5 H8 M4,14.5 H8 M16,9.5 H20 M16,14.5 H20");
    public static Geometry Eye { get; } = Geometry.Parse("M2.5,12 C4.5,8 8,6 12,6 C16,6 19.5,8 21.5,12 C19.5,16 16,18 12,18 C8,18 4.5,16 2.5,12 Z M12,9.5 A2.5,2.5 0 1 0 12.01,9.5 Z");
    public static Geometry Clock { get; } = Geometry.Parse("M12,3 A9,9 0 1 0 12.01,3 Z M12,7.5 V12 L15,14");
    public static Geometry Question { get; } = Geometry.Parse("M12,3 A9,9 0 1 0 12.01,3 Z M9.6,9.4 A2.5,2.5 0 1 1 13.2,11.7 C12.5,12.1 12,12.6 12,13.4 V14 M12,17 V17.2");
    public static Geometry Folder { get; } = Geometry.Parse("M3,7 A1.5,1.5 0 0 1 4.5,5.5 H9 L11,7.5 H19.5 A1.5,1.5 0 0 1 21,9 V17.5 A1.5,1.5 0 0 1 19.5,19 H4.5 A1.5,1.5 0 0 1 3,17.5 Z");
    public static Geometry Copies { get; } = Geometry.Parse("M9,9 H20 V20 H9 Z M5,15 H4 V4 H15 V5");
    public static Geometry Filter { get; } = Geometry.Parse("M4,5 H20 L14,12.5 V19 L10,17 V12.5 Z");
    public static Geometry Tag { get; } = Geometry.Parse("M3.5,11.5 V4.5 A1,1 0 0 1 4.5,3.5 H11.5 L20.5,12.5 L12.5,20.5 Z M8,7 A1,1 0 1 0 8.01,7 Z");
    public static Geometry Sliders { get; } = Geometry.Parse("M4,6 H20 M4,12 H20 M4,18 H20 M9,4 V8 M15,10 V14 M7,16 V20");
    public static Geometry Refresh { get; } = Geometry.Parse("M20,12 A8,8 0 1 1 17.7,6.3 M20,3.5 V8.5 H15");
    public static Geometry Library { get; } = Geometry.Parse("M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z");
    public static Geometry Back { get; } = Geometry.Parse("M14.5,5 L7.5,12 L14.5,19");
    public static Geometry Check { get; } = Geometry.Parse("M5,12.5 L10,17 L19,7");
    public static Geometry Search { get; } = Geometry.Parse("M10.5,4 A6.5,6.5 0 1 0 10.51,4 Z M15.5,15.5 L20,20");
    public static Geometry Sort { get; } = Geometry.Parse("M8,4 V20 M4.5,16.5 L8,20 L11.5,16.5 M16,20 V4 M12.5,7.5 L16,4 L19.5,7.5");
    public static Geometry Offline { get; } = Geometry.Parse("M3,3 L21,21 M8.5,8.6 A5,5 0 0 0 7,12.5 M5,10 A9,9 0 0 0 4,13 M12,18.5 V18.6 M15.7,10.5 A5,5 0 0 1 17,12.5 M10,5.2 A9,9 0 0 1 20,10");

    // ---- the player ----
    public static Geometry Play { get; } = Geometry.Parse("M8,5.5 L18.5,12 L8,18.5 Z");
    public static Geometry Pause { get; } = Geometry.Parse("M8.5,5.5 V18.5 M15.5,5.5 V18.5");
    public static Geometry Rewind { get; } = Geometry.Parse("M4.5,12 A7.5,7.5 0 1 0 6.7,6.7 M4.5,3.5 V7.5 H8.5");
    public static Geometry Forward { get; } = Geometry.Parse("M19.5,12 A7.5,7.5 0 1 1 17.3,6.7 M19.5,3.5 V7.5 H15.5");
    public static Geometry Next { get; } = Geometry.Parse("M6,5.5 L15.5,12 L6,18.5 Z M18.5,5.5 V18.5");
    public static Geometry Previous { get; } = Geometry.Parse("M18,5.5 L8.5,12 L18,18.5 Z M5.5,5.5 V18.5");
    public static Geometry Volume { get; } = Geometry.Parse("M4,9.5 H7.5 L12,5.5 V18.5 L7.5,14.5 H4 Z M15.5,9 A4,4 0 0 1 15.5,15 M18,6.5 A7.5,7.5 0 0 1 18,17.5");
    public static Geometry Muted { get; } = Geometry.Parse("M4,9.5 H7.5 L12,5.5 V18.5 L7.5,14.5 H4 Z M16,9.5 L21,14.5 M21,9.5 L16,14.5");
    public static Geometry Subtitles { get; } = Geometry.Parse("M3.5,5.5 H20.5 V18.5 H3.5 Z M7,12.5 H11 M13.5,12.5 H17 M7,15.5 H14 M16.5,15.5 H17");
    public static Geometry Audio { get; } = Geometry.Parse("M4,16 V12 A8,8 0 0 1 20,12 V16 M4,14 H7.5 V19.5 H4 Z M16.5,14 H20 V19.5 H16.5 Z");
    public static Geometry FullScreen { get; } = Geometry.Parse("M4,9 V4 H9 M15,4 H20 V9 M20,15 V20 H15 M9,20 H4 V15");
    public static Geometry Chapters { get; } = Geometry.Parse("M4,6 H5 M8,6 H20 M4,12 H5 M8,12 H20 M4,18 H5 M8,18 H20");
    public static Geometry Speed { get; } = Geometry.Parse("M4.5,17 A8,8 0 1 1 19.5,17 M12,13 L16,8.5 M12,13 V13.1");
    public static Geometry Pin { get; } = Geometry.Parse("M9,3.5 H15 M10,3.5 V9.5 L6.5,13.5 H17.5 L14,9.5 V3.5 M12,13.5 V20.5");
    public static Geometry History { get; } = Geometry.Parse("M4,12 A8,8 0 1 0 6.3,6.3 M3.5,3.5 V7.5 H7.5 M12,8 V12 L14.5,14.5");
    public static Geometry Trailer { get; } = Geometry.Parse("M3.5,6.5 A2,2 0 0 1 5.5,4.5 H18.5 A2,2 0 0 1 20.5,6.5 V17.5 A2,2 0 0 1 18.5,19.5 H5.5 A2,2 0 0 1 3.5,17.5 Z M10,9 L15,12 L10,15 Z");
    public static Geometry Wrench { get; } = Geometry.Parse("M14.5,4 A4.5,4.5 0 0 0 10.2,9.8 L4,16 A2.1,2.1 0 0 0 7,19 L13.2,12.8 A4.5,4.5 0 0 0 19,8.5 L16.3,11.2 L13.8,10.2 L12.8,7.7 L15.5,5 A4.5,4.5 0 0 0 14.5,4 Z");
    public static Geometry Plus { get; } = Geometry.Parse("M12,5 V19 M5,12 H19");
    public static Geometry Collection { get; } = Geometry.Parse("M7,7.5 H19.5 V20.5 H7 Z M4.5,17.5 V5 H16.5");
    public static Geometry Calendar { get; } = Geometry.Parse("M4,6.5 A1.5,1.5 0 0 1 5.5,5 H18.5 A1.5,1.5 0 0 1 20,6.5 V18.5 A1.5,1.5 0 0 1 18.5,20 H5.5 A1.5,1.5 0 0 1 4,18.5 Z M4,10 H20 M8.5,3 V7 M15.5,3 V7");
    public static Geometry Chart { get; } = Geometry.Parse("M4,20 H20 M7,16.5 V11 M12,16.5 V5 M17,16.5 V8.5");
    public static Geometry Missing { get; } = Geometry.Parse("M4,5.5 H20 V18.5 H4 Z M9,9.5 L15,14.5 M15,9.5 L9,14.5");
    public static Geometry ExitFullScreen { get; } = Geometry.Parse("M9,4 V9 H4 M20,9 H15 V4 M15,20 V15 H20 M4,15 H9 V20");
    // A window with its sidebar, and which way it goes
    public static Geometry SidebarFold { get; } = Geometry.Parse("M3.5,5 H20.5 V19 H3.5 Z M9,5 V19 M15.5,9.5 L13,12 L15.5,14.5");
    public static Geometry SidebarUnfold { get; } = Geometry.Parse("M3.5,5 H20.5 V19 H3.5 Z M9,5 V19 M13,9.5 L15.5,12 L13,14.5");
}

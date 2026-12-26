namespace NightScreen;

/// <summary>Pure calculations, kept apart from the UI so they can be tested.</summary>
public static class Dimming
{
    /// <summary>Slider position where the backlight is at its minimum and extra dimming begins.</summary>
    public const double Knee = 20;

    /// <summary>The picture never gets darker than this, so the app can always be found again.</summary>
    public const double MinPicture = 0.25;

    public static (int Backlight, double Picture) Split(double level, bool hasBacklight)
    {
        level = Math.Clamp(level, 0, 100);
        if (!hasBacklight)
            return (-1, MinPicture + (1 - MinPicture) * level / 100);
        return level >= Knee
            ? ((int)Math.Round((level - Knee) / (100 - Knee) * 100), 1)
            : (0, MinPicture + (1 - MinPicture) * level / Knee);
    }

    public static double FromBacklight(int backlight) => Knee + backlight * (100 - Knee) / 100;

    /// <summary>Red, green and blue multipliers for a picture level (0-1) and warmth (0-100).</summary>
    public static (float R, float G, float B) Color(double picture, double warmth)
    {
        double w = Math.Clamp(warmth, 0, 100) / 100;
        return ((float)picture, (float)(picture * (1 - 0.45 * w)), (float)(picture * (1 - 0.9 * w)));
    }
}

public static class Schedule
{
    /// <summary>True from the on time up to the off time, including windows that cross midnight.</summary>
    public static bool IsNight(TimeOnly now, TimeOnly on, TimeOnly off) =>
        on != off && now.IsBetween(on, off);
}

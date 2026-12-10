using System;

namespace MedievalLife;

/// <summary>In-game calendar. By default one real second is one game minute (a day lasts 24 real minutes).</summary>
public class Clock
{
    public const int MinutesPerDay = 24 * 60;
    public const int DaysPerSeason = 14;
    private static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter" };

    public float GameMinutesPerRealSecond { get; set; } = 1f;
    public int Day { get; private set; } = 1;
    public float MinuteOfDay { get; private set; } = 8 * 60;

    public int Hour => (int)(MinuteOfDay / 60f);
    public string Season => Seasons[(Day - 1) / DaysPerSeason % Seasons.Length];
    public int Year => 1 + (Day - 1) / (DaysPerSeason * Seasons.Length);
    public bool IsNight => Hour < 6 || Hour >= 21;
    public string TimeString => $"{Hour:00}:{(int)MinuteOfDay % 60:00}";

    public event Action<int> HourChanged;
    public event Action<int> DayChanged;

    public void Advance(double realSeconds) => AddMinutes((float)realSeconds * GameMinutesPerRealSecond);

    public void AddMinutes(float minutes)
    {
        int prevHour = Hour;
        MinuteOfDay += minutes;
        while (MinuteOfDay >= MinutesPerDay)
        {
            MinuteOfDay -= MinutesPerDay;
            Day++;
            DayChanged?.Invoke(Day);
        }
        if (Hour != prevHour) HourChanged?.Invoke(Hour);
    }

    /// <summary>Advance until the given hour (used when sleeping). Always moves forward.</summary>
    public void SkipToHour(int hour)
    {
        float target = hour * 60f;
        float delta = target - MinuteOfDay;
        if (delta <= 0) delta += MinutesPerDay;
        AddMinutes(delta);
    }

    public void Restore(int day, float minute)
    {
        Day = Math.Max(1, day);
        MinuteOfDay = Math.Clamp(minute, 0, MinutesPerDay - 1);
    }
}

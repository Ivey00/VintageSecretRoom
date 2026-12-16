namespace VintageSecretRoom
{
    public static class WatchTimeValidator
    {
        public static int Wrap(int value, int period) => (value % period + period) % period;
        public static float MinuteAngle(int minutes) => Wrap(minutes, 60) * 6f;
        public static float HourAngle(int hours, int minutes) => Wrap(hours, 12) * 30f + Wrap(minutes, 60) * .5f;
        public static bool IsCorrect(int hours, int minutes) => Wrap(hours, 12) == 6 && minutes == 15;
    }
}

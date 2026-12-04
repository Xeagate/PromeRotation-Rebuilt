namespace Glasswork.Backend;

internal static class LogFollow
{
    // New lines grow the scroll range and never move the scroll, and a taller view clamps the scroll down while it
    // stays at the end, so only a move up away from the end, or a move down onto it, can be the user's.
    public static bool Update(bool follow, float previousScroll, float scroll, float scrollMax, float tolerance)
    {
        var atEnd = scroll >= scrollMax - tolerance;
        if (follow)
        {
            return atEnd || scroll >= previousScroll - tolerance;
        }

        return atEnd && scroll > previousScroll + tolerance;
    }
}

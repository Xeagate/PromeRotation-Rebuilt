namespace Glasswork.Glass;

internal interface IGlassPassClock
{
    void PassEnded(GlassPass pass, int level, uint width, uint height);
}

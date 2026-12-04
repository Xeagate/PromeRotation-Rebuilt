using PromeRotation.Rebuilt.Engine;
using Tcj = PromeRotation.Rebuilt.Engine.XaiverNinjaTenChiJin;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverNinjaTenChiJinTests
{
    internal static void Run()
    {
        if (!Tcj.VerifyVariant(18873, "Fuma Shuriken", 92, false) ||
            !Tcj.VerifyVariant(18880, "Doton", 92, false) ||
            Tcj.VerifyVariant(18881, "Raiton", 92, false) ||
            Tcj.VerifyVariant(2265, "Fuma Shuriken", 92, false) ||
            Tcj.VerifyVariant(18873, "Fuma Shuriken", 29, false) ||
            Tcj.VerifyVariant(18873, "Fuma Shuriken", 92, true))
            throw new Exception("Accept only the exact current PvE TCJ variant, independently of ordinary mudra rows.");

        if (Tcj.Next(18873, 18874, 18875, false, 0) != 18873 ||
            Tcj.Next(18873, 18874, 18875, false, 18873) != 0 ||
            Tcj.Next(0, 18877, 18878, false, 18873) != 18877 ||
            Tcj.Next(0, 18877, 18878, false, 18877) != 0 ||
            Tcj.Next(0, 0, 18881, false, 18877) != 18881 ||
            Tcj.Next(18873, 18874, 18875, true, 0) != 18875 ||
            Tcj.Next(18876, 18878, 0, true, 18875) != 18876 ||
            Tcj.Next(0, 18880, 0, true, 18876) != 18880 ||
            Tcj.Next(2259, 2261, 2263, true, 0) != 0)
            throw new Exception("Only follow the native single-target or AoE stage; unchanged slots must not cause a duplicate send.");

        if (!Tcj.HoldForKassatsu(true, true, false, false, null) ||
            !Tcj.HoldForKassatsu(true, false, true, false, 60) ||
            !Tcj.HoldForKassatsu(false, false, false, true, 59) ||
            !Tcj.HoldForKassatsu(true, false, false, false, 2.5f) ||
            Tcj.HoldForKassatsu(true, false, false, false, 2.51f) ||
            Tcj.HoldForKassatsu(false, false, false, false, 1) ||
            Tcj.HoldForKassatsu(true, false, false, false, 59))
            throw new Exception("Choose Kassatsu first, confirm its proc, complete its Ninjutsu, and don't hold TCJ for a disabled or far cooldown.");

        if (!Tcj.CanStart(100, false, false, false, true, 16, 9, 45) ||
            !Tcj.CanStart(70, false, false, true, true, 3, 0, null) ||
            Tcj.CanStart(69, false, false, true, true, 3, 0, null) ||
            Tcj.CanStart(100, true, false, true, true, 3, 9, null) ||
            Tcj.CanStart(100, false, true, false, true, 3, 9, 45) ||
            Tcj.CanStart(100, false, false, true, true, 21, 9, null) ||
            Tcj.CanStart(100, false, false, false, true, 3, 0, 3) ||
            !Tcj.CanConvertShadowWalker(50, 15, true, 30) ||
            Tcj.CanConvertShadowWalker(51, 15, true, 30) ||
            Tcj.CanConvertShadowWalker(50, 15, true, 8))
            throw new Exception("Respect unlock, actual burst/range, separate mudra, and Ninki space.");
    }
}

using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

internal static class ShimmerShade
{
    public static int Lift(ImDrawListPtr drawList, int firstVertex, Color highlight, in ShimmerBand band)
    {
        ref var vertices = ref drawList.VtxBuffer;
        var lifted = 0;
        for (var index = firstVertex; index < vertices.Size; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            var amount = band.Intensity(vertex.Pos);
            if (amount <= 0f)
            {
                continue;
            }

            vertex.Col = Color.Lerp(Color.FromAbgr(vertex.Col), highlight, amount).ToAbgr();
            lifted++;
        }

        return lifted;
    }
}

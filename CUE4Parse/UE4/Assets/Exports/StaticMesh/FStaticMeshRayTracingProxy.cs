using CUE4Parse.UE4.Assets.Readers;
using CUE4Parse.UE4.Objects.Engine;

namespace CUE4Parse.UE4.Assets.Exports.StaticMesh;

public class FStaticMeshRayTracingProxy
{
    // UE records whether this proxy reuses the mesh's rendering LODs. Keep the
    // value available so inspection tools can describe the cooked proxy.
    public bool bUsingRenderingLODs;
    public FStaticMeshRayTracingProxyLOD[] LODs;
    
    public FStaticMeshRayTracingProxy(FAssetArchive Ar)
    {
        var stripFlags = new FStripDataFlags(Ar);

        bUsingRenderingLODs = Ar.ReadBoolean();

        if (!stripFlags.IsAudioVisualDataStripped())
        {
            LODs = Ar.ReadArray(() => new FStaticMeshRayTracingProxyLOD(Ar));
        }
    }
}

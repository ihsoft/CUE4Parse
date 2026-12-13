using System.Runtime.InteropServices;
using CUE4Parse.UE4.Assets.Exports.Component.StaticMesh;
using CUE4Parse.UE4.Objects.Core.Math;
using CUE4Parse.UE4.Objects.Core.Rendering;
using CUE4Parse.UE4.Objects.Engine.InstanceData;

namespace CUE4Parse.UE4.Assets.Exports.FastGeoStreaming;

[StructLayout(LayoutKind.Sequential)]
public struct FInstancedStaticMeshRandomSeed
{
    public int StartInstanceIndex;
    public int RandomSeed;
}

public class FFastGeoInstancedStaticMeshComponent : FFastGeoStaticMeshComponentBase
{
    public bool bUseHighPrecisionPerInstanceSMData;
    public FInstancedStaticMeshInstanceData[] PerInstanceSMData;
    public int LastInstanceBodyIndex;
    public int InstancingRandomSeed;
    public float[] PerInstanceSMCustomData;
    public FInstancedStaticMeshRandomSeed[] AdditionalRandomSeeds;
    public FBox NavigationBounds;
    public FCompressedSpatialHashItem[] SpatialHashes;
    public float[] PerInstanceRandomIDs;

    public FFastGeoInstancedStaticMeshComponent(FFastGeoArchive Ar) : base(Ar)
    {
        bUseHighPrecisionPerInstanceSMData = Ar.Game switch {
            >= GAME_UE5_8 => Ar.ReadBoolean(),
            _ => true,
        };

        // i think it's FMatrix3x4, where 3x3 is scale and rotation, and last row is translation
        if (Ar.Game is GAME_GearsofWarEDay) Ar.SkipBulkArrayData();

        if (bUseHighPrecisionPerInstanceSMData)
        {
            PerInstanceSMData = Ar.ReadBulkArray(() => new FInstancedStaticMeshInstanceData(Ar));
        }
        else if (Ar.Game is GAME_CinderCity)
        {
            Ar.Position += 4; // wrong size for bulk
            PerInstanceSMData = Ar.ReadArray(() => new FInstancedStaticMeshInstanceData(Ar.Read<FTransform>()));
        }
        else
        {
            var stride = Ar.Read<int>();
            PerInstanceSMData = Ar.ReadBulkArray(stride, Ar.Read<int>(), () =>
            {
                // Vectorized FTransform3f stores translation and scale in separate SIMD registers.
                var transform = stride == 48 && Ar.Game < GAME_UE6_0
                    ? new FTransform(Ar.Read<FQuat>(), new FVector(Ar.Read<FVector4>()), new FVector(Ar.Read<FVector4>()))
                    : Ar.Read<FTransform>();
                return new FInstancedStaticMeshInstanceData(transform);
            });
        }

        LastInstanceBodyIndex = Ar.Game >= GAME_UE5_8 ? Ar.Read<int>() : 0;
        InstancingRandomSeed = Ar.Read<int>();
        PerInstanceSMCustomData = Ar.ReadBulkArray(Ar.Read<float>);
        AdditionalRandomSeeds = Ar.ReadArray<FInstancedStaticMeshRandomSeed>();
        if (Ar.Game is GAME_SilverPalace)
        {
            Ar.Position += 16;
            return;
        }
        if (Ar.Game is GAME_PhantomBladeZero) Ar.SkipBulkArrayData();
        NavigationBounds = new FBox(Ar);
        SceneProxyDesc.InstancedStaticMeshSceneProxyDesc = new FInstancedStaticMeshSceneProxyDesc(Ar);
        if (Ar.Game is GAME_PhantomBladeZero) Ar.Position += 4;
        if (Ar.Game is GAME_CinderCity)
        {
            Ar.Position += 4; // wrong size for bulk
            SpatialHashes = Ar.ReadArray(() => new FCompressedSpatialHashItem(Ar));
            PerInstanceRandomIDs = Ar.ReadBulkArray<float>();
            return;
        }
        SpatialHashes = Ar.Game >= GAME_UE5_8 ? ReadSpatialHashes(Ar) : [];
        PerInstanceRandomIDs = Ar.Game >= GAME_UE5_8 ? Ar.ReadBulkArray<float>() : [] ;
    }

    private static FCompressedSpatialHashItem[] ReadSpatialHashes(FFastGeoArchive Ar)
    {
        var stride = Ar.Read<int>();
        return Ar.ReadBulkArray(stride, Ar.Read<int>(), () =>
        {
            if (stride != 64 || Ar.Game >= GAME_UE6_0) return new FCompressedSpatialHashItem(Ar);

            // Bulk-cooked FLocation64 and its containing item are both 8-byte aligned.
            var location = Ar.Read<TLocation<long>>();
            Ar.Position += 4;
            var count = Ar.Read<int>();
            var bounds = Ar.Read<FRenderBounds>();
            Ar.Position += 4;
            return new FCompressedSpatialHashItem { Location = location, NumInstances = count, ExplicitBounds = bounds };
        });
    }
}


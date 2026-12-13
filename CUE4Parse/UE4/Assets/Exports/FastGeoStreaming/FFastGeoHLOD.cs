using CUE4Parse.UE4.Objects.Core.Misc;

namespace CUE4Parse.UE4.Assets.Exports.FastGeoStreaming;

public class FFastGeoHLOD : FFastGeoComponentCluster
{
    public bool bRequireWarmup;
    public FGuid SourceCellGuid;
    public FGuid StandaloneHLODGuid;
    public FGuid? CustomHLODGuid;
    public EHLODGuidType? HLODGuidType;

    public enum EHLODGuidType : byte { None, Standalone, Custom }

    public FFastGeoHLOD(FFastGeoArchive Ar) : base(Ar)
    {
        if (Ar.Game is GAME_GearsofWarEDay)
        {
            Ar.Position += 72;
            return;
        }
        bRequireWarmup = Ar.ReadBoolean();
        SourceCellGuid = Ar.Read<FGuid>();
        var guid = Ar.Read<FGuid>();
        // UE 5.8 stores one GUID followed by its type instead of two GUIDs.
        if (Ar.Game is >= GAME_UE5_8 and < GAME_UE6_0)
        {
            HLODGuidType = Ar.Read<EHLODGuidType>();
            if (HLODGuidType == EHLODGuidType.Custom) CustomHLODGuid = guid;
            else StandaloneHLODGuid = guid;
        }
        else
        {
            StandaloneHLODGuid = guid;
            if (Ar.Game >= GAME_UE5_7) CustomHLODGuid = Ar.Read<FGuid>();
        }
    }
}

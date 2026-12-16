namespace Atlas14.Rendering;

public enum PetOwner { None, Own, Party, Alliance }

public static class GameObjectMarkers {
    private const uint NoOwner = 0xE0000000;

    public static bool IsDummy(uint nameId) => nameId is 541 or 13078;

    public static PetOwner Owner(uint ownerId, uint localId, bool ownerInParty, bool ownerInAlliance) =>
        ownerId is 0 or NoOwner ? PetOwner.None
        : ownerId == localId ? PetOwner.Own
        : ownerInParty ? PetOwner.Party
        : ownerInAlliance ? PetOwner.Alliance
        : PetOwner.None;

    public static bool ShowsPet(PetOwner owner, bool showPlayers) =>
        owner == PetOwner.Own || (owner is PetOwner.Party or PetOwner.Alliance && showPlayers);

    public static string Relation(PetOwner owner) => owner switch {
        PetOwner.Own => "Your pet",
        PetOwner.Party => "Party pet",
        PetOwner.Alliance => "Alliance pet",
        _ => "",
    };
}

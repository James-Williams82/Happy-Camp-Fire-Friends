namespace CampfireFriends.Story
{
    public enum GuardCharacter : byte
    {
        Robert, Sarah, Daniel, Michael
    }

    /// <summary>Stable character IDs shared by personnel selection, dialogue, and the session.</summary>
    public static class GuardIdentity
    {
        public static GuardCharacter Local { get; set; }

        public static string Name(GuardCharacter character) => character switch
        {
            GuardCharacter.Sarah => "Sarah Bennett",
            GuardCharacter.Daniel => "Daniel Mercer",
            GuardCharacter.Michael => "Michael Hayes",
            _ => "Robert Mitchell"
        };

        public static string Role(GuardCharacter character) => character switch
        {
            GuardCharacter.Sarah => "Investigator",
            GuardCharacter.Daniel => "Mechanic",
            GuardCharacter.Michael => "Returning Camper",
            _ => "Veteran"
        };
    }
}

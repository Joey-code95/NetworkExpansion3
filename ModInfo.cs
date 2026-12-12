using ICities;

namespace NetworkExpansion3
{
    public class NE3Mod : IUserMod
    {
        public string Name
        {
            get { return "Network Expansion 3"; }
        }

        public string Description
        {
            get
            {
                return "Shell mod for the NE3 road set: groups all NExt2-based roads under one name, "
                     + "renames them in the menu and keeps a load report in the log.";
            }
        }
    }
}

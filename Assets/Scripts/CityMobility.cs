// Compatibility hook for clients that still call Traffic each frame.
// No simulated cars or pedestrians are created.
public partial class HarbourWorld
{
    public void Traffic(UnityEngine.Vector3 player, bool inCity) { }
}

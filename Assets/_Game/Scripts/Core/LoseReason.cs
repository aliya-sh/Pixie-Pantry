/// <summary>Why a level was lost. Sent with GameEvents.LevelLost.</summary>
public enum LoseReason
{
    ConveyorFull, // the loop jammed: nothing can enter or leave it any more
    CompostFull   // too many ingredients wilted
}

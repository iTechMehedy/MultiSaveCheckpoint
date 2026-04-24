namespace MultiSaveCheckpoint.Models;

internal enum CheckpointState
{
    Idle,
    WaitingForVanillaSave,
    CreatingMultiSaveBackup
}

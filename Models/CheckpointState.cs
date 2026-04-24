namespace MultiSaveCheckpoint.Models;

internal enum CheckpointState
{
    Idle,
    OpeningSaveMenu,
    WaitingForVanillaSave,
    CreatingMultiSaveBackup
}

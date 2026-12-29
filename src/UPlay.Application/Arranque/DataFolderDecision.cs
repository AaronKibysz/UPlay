using UPlay.Application.Puertos;

namespace UPlay.Application.Arranque;

public enum DataFolderAction
{
    Ready,
    CreateNew,
    AskUser,
}

/// <summary>Decisión pura de primer arranque (plan.md, sección 5.1). Sin E/S.</summary>
public static class DataFolderDecision
{
    public static DataFolderAction Decide(bool folderExists, FirstRunRecord? record, bool recordUnavailable)
    {
        if (folderExists)
        {
            return DataFolderAction.Ready;
        }

        if (recordUnavailable || record is not null)
        {
            return DataFolderAction.AskUser;
        }

        return DataFolderAction.CreateNew;
    }
}

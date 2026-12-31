using Mirror;


// Add these network message classes to your project
// Put this in a new file called SceneLoadingMessages.cs

public struct SceneLoadStartMsg : NetworkMessage
{
    public string message;
}

public struct SceneLoadProgressMsg : NetworkMessage
{
    public float progress; // 0.0 to 1.0
    public string message;
}

public struct SceneLoadCompleteMsg : NetworkMessage
{
    // Empty message, just signals completion
}
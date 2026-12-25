using System;

// GDD 1.1, 1.2: one player of the current run.
public class RunPlayer
{
    public readonly int index;
    public readonly PlayerInput player;

    // Null when the level was opened directly in Unity. Then nothing is saved.
    public readonly SessionPlayer session;

    public RunState state = RunState.Playing;

    // Seconds spent in the extraction zone without leaving it.
    public float timeInZone;

    // The same method has to be removed from the event as was added to it.
    public Action onDied;

    public RunPlayer(int index, PlayerInput player, SessionPlayer session)
    {
        this.index = index;
        this.player = player;
        this.session = session;
    }

    public string Name
    {
        get
        {
            if (session != null) return session.character.name;

            return "Player " + (index + 1);
        }
    }
}

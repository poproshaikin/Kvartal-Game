namespace Kvartal.Server;

public sealed class GameClock : IGameClock
{
    private static readonly int[] Allowed = [0, 1, 3, 10, 30, 300];

    public int Speed { get; private set; } = 1;

    public void SetSpeed(int speed)
    {
        if (Allowed.Contains(speed))
        {
            Speed = speed;
        }
    }
}

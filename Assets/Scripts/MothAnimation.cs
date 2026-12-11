using UnityEngine;

[System.Serializable]
public class MothAnimation
{
    [SerializeField] private Sprite[] sprites;
    [SerializeField] private float frameRate = 12f;

    // Play the wing frames forwards and backwards for a continuous flap
    private static readonly int[] Sequence = { 0, 1, 2, 3, 2, 1 };

    private const int GroupCount = 10;

    private float accumulatedTime;
    private int currentGroup;
    private int animationFrame;

    public void Tick(Moth[] moths, int activeCount, float deltaTime)
    {
        // Distribute sprite updates across groups to spread the workload
        float groupInterval = 1f / (frameRate * GroupCount);

        accumulatedTime += deltaTime;

        while (accumulatedTime >= groupInterval)
        {
            accumulatedTime -= groupInterval;

            UpdateGroup(moths, activeCount);

            currentGroup++;

            if (currentGroup >= GroupCount)
            {
                currentGroup = 0;
                animationFrame = (animationFrame + 1) % Sequence.Length;
            }
        }
    }

    private void UpdateGroup(Moth[] moths, int activeCount)
    {
        for (int i = currentGroup; i < activeCount; i += GroupCount)
        {
            // Offset the animation frame for each moth based on its index to create a more natural, staggered effect
            int phase = i % Sequence.Length;
            int frame = (animationFrame + phase) % Sequence.Length;

            moths[i].SetSprite(sprites[Sequence[frame]]);
        }
    }
}

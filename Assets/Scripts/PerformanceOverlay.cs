using UnityEngine;
using TMPro;

public class PerformanceOverlay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MothSwarm swarm;
    [SerializeField] private TextMeshProUGUI mothCountText;
    [SerializeField] private TextMeshProUGUI fpsText;
    [SerializeField] private TextMeshProUGUI frameTimeText;

    private const float RefreshInterval = 0.5f;

    private float elapsedTime;
    private int frameCount;

    private void LateUpdate()
    {
        elapsedTime += Time.deltaTime;
        frameCount++;

        if (elapsedTime < RefreshInterval)
            return;

        float fps = frameCount / elapsedTime;
        float frameTime = elapsedTime / frameCount * 1000f;

        mothCountText.SetText("ACTIVE MOTHS {0}", swarm.ActiveCount);
        fpsText.SetText("FPS {0:0}", fps);
        frameTimeText.SetText("FRAME TIME {0:2} ms", frameTime);

        elapsedTime = 0f;
        frameCount = 0;
    }
}
